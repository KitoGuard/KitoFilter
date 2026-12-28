using Platform.Contracts;

namespace Platform.Database;

/// <summary>Bind product module settings to the trusted installation; never accept a browser-selected scope.</summary>
public sealed class InstallationPersistence(InstallationScope scope, IPersistence inner) : IPersistence, ISettingPersistenceReader, ISecurityAuditPersistence
{
    private readonly string _scopeId = scope.CustomerId > 0 && scope.InstallationId != Guid.Empty
        ? scope.InstallationId.ToString("N") : throw new ArgumentException("A fixed installation scope is required.");
    public bool IsAvailable => inner.IsAvailable;
    public Task<PersistenceOutcome> SaveSettingSnapshotAsync(SettingDescriptor d, SettingSnapshot s, string scopeType, string scopeId, CancellationToken ct)
        => inner.SaveSettingSnapshotAsync(d, s, "Server", _scopeId, ct);
    public Task<PersistenceOutcome> SaveActionRequestAsync(ActionRequestSnapshot request, CancellationToken ct) => inner.SaveActionRequestAsync(request, ct);
    public Task<IReadOnlyList<SettingSnapshot>> LoadSettingSnapshotsAsync(string feature, string scopeType, string scopeId, CancellationToken ct)
        => inner is ISettingPersistenceReader reader ? reader.LoadSettingSnapshotsAsync(feature, "Server", _scopeId, ct)
            : throw new InvalidOperationException("The configured persistence does not support startup hydration.");
    public Task<PersistenceOutcome> SaveSecurityAuditAsync(SecurityAuditEvent audit, int customerId, Guid installationId, CancellationToken ct)
        => inner is ISecurityAuditPersistence sink ? sink.SaveSecurityAuditAsync(audit, scope.CustomerId, scope.InstallationId, ct)
            : Task.FromResult(PersistenceOutcome.Skip("configured-persistence-has-no-security-audit-sink"));
}
