namespace Platform.Contracts;

/// <summary>Bounded content-free runtime security signal. Scope is supplied only by trusted installation wiring.</summary>
public sealed record SecurityAuditEvent(Guid AuditId, string FeatureId, string Code, string Outcome, DateTimeOffset AtUtc);

/// <summary>Optional product-owned audit persistence; no packet handler waits for database I/O.</summary>
public interface ISecurityAuditPersistence
{
    Task<PersistenceOutcome> SaveSecurityAuditAsync(SecurityAuditEvent audit, int customerId, Guid installationId, CancellationToken ct);
}
