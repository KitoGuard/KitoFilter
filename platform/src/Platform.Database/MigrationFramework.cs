// Product-owned Filter DB: immutable forward scripts and atomic per-migration transactions.
// No changes to customer game databases. Live SQL Server acceptance remains gated on B-2.
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Platform.Database;

public sealed record MigrationScript
{
    public required int MigrationId { get; init; }
    public required string Name { get; init; }
    public required string ForwardSql { get; init; }
    public string? RollbackSql { get; init; }
    public required string ChecksumSha256 { get; init; }
    public required string SourcePath { get; init; }
}

public sealed record MigrationPlanItem(int MigrationId, string Name, string ChecksumSha256, bool AlreadyApplied);

public interface IMigrationExecutor
{
    Task EnsureJournalTableAsync(CancellationToken ct = default);
    /// <summary>Read-only. A missing journal is an empty journal, not permission to create one.</summary>
    Task<IReadOnlyDictionary<int, string>> GetAppliedAsync(CancellationToken ct = default);
    /// <summary>Acquires the database migration lock. Dispose without Commit must roll back.</summary>
    Task<IMigrationTransaction> BeginMigrationAsync(CancellationToken ct = default);
}

/// <summary>All GO batches and the journal change share this transaction and connection.</summary>
public interface IMigrationTransaction : IAsyncDisposable
{
    Task<IReadOnlyDictionary<int, string>> GetAppliedAsync(CancellationToken ct = default);
    Task ExecuteBatchAsync(string batch, CancellationToken ct = default);
    Task RecordAppliedAsync(MigrationScript migration, long durationMs, CancellationToken ct = default);
    Task RecordRemovedAsync(int migrationId, CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
}

public sealed class MigrationException : Exception
{
    public MigrationException(string message) : base(message) { }
}

public static partial class SqlBatch
{
    [GeneratedRegex(@"(?mi)^\s*GO\s*;?\s*$")]
    private static partial Regex GoRegex();

    // Migration scripts must put GO on a line by itself and not inside multiline literals/comments.
    // These are reviewed local scripts, not an arbitrary SQL interpreter or client SQL channel.
    public static IReadOnlyList<string> SplitBatches(string sql) => GoRegex().Split(sql)
        .Select(b => b.Trim('\r', '\n', ' ', '\t')).Where(b => b.Length > 0).ToArray();

    public static string Checksum(string sql) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sql)));
}

public sealed class MigrationRunner
{
    private readonly IMigrationExecutor _executor;
    public MigrationRunner(IMigrationExecutor executor) => _executor = executor ?? throw new ArgumentNullException(nameof(executor));

    public async Task<IReadOnlyList<MigrationPlanItem>> PlanAsync(IReadOnlyList<MigrationScript> migrations, CancellationToken ct = default)
    {
        ValidateScripts(migrations);
        var applied = await _executor.GetAppliedAsync(ct);
        ValidateJournal(migrations, applied);
        return migrations.OrderBy(m => m.MigrationId)
            .Select(m => new MigrationPlanItem(m.MigrationId, m.Name, m.ChecksumSha256, applied.ContainsKey(m.MigrationId))).ToArray();
    }

    public async Task<int> ApplyAsync(IReadOnlyList<MigrationScript> migrations, CancellationToken ct = default)
    {
        ValidateScripts(migrations);
        // Preflight all checksums before any migration is applied.
        ValidateJournal(migrations, await _executor.GetAppliedAsync(ct));
        await _executor.EnsureJournalTableAsync(ct);
        int count = 0;
        foreach (var migration in migrations.OrderBy(m => m.MigrationId))
        {
            ct.ThrowIfCancellationRequested();
            await using var tx = await _executor.BeginMigrationAsync(ct);
            // Re-read under the exclusive lock: two runners must not execute the same script.
            var applied = await tx.GetAppliedAsync(ct);
            ValidateJournal(migrations, applied);
            if (applied.ContainsKey(migration.MigrationId)) continue;
            long started = Environment.TickCount64;
            foreach (var batch in SqlBatch.SplitBatches(migration.ForwardSql))
                await tx.ExecuteBatchAsync(batch, ct);
            await tx.RecordAppliedAsync(migration, Environment.TickCount64 - started, ct);
            await tx.CommitAsync(ct);
            count++;
        }
        return count;
    }

