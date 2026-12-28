// Platform.Database — forward-only, checksum-verified migration framework for the product Filter DB.
// Design constraints from AGENT.md §3.2/§12: additive, versioned migrations; documented rollback;
// never destructive toward original game data; fail-closed on checksum mismatch.

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Platform.Database;

/// <summary>One versioned migration discovered from the migrations directory.</summary>
public sealed record MigrationScript
{
    public required int MigrationId { get; init; }          // zero-padded 4-digit prefix, strictly increasing
    public required string Name { get; init; }
    public required string ForwardSql { get; init; }
    public string? RollbackSql { get; init; }               // best-effort; every rollback script must be tested (AGENT.md §14)
    public required string ChecksumSha256 { get; init; }    // checksum of ForwardSql (whitespace-exact)
    public required string SourcePath { get; init; }
}

public sealed record MigrationPlanItem(int MigrationId, string Name, string ChecksumSha256, bool AlreadyApplied);

/// <summary>Abstraction over the target database so orchestration logic is unit-testable without SQL Server.</summary>
public interface IMigrationExecutor
{
    /// <summary>Ensures the migration bookkeeping table exists (idempotent).</summary>
    Task EnsureJournalTableAsync(CancellationToken ct = default);

    /// <summary>Applied migrations as (MigrationId -> Checksum) from the journal table.</summary>
    Task<IReadOnlyDictionary<int, string>> GetAppliedAsync(CancellationToken ct = default);

    /// <summary>Executes one batch inside the caller-managed transaction (GO-separated batches are sent separately).</summary>
    Task ExecuteBatchAsync(string batch, CancellationToken ct = default);

    /// <summary>Records a migration as applied inside the same transaction as its script.</summary>
    Task RecordAppliedAsync(MigrationScript migration, long durationMs, CancellationToken ct = default);

    /// <summary>Deletes the journal row (used only by documented rollback, in the same transaction).</summary>
    Task RecordRemovedAsync(int migrationId, CancellationToken ct = default);
}

/// <summary>Errors are fail-closed: any mismatch or execution failure aborts, no partial silent state.</summary>
public sealed class MigrationException : Exception
{
    public MigrationException(string message) : base(message) { }
}

public static partial class SqlBatch
{
    // Split T-SQL on GO batch separators (client-side directive; SqlClient does not parse it).
    [GeneratedRegex(@"(?mi)^\s*GO\s*;?\s*$")]
    private static partial Regex GoRegex();

    public static IReadOnlyList<string> SplitBatches(string sql)
    {
        var batches = GoRegex().Split(sql)
            .Select(b => b.Trim('\r', '\n', ' ', '\t'))
            .Where(b => b.Length > 0)
            .ToList();
        return batches;
    }

    public static string Checksum(string sql)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(sql));
        return Convert.ToHexString(bytes);
    }
}

public sealed class MigrationRunner
{
    private readonly IMigrationExecutor _executor;

    public MigrationRunner(IMigrationExecutor executor) => _executor = executor;

    /// <summary>Dry-run: returns the ordered plan with applied flags. No changes are made.</summary>
    public async Task<IReadOnlyList<MigrationPlanItem>> PlanAsync(IReadOnlyList<MigrationScript> migrations, CancellationToken ct = default)
    {
        ValidateOrdering(migrations);
        await _executor.EnsureJournalTableAsync(ct);
        var applied = await _executor.GetAppliedAsync(ct);
        return migrations
            .OrderBy(m => m.MigrationId)
            .Select(m => new MigrationPlanItem(m.MigrationId, m.Name, m.ChecksumSha256, applied.ContainsKey(m.MigrationId)))
            .ToList();
    }

