// Control-plane v1.1: server-owned identity, explicit panel audiences, scoped operations.
using System.Text.Json.Serialization;

namespace Platform.Contracts;

public enum PanelAudience { Customer, Central }
public enum PanelRole { CustomerViewer, CustomerOperator, CustomerAdmin, CentralViewer, CentralSupport, LicenseManager, CentralOwner }
public enum ControlPermission { ReadRuntime, SaveSetting, SendNotice, ReadAudit, ReadCustomers, CreateCustomer, RegisterInstallation, IssueLicense, RevokeLicense }
public enum ControlOperationKind { SaveSetting, SendNotice, CreateCustomer, RegisterInstallation, IssueLicense, RevokeLicense }
public enum ControlOperationState { Pending, Succeeded, SavedPending, Failed, Rejected, InDoubt }

public sealed record InstallationScope(int CustomerId, Guid InstallationId);
public sealed record OperatorGrant(PanelRole Role, int? CustomerId = null, Guid? InstallationId = null);
public sealed record OperatorCredential(Guid PrincipalId, string Login, bool Enabled, int SecurityVersion,
    [property: JsonIgnore] byte[] Salt, [property: JsonIgnore] byte[] PasswordHash, int Iterations);
public sealed record ControlSession(Guid SessionId, Guid PrincipalId, PanelAudience Audience, string TokenHash,
    int SecurityVersion, DateTimeOffset ExpiresAtUtc);
/// <summary>Obtained from the trusted session store on each request. Never deserialize client claims into this.</summary>
public sealed record ControlActor(Guid PrincipalId, Guid SessionId, string Login, PanelAudience Audience, IReadOnlyList<OperatorGrant> Grants, DateTimeOffset? SensitiveApprovalUntilUtc = null);
public sealed record SessionToken(string Token, DateTimeOffset ExpiresAtUtc, string Login, PanelAudience Audience);
public sealed record CustomerInfo(int CustomerId, string DisplayName, string Status);
public sealed record InstallationInfo(Guid InstallationId, int CustomerId, string DisplayName, string Status);
public sealed record LicenseInfo(int LicenseId, int CustomerId, Guid InstallationId, string Status, DateTimeOffset ExpiresAtUtc, string[] Entitlements);
public sealed record ControlAudit(Guid AuditId, Guid? PrincipalId, PanelAudience Audience, int? CustomerId, Guid? InstallationId,
    string Action, string Outcome, Guid? OperationId, DateTimeOffset AtUtc);
public sealed record RuntimeFeature(string FeatureId, string DisplayName, string ModuleName, string ModuleVersion, bool HostAvailable,
    IReadOnlyList<SettingDescriptor> Descriptors, IReadOnlyList<SettingSnapshot> Settings);
public sealed record RuntimeResult(ControlOperationState State, string Code, SettingSnapshot? Setting = null);

public sealed record ControlOperation
{
    public required ControlOperationKind Kind { get; init; }
    public int? CustomerId { get; init; }
    public Guid? InstallationId { get; init; }
    public string? FeatureId { get; init; }
    public string? SettingKey { get; init; }
    public string? Value { get; init; }
    public long? ExpectedRevision { get; init; }
    public string? DisplayName { get; init; }
    public int? LicenseId { get; init; }
    public DateTimeOffset? ExpiresAtUtc { get; init; }
    public string[]? Entitlements { get; init; }
}
public sealed record OperationReceipt(Guid OperationId, ControlOperationState State, string Code, bool Durable,
    int? CustomerId = null, Guid? InstallationId = null, int? LicenseId = null, SettingSnapshot? Setting = null,
    string? OneTimeLicenseKey = null);
public sealed record OperationStart(bool IsNew, OperationReceipt Receipt);

public interface IInstallationRuntime
{
    InstallationScope Scope { get; }
    Task<IReadOnlyList<RuntimeFeature>> InspectAsync(CancellationToken ct);
    Task<RuntimeResult> SaveSettingAsync(string featureId, string key, string? value, long expectedRevision, CancellationToken ct);
    Task<RuntimeResult> SendNoticeAsync(string text, string idempotencyKey, string principalId, CancellationToken ct);
}

/// <summary>Shared module ABI: host must share this assembly across product plugin load contexts.</summary>
public interface IControlFeatureModule
{
    RuntimeFeature[] InspectControlFeatures();
    Task<RuntimeResult> SaveControlSettingAsync(string featureId, string key, string? value, long expectedRevision, CancellationToken ct);
    void ConfigureControlPersistence(IPersistence persistence);
    Task<RuntimeResult> SendControlNoticeAsync(string text, string scope, string key, string principalId, CancellationToken ct);
}