    /// <summary>Inclusive target; all candidate rollback scripts are preflighted before changes.</summary>
    public async Task<int> RollbackToAsync(IReadOnlyList<MigrationScript> migrations, int targetId, CancellationToken ct = default)
    {
        ValidateScripts(migrations);
        if (targetId is < 1 or > 9999) throw new MigrationException("Rollback target must be 0001..9999.");
        var applied = await _executor.GetAppliedAsync(ct);
        ValidateJournal(migrations, applied);
        var candidates = migrations.Where(m => m.MigrationId >= targetId && applied.ContainsKey(m.MigrationId))
            .OrderByDescending(m => m.MigrationId).ToArray();
        foreach (var m in candidates)
            if (string.IsNullOrWhiteSpace(m.RollbackSql))
                throw new MigrationException($"Migration {m.MigrationId} ({m.Name}) has no rollback script.");
        int count = 0;
        foreach (var migration in candidates)
        {
            await using var tx = await _executor.BeginMigrationAsync(ct);
            var current = await tx.GetAppliedAsync(ct);
            ValidateJournal(migrations, current);
            if (!current.ContainsKey(migration.MigrationId)) continue;
            foreach (var batch in SqlBatch.SplitBatches(migration.RollbackSql!))
                await tx.ExecuteBatchAsync(batch, ct);
            // Rollback scripts must preserve the framework journal until this removal succeeds.
            await tx.RecordRemovedAsync(migration.MigrationId, ct);
            await tx.CommitAsync(ct);
            count++;
        }
        return count;
    }

    private static void ValidateScripts(IReadOnlyList<MigrationScript> migrations)
    {
        if (migrations.Select(m => m.MigrationId).Distinct().Count() != migrations.Count)
            throw new MigrationException("Duplicate MigrationId values are not allowed.");
        foreach (var m in migrations)
        {
            if (m.MigrationId is < 1 or > 9999) throw new MigrationException("MigrationId must be 0001..9999.");
            if (string.IsNullOrWhiteSpace(m.Name) || m.Name.Length > 128 || string.IsNullOrWhiteSpace(m.ForwardSql))
                throw new MigrationException("Migration name and forward SQL are required.");
            if (!string.Equals(SqlBatch.Checksum(m.ForwardSql), m.ChecksumSha256, StringComparison.OrdinalIgnoreCase))
                throw new MigrationException($"Script checksum does not match its content for migration {m.MigrationId}.");
        }
    }

    private static void ValidateJournal(IReadOnlyList<MigrationScript> migrations, IReadOnlyDictionary<int, string> applied)
    {
        var scripts = migrations.ToDictionary(m => m.MigrationId);
        foreach (var (id, checksum) in applied)
        {
            if (!scripts.TryGetValue(id, out var script))
                throw new MigrationException($"Journal contains migration {id} not present in this catalog; use the matching release catalog.");
            if (!string.Equals(checksum, script.ChecksumSha256, StringComparison.OrdinalIgnoreCase))
                throw new MigrationException($"Checksum mismatch for migration {id} ({script.Name}). Editing an applied migration is forbidden; add a new migration.");
        }
    }
}

public static class MigrationCatalog
{
    private static readonly Regex NameRegex = new(@"^(\d{4})_(.+)\.sql$", RegexOptions.Compiled);
    public static IReadOnlyList<MigrationScript> LoadFromDirectory(string directory)
    {
        if (!Directory.Exists(directory)) throw new MigrationException($"Migrations directory does not exist: {directory}");
        var scripts = new List<MigrationScript>();
        foreach (var path in Directory.GetFiles(directory, "*.sql"))
        {
            var fileName = Path.GetFileName(path);
            if (fileName.EndsWith(".rollback.sql", StringComparison.OrdinalIgnoreCase)) continue;
            var match = NameRegex.Match(fileName);
            if (!match.Success) continue;
            string forward = File.ReadAllText(path);
            string rollbackPath = Path.Combine(directory, $"{match.Groups[1].Value}_{match.Groups[2].Value}.rollback.sql");
            scripts.Add(new MigrationScript
            {
                MigrationId = int.Parse(match.Groups[1].Value), Name = match.Groups[2].Value,
                ForwardSql = forward, RollbackSql = File.Exists(rollbackPath) ? File.ReadAllText(rollbackPath) : null,
                ChecksumSha256 = SqlBatch.Checksum(forward), SourcePath = path,
            });
        }
        return scripts.OrderBy(m => m.MigrationId).ToArray();
    }
}
