using Platform.Contracts;

namespace Platform.ControlPlane;

/// <summary>Same service backs both separate hosts. Wrong-audience operations always fail closed.</summary>
public sealed class ControlService(IControlStore store, PanelAudience audience, IInstallationRuntime? runtime = null, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly RequestBudget _budget = new(clock);
    public PanelAudience Audience { get; } = audience;
    public InstallationScope? Scope => runtime?.Scope;

    public async Task RequireAsync(ControlActor actor, ControlPermission permission, InstallationScope? scope, CancellationToken ct)
    {
        if (actor.Audience != Audience || !ControlAuthorization.Allows(actor, permission, scope))
        {
            await store.AppendAuditAsync(new ControlAudit(Guid.NewGuid(), actor.PrincipalId, Audience, scope?.CustomerId, scope?.InstallationId,
                permission.ToString(), "denied", null, _clock.GetUtcNow()), ct);
            throw new ControlException(403, "forbidden");
        }
    }
    public async Task<IReadOnlyList<RuntimeFeature>> InspectAsync(ControlActor actor, CancellationToken ct)
    {
        if (runtime is null) throw new ControlException(404, "runtime-not-on-this-panel");
        await RequireAsync(actor, ControlPermission.ReadRuntime, runtime.Scope, ct);
        return await runtime.InspectAsync(ct);
    }
    public async Task<IReadOnlyList<CustomerInfo>> CustomersAsync(ControlActor actor, CancellationToken ct)
    { await RequireAsync(actor, ControlPermission.ReadCustomers, null, ct); return await store.GetCustomersAsync(ct); }
    public async Task<IReadOnlyList<InstallationInfo>> InstallationsAsync(ControlActor actor, int customerId, CancellationToken ct)
    { await RequireAsync(actor, ControlPermission.ReadCustomers, null, ct); return await store.GetInstallationsAsync(customerId, ct); }
    public async Task<IReadOnlyList<LicenseInfo>> LicensesAsync(ControlActor actor, int customerId, CancellationToken ct)
    { await RequireAsync(actor, ControlPermission.ReadCustomers, null, ct); return await store.GetLicensesAsync(customerId, ct); }
    public async Task<IReadOnlyList<ControlAudit>> AuditAsync(ControlActor actor, CancellationToken ct)
    { await RequireAsync(actor, ControlPermission.ReadAudit, Scope, ct); return await store.ReadAuditAsync(Audience, Scope, ct); }

    public async Task<OperationReceipt> ExecuteAsync(ControlActor actor, string key, ControlOperation operation, CancellationToken ct)
    {
        try { return await ExecuteAuthorizedAsync(actor, key, operation, ct); }
        catch (ControlException)
        {
            await store.AppendAuditAsync(new ControlAudit(Guid.NewGuid(), actor.PrincipalId, Audience, Scope?.CustomerId, Scope?.InstallationId,
                Enum.IsDefined(operation.Kind) ? operation.Kind.ToString() : "unknown-operation", "rejected", null, _clock.GetUtcNow()), ct);
            throw;
        }
    }

    private async Task<OperationReceipt> ExecuteAuthorizedAsync(ControlActor actor, string key, ControlOperation operation, CancellationToken ct)
    {
        if (!Enum.IsDefined(operation.Kind)) throw new ControlException(400, "unknown-operation");
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128 || key.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_' and not '.'))
            throw new ControlException(400, "invalid-idempotency-key");
        bool runtimeOperation = operation.Kind is ControlOperationKind.SaveSetting or ControlOperationKind.SendNotice;
        InstallationScope? target = runtimeOperation ? runtime?.Scope : null;
        await RequireAsync(actor, ControlAuthorization.PermissionFor(operation.Kind), target, ct);
        if (!_budget.TryConsume(actor.PrincipalId.ToString(), 60, TimeSpan.FromMinutes(1))) throw new ControlException(429, "operation-rate-limit");
        Validate(operation);
        if (operation.Kind is ControlOperationKind.IssueLicense or ControlOperationKind.RevokeLicense
            && (actor.SensitiveApprovalUntilUtc is null || actor.SensitiveApprovalUntilUtc <= _clock.GetUtcNow()))
            throw new ControlException(403, "sensitive-step-up-required");
        if (!runtimeOperation) return await store.ExecuteOwnerOperationAsync(actor, key, operation, ct);
        if (runtime is null) throw new ControlException(404, "runtime-unavailable");
        if (operation.CustomerId is not null && operation.CustomerId != runtime.Scope.CustomerId
            || operation.InstallationId is not null && operation.InstallationId != runtime.Scope.InstallationId)
            throw new ControlException(403, "wrong-installation");
        string featureId = operation.Kind == ControlOperationKind.SendNotice ? "AUTO-011" : operation.FeatureId!;
        if (!await store.HasEntitlementAsync(runtime.Scope, featureId, _clock.GetUtcNow(), ct)) throw new ControlException(403, "feature-not-entitled");
        operation = operation with { CustomerId = runtime.Scope.CustomerId, InstallationId = runtime.Scope.InstallationId };
        // Accepted request + audit MUST be durable before any runtime effect.
        var start = await store.BeginRuntimeOperationAsync(actor, runtime.Scope, key, operation, ct);
        if (!start.IsNew) return start.Receipt; // Pending means recovery/reconciliation, not a safe automatic retry.
        RuntimeResult result;
        try
        {
            result = operation.Kind == ControlOperationKind.SendNotice
                ? await runtime.SendNoticeAsync(operation.Value!, key, actor.PrincipalId.ToString(), ct)
                : await runtime.SaveSettingAsync(operation.FeatureId!, operation.SettingKey!, operation.Value, operation.ExpectedRevision!.Value, ct);
        }
        catch (OperationCanceledException) { result = new RuntimeResult(ControlOperationState.InDoubt, "runtime-interrupted-reconcile"); }
        catch (Exception) { result = new RuntimeResult(ControlOperationState.InDoubt, "runtime-failed-reconcile"); }
        var receipt = start.Receipt with { State = result.State, Code = result.Code, Setting = result.Setting };
        // Use a non-cancelled token after a side effect: do not abandon its completion audit on client disconnect.
        try { await store.CompleteRuntimeOperationAsync(actor, runtime.Scope, receipt, CancellationToken.None); }
        catch (Exception) { return receipt with { State = ControlOperationState.InDoubt, Code = "completion-not-durable-reconcile", Durable = false }; }
        return receipt;
    }

    private void Validate(ControlOperation op)
    {
        if (op.Kind is ControlOperationKind.CreateCustomer or ControlOperationKind.RegisterInstallation)
        {
            if (string.IsNullOrWhiteSpace(op.DisplayName) || op.DisplayName.Length > 128 || op.DisplayName.Any(char.IsControl)) throw new ControlException(400, "invalid-display-name");
        }
        if (op.Kind is ControlOperationKind.RegisterInstallation or ControlOperationKind.IssueLicense && op.CustomerId is not > 0)
            throw new ControlException(400, "customer-required");
        if (op.Kind == ControlOperationKind.IssueLicense)
        {
            if (op.InstallationId is null || op.InstallationId == Guid.Empty || op.ExpiresAtUtc is null
                || op.ExpiresAtUtc <= _clock.GetUtcNow() || op.ExpiresAtUtc > _clock.GetUtcNow().AddYears(5)) throw new ControlException(400, "invalid-license-scope-or-expiry");
            if (op.Entitlements is not { Length: > 0 and <= 196 } || op.Entitlements.Any(f => !FeatureId.IsValid(f))
                || op.Entitlements.Distinct(StringComparer.Ordinal).Count() != op.Entitlements.Length) throw new ControlException(400, "invalid-entitlements");
        }
        if (op.Kind == ControlOperationKind.RevokeLicense && op.LicenseId is not > 0) throw new ControlException(400, "license-required");
        if (op.Kind == ControlOperationKind.SendNotice && (string.IsNullOrWhiteSpace(op.Value) || op.Value.Length > 512 || op.Value.Any(char.IsControl)))
            throw new ControlException(400, "invalid-notice");
        if (op.Kind == ControlOperationKind.SaveSetting && (!FeatureId.IsValid(op.FeatureId!) || string.IsNullOrWhiteSpace(op.SettingKey)
            || op.SettingKey.Length > 128 || op.SettingKey.Any(char.IsControl) || op.ExpectedRevision is not > 0 || op.Value?.Length > 4096))
            throw new ControlException(400, "invalid-setting-request");
    }
}