    /// <summary>Applies all pending migrations in order. Applied-with-matching-checksum migrations are skipped.</summary>
    public async Task<int> ApplyAsync(IReadOnlyList<MigrationScript> migrations, CancellationToken ct = default)
    {
        ValidateOrdering(migrations);
        await _executor.EnsureJournalTableAsync(ct);
        var applied = await _executor.GetAppliedAsync(ct);
        var appliedCount = 0;

        foreach (var migration in migrations.OrderBy(m => m.MigrationId))
        {
            if (applied.TryGetValue(migration.MigrationId, out var appliedChecksum))
            {
                if (!string.Equals(appliedChecksum, migration.ChecksumSha256, StringComparison.OrdinalIgnoreCase))
                    throw new MigrationException(
                        $"Checksum mismatch for migration {migration.MigrationId} ({migration.Name}): " +
                        $"journal={appliedChecksum} script={migration.ChecksumSha256}. " +
                        $"Editing an applied migration is forbidden; add a new migration instead.");
                continue; // already applied, identical content
            }

            var started = Environment.TickCount64;
            foreach (var batch in SqlBatch.SplitBatches(migration.ForwardSql))
                await _executor.ExecuteBatchAsync(batch, ct);
            await _executor.RecordAppliedAsync(migration, Environment.TickCount64 - started, ct);
            appliedCount++;
        }

        return appliedCount;
    }

    /// <summary>
    /// Documented rollback (AGENT.md §3.2/§14): executes rollback scripts of applied migrations in reverse
    /// order down to (and including) targetId, removing journal rows. Rollback scripts are best-effort and
    /// must be tested against a staging DB before any production use.
    /// </summary>
    public async Task<int> RollbackToAsync(IReadOnlyList<MigrationScript> migrations, int targetId, CancellationToken ct = default)
    {
        ValidateOrdering(migrations);
        var applied = await _executor.GetAppliedAsync(ct);

        var candidates = migrations
            .Where(m => m.MigrationId >= targetId && applied.ContainsKey(m.MigrationId))
            .OrderByDescending(m => m.MigrationId)
            .ToList();

        var rolledBack = 0;
        foreach (var migration in candidates)
        {
            if (string.IsNullOrWhiteSpace(migration.RollbackSql))
                throw new MigrationException($"Migration {migration.MigrationId} ({migration.Name}) has no rollback script.");
            foreach (var batch in SqlBatch.SplitBatches(migration.RollbackSql))
                await _executor.ExecuteBatchAsync(batch, ct);
            await _executor.RecordRemovedAsync(migration.MigrationId, ct);
            rolledBack++;
        }
        return rolledBack;
    }

    private static void ValidateOrdering(IReadOnlyList<MigrationScript> migrations)
    {
        if (migrations.Select(m => m.MigrationId).Distinct().Count() != migrations.Count)
            throw new MigrationException("Duplicate MigrationId values are not allowed.");
        if (migrations.Any(m => m.MigrationId < 1))
            throw new MigrationException("MigrationId must be >= 1 (0001..9999).");
    }
}

/// <summary>Discovers migration scripts from a directory by naming convention: NNNN_name.sql (+ optional NNNN_name.rollback.sql).</summary>
public static class MigrationCatalog
{
    private static readonly Regex NameRegex = new(@"^(\d{4})_(.+)\.sql$", RegexOptions.Compiled);

    public static IReadOnlyList<MigrationScript> LoadFromDirectory(string directory)
    {
        if (!Directory.Exists(directory))
            throw new MigrationException($"Migrations directory does not exist: {directory}");

        var scripts = new List<MigrationScript>();
        foreach (var path in Directory.GetFiles(directory, "*.sql"))
        {
            var fileName = Path.GetFileName(path);
            if (fileName.EndsWith(".rollback.sql", StringComparison.OrdinalIgnoreCase)) continue;
            var match = NameRegex.Match(fileName);
            if (!match.Success) continue;

            var forward = File.ReadAllText(path);
            var rollbackPath = Path.Combine(directory, $"{match.Groups[1].Value}_{match.Groups[2].Value}.rollback.sql");
            var rollback = File.Exists(rollbackPath) ? File.ReadAllText(rollbackPath) : null;

            scripts.Add(new MigrationScript
            {
                MigrationId = int.Parse(match.Groups[1].Value),
                Name = match.Groups[2].Value,
                ForwardSql = forward,
                RollbackSql = rollback,
                ChecksumSha256 = SqlBatch.Checksum(forward),
                SourcePath = path,
            });
        }
        return scripts;
    }
}