/// <summary>Only the production SQL implementation is deployed. Test implementations are test-only.</summary>
public interface IControlStore
{
    Task<OperatorCredential?> FindOperatorAsync(string normalizedLogin, CancellationToken ct);
    Task StoreSessionAsync(ControlSession session, CancellationToken ct);
    Task<ControlActor?> ResolveSessionAsync(string tokenHash, PanelAudience audience, DateTimeOffset now, CancellationToken ct);
    Task RevokeSessionAsync(Guid sessionId, CancellationToken ct);
    Task ElevateSessionAsync(Guid sessionId, DateTimeOffset untilUtc, CancellationToken ct);
    Task<bool> IsReadyAsync(CancellationToken ct);
    Task<IReadOnlyList<CustomerInfo>> GetCustomersAsync(CancellationToken ct);
    Task<IReadOnlyList<InstallationInfo>> GetInstallationsAsync(int customerId, CancellationToken ct);
    Task<IReadOnlyList<LicenseInfo>> GetLicensesAsync(int customerId, CancellationToken ct);
    Task<bool> HasEntitlementAsync(InstallationScope scope, string featureId, DateTimeOffset now, CancellationToken ct);
    Task AppendAuditAsync(ControlAudit audit, CancellationToken ct);
    Task<IReadOnlyList<ControlAudit>> ReadAuditAsync(PanelAudience audience, InstallationScope? scope, CancellationToken ct);
    /// <summary>Atomically reserve key + audit, or return prior result. Never re-execute a pending runtime effect.</summary>
    Task<OperationStart> BeginRuntimeOperationAsync(ControlActor actor, InstallationScope scope, string key,
        ControlOperation operation, CancellationToken ct);
    Task CompleteRuntimeOperationAsync(ControlActor actor, InstallationScope scope, OperationReceipt result, CancellationToken ct);
    /// <summary>Owner DB mutation, idempotency record and audit share one transaction.</summary>
    Task<OperationReceipt> ExecuteOwnerOperationAsync(ControlActor actor, string key, ControlOperation operation, CancellationToken ct);
}

public static class ControlAuthorization
{
    public static bool Allows(ControlActor actor, ControlPermission permission, InstallationScope? target)
    {
        if (actor.PrincipalId == Guid.Empty || actor.SessionId == Guid.Empty || !Enum.IsDefined(actor.Audience) || !Enum.IsDefined(permission)) return false;
        if (actor.Audience == PanelAudience.Customer)
        {
            if (target is null || target.CustomerId < 1 || target.InstallationId == Guid.Empty) return false;
            return actor.Grants.Any(g => g.CustomerId == target.CustomerId && (g.InstallationId is null || g.InstallationId == target.InstallationId)
                && g.Role switch
                {
                    PanelRole.CustomerViewer => permission is ControlPermission.ReadRuntime or ControlPermission.ReadAudit,
                    PanelRole.CustomerOperator => permission is ControlPermission.ReadRuntime or ControlPermission.ReadAudit or ControlPermission.SendNotice,
                    PanelRole.CustomerAdmin => permission is ControlPermission.ReadRuntime or ControlPermission.ReadAudit or ControlPermission.SendNotice or ControlPermission.SaveSetting,
                    _ => false,
                });
        }
        // Even CentralOwner never gains a player/runtime mutation permission.
        return target is null && actor.Grants.Any(g => g.CustomerId is null && g.InstallationId is null && g.Role switch
        {
            PanelRole.CentralViewer or PanelRole.CentralSupport => permission is ControlPermission.ReadCustomers or ControlPermission.ReadAudit,
            PanelRole.LicenseManager => permission is ControlPermission.ReadCustomers or ControlPermission.ReadAudit or ControlPermission.IssueLicense or ControlPermission.RevokeLicense,
            PanelRole.CentralOwner => permission is ControlPermission.ReadCustomers or ControlPermission.ReadAudit or ControlPermission.CreateCustomer
                or ControlPermission.RegisterInstallation or ControlPermission.IssueLicense or ControlPermission.RevokeLicense,
            _ => false,
        });
    }
    public static ControlPermission PermissionFor(ControlOperationKind kind) => kind switch
    {
        ControlOperationKind.SaveSetting => ControlPermission.SaveSetting, ControlOperationKind.SendNotice => ControlPermission.SendNotice,
        ControlOperationKind.CreateCustomer => ControlPermission.CreateCustomer, ControlOperationKind.RegisterInstallation => ControlPermission.RegisterInstallation,
        ControlOperationKind.IssueLicense => ControlPermission.IssueLicense, ControlOperationKind.RevokeLicense => ControlPermission.RevokeLicense,
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}
