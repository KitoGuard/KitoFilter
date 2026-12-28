// TEST ONLY. These models are never referenced/deployed by either panel and are not SQL/game-runtime evidence.
using System.Text.Json;
using Platform.Contracts;
using Platform.ControlPlane;

namespace Platform.ControlPlane.Tests;

internal sealed class ManualClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 28, 0, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class TestControlStore : IControlStore
{
    public const string TestPassword = "Correct-Horse-Only-For-Tests!";
    private static readonly (byte[] Salt, byte[] Hash) Password = ControlSecrets.HashPassword(TestPassword);
    private readonly object _gate = new();
    public OperatorCredential Credential { get; set; } = new(Guid.NewGuid(), "test-operator", true, 1, Password.Salt, Password.Hash, ControlSecrets.PasswordIterations);
    public List<OperatorGrant> Grants { get; } = new();
    public Dictionary<string, ControlSession> Sessions { get; } = new();
    private readonly Dictionary<Guid, DateTimeOffset> _elevated = new();
    public List<ControlAudit> Audits { get; } = new();
    private readonly Dictionary<string, (string Payload, OperationReceipt Receipt)> _operations = new();
    public List<CustomerInfo> Customers { get; } = new();
    public List<InstallationInfo> Installations { get; } = new();
    public List<LicenseInfo> Licenses { get; } = new();
    public bool Entitled { get; set; } = true;
    public bool Ready { get; set; } = true;
    public bool FailBegin { get; set; }
    public bool FailComplete { get; set; }
    public int OwnerCalls { get; private set; }
    public int RuntimeReservations { get; private set; }
    public string? StoredLicenseHash { get; private set; }
    public string StoredReceipts { get { lock (_gate) return JsonSerializer.Serialize(_operations.Values.Select(x => x.Receipt)); } }
    public Task<OperatorCredential?> FindOperatorAsync(string login, CancellationToken ct) => Task.FromResult<OperatorCredential?>(login == Credential.Login.ToUpperInvariant() ? Credential : null);
    public Task StoreSessionAsync(ControlSession session, CancellationToken ct)
    { lock (_gate) Sessions.Add(session.TokenHash, session); return Task.CompletedTask; }
    public Task<ControlActor?> ResolveSessionAsync(string hash, PanelAudience audience, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!Sessions.TryGetValue(hash, out var s) || s.Audience != audience || s.ExpiresAtUtc <= now || !Credential.Enabled || s.SecurityVersion != Credential.SecurityVersion)
                return Task.FromResult<ControlActor?>(null);
            return Task.FromResult<ControlActor?>(new ControlActor(Credential.PrincipalId, s.SessionId, Credential.Login, audience, Grants.ToArray(),
                _elevated.TryGetValue(s.SessionId, out var expiry) ? expiry : null));
        }
    }
    public Task RevokeSessionAsync(Guid id, CancellationToken ct) { lock (_gate) foreach (var key in Sessions.Where(x => x.Value.SessionId == id).Select(x => x.Key).ToArray()) Sessions.Remove(key); return Task.CompletedTask; }
    public Task ElevateSessionAsync(Guid id, DateTimeOffset until, CancellationToken ct) { lock (_gate) _elevated[id] = until; return Task.CompletedTask; }
    public Task<bool> IsReadyAsync(CancellationToken ct) => Task.FromResult(Ready);
    public Task<IReadOnlyList<CustomerInfo>> GetCustomersAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<CustomerInfo>>(Customers.ToArray());
    public Task<IReadOnlyList<InstallationInfo>> GetInstallationsAsync(int customer, CancellationToken ct) => Task.FromResult<IReadOnlyList<InstallationInfo>>(Installations.Where(x => x.CustomerId == customer).ToArray());
    public Task<IReadOnlyList<LicenseInfo>> GetLicensesAsync(int customer, CancellationToken ct) => Task.FromResult<IReadOnlyList<LicenseInfo>>(Licenses.Where(x => x.CustomerId == customer).ToArray());
    public Task<bool> HasEntitlementAsync(InstallationScope scope, string feature, DateTimeOffset now, CancellationToken ct) => Task.FromResult(Entitled);
    public Task AppendAuditAsync(ControlAudit audit, CancellationToken ct) { lock (_gate) Audits.Add(audit); return Task.CompletedTask; }
    public Task<IReadOnlyList<ControlAudit>> ReadAuditAsync(PanelAudience audience, InstallationScope? scope, CancellationToken ct)
    { lock (_gate) return Task.FromResult<IReadOnlyList<ControlAudit>>(Audits.Where(a => a.Audience == audience && (scope is null || a.CustomerId == scope.CustomerId && a.InstallationId == scope.InstallationId)).ToArray()); }
    private static string Index(ControlActor actor, InstallationScope? scope, string key) => $"{actor.Audience}:{actor.PrincipalId}:{scope?.CustomerId}:{scope?.InstallationId}:{key}";
    public Task<OperationStart> BeginRuntimeOperationAsync(ControlActor actor, InstallationScope scope, string key, ControlOperation op, CancellationToken ct)
    {
        lock (_gate)
        {
            if (FailBegin) throw new InvalidOperationException("test-only begin failure");
            string index = Index(actor, scope, key), payload = JsonSerializer.Serialize(op);
            if (_operations.TryGetValue(index, out var old))
            { if (old.Payload != payload) throw new InvalidOperationException("idempotency-conflict"); return Task.FromResult(new OperationStart(false, old.Receipt)); }
            RuntimeReservations++;
            var receipt = new OperationReceipt(Guid.NewGuid(), ControlOperationState.Pending, "accepted-pending-runtime", true, scope.CustomerId, scope.InstallationId);
            _operations[index] = (payload, receipt);
            Audits.Add(new ControlAudit(Guid.NewGuid(), actor.PrincipalId, actor.Audience, scope.CustomerId, scope.InstallationId, op.Kind.ToString(), "accepted", receipt.OperationId, DateTimeOffset.UtcNow));
            return Task.FromResult(new OperationStart(true, receipt));
        }
    }
    public Task CompleteRuntimeOperationAsync(ControlActor actor, InstallationScope scope, OperationReceipt result, CancellationToken ct)
    {
        lock (_gate)
        {
            if (FailComplete) throw new InvalidOperationException("test-only completion failure");
            var pair = _operations.Single(x => x.Value.Receipt.OperationId == result.OperationId);
            _operations[pair.Key] = (pair.Value.Payload, result);
            Audits.Add(new ControlAudit(Guid.NewGuid(), actor.PrincipalId, actor.Audience, scope.CustomerId, scope.InstallationId, "runtime-complete", result.State.ToString(), result.OperationId, DateTimeOffset.UtcNow));
            return Task.CompletedTask;
        }
    }
    public Task<OperationReceipt> ExecuteOwnerOperationAsync(ControlActor actor, string key, ControlOperation op, CancellationToken ct)
    {
        lock (_gate)
        {
            string index = Index(actor, null, key), payload = JsonSerializer.Serialize(op);
            if (_operations.TryGetValue(index, out var old))
            { if (old.Payload != payload) throw new InvalidOperationException("idempotency-conflict"); return Task.FromResult(old.Receipt); }
            OwnerCalls++; string? oneTime = null; int? customer = op.CustomerId, license = null; Guid? installation = op.InstallationId;
            switch (op.Kind)
            {
                case ControlOperationKind.CreateCustomer: customer = Customers.Count + 1; Customers.Add(new CustomerInfo(customer.Value, op.DisplayName!, "Active")); break;
                case ControlOperationKind.RegisterInstallation: installation = Guid.NewGuid(); Installations.Add(new InstallationInfo(installation.Value, customer!.Value, op.DisplayName!, "Active")); break;
                case ControlOperationKind.IssueLicense:
                    license = Licenses.Count + 1; oneTime = "KF-" + ControlSecrets.NewToken(); StoredLicenseHash = ControlSecrets.HashToken(oneTime);
                    Licenses.Add(new LicenseInfo(license.Value, customer!.Value, installation!.Value, "Active", op.ExpiresAtUtc!.Value, op.Entitlements!)); break;
                case ControlOperationKind.RevokeLicense: license = op.LicenseId; for (int i = 0; i < Licenses.Count; i++) if (Licenses[i].LicenseId == license) Licenses[i] = Licenses[i] with { Status = "Revoked" }; break;
                default: throw new UnauthorizedAccessException();
            }
            var receipt = new OperationReceipt(Guid.NewGuid(), ControlOperationState.Succeeded, "committed", true, customer, installation, license);
            _operations.Add(index, (payload, receipt));
            Audits.Add(new ControlAudit(Guid.NewGuid(), actor.PrincipalId, actor.Audience, customer, installation, op.Kind.ToString(), "committed", receipt.OperationId, DateTimeOffset.UtcNow));
            return Task.FromResult(receipt with { OneTimeLicenseKey = oneTime });
        }
    }
}

internal sealed class TestRuntime(InstallationScope scope) : IInstallationRuntime
{
    public InstallationScope Scope { get; } = scope;
    public int SaveCalls, NoticeCalls;
    public TaskCompletionSource? Release;
    public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public Task<IReadOnlyList<RuntimeFeature>> InspectAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<RuntimeFeature>>([]);
    public Task<RuntimeResult> SaveSettingAsync(string featureId, string key, string? value, long revision, CancellationToken ct)
    { Interlocked.Increment(ref SaveCalls); return Task.FromResult(new RuntimeResult(ControlOperationState.SavedPending, "test-boundary-pending", new SettingSnapshot { SettingKey = key, SavedValue = value, SavedRevision = revision + 1, PendingActivation = ActivationMode.FILTER_RESTART })); }
    public async Task<RuntimeResult> SendNoticeAsync(string text, string key, string principal, CancellationToken ct)
    { Interlocked.Increment(ref NoticeCalls); Entered.TrySetResult(); if (Release is not null) await Release.Task.WaitAsync(ct); return new RuntimeResult(ControlOperationState.Succeeded, "test-only-packet-submission"); }
}
