using Platform.Contracts;
using Platform.Database;
using Xunit;

namespace Platform.Tests;

public class SqlBatchTests
{
    [Fact]
    public void SplitBatches_splits_on_GO_lines_and_drops_empty()
    {
        const string sql = "SELECT 1;\nGO\n\nSELECT 2;\nGO\n";
        var batches = SqlBatch.SplitBatches(sql);
        Assert.Equal(2, batches.Count);
        Assert.Equal("SELECT 1;", batches[0]);
        Assert.Equal("SELECT 2;", batches[1]);
    }

    [Fact]
    public void SplitBatches_is_case_insensitive_and_tolerates_semicolon()
    {
        const string sql = "SELECT 1\ngo;\nSELECT 2\nGo\n";
        Assert.Equal(2, SqlBatch.SplitBatches(sql).Count);
    }

    [Fact]
    public void SplitBatches_keeps_go_inside_string_literal_single_line()
    {
        // 'GO' inside a single-line string is not a line-anchored separator
        const string sql = "SELECT 'GO' AS x;\nGO\nSELECT 2;\n";
        var batches = SqlBatch.SplitBatches(sql);
        Assert.Equal(2, batches.Count);
        Assert.Contains("'GO'", batches[0]);
        Assert.Equal("SELECT 2;", batches[1]);
    }

    [Fact]
    public void Checksum_is_stable_and_sensitive()
    {
        var a = SqlBatch.Checksum("CREATE TABLE t (id int);");
        Assert.Equal(64, a.Length);
        Assert.Equal(a, SqlBatch.Checksum("CREATE TABLE t (id int);"));
        Assert.NotEqual(a, SqlBatch.Checksum("CREATE TABLE t (id int NOT NULL);"));
    }
}

public class MigrationCatalogTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "pfdb-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void LoadFromDirectory_discovers_forward_and_rollback()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "0001_init.sql"), "SELECT 1;\nGO\nSELECT 2;\n");
        File.WriteAllText(Path.Combine(_dir, "0001_init.rollback.sql"), "DROP TABLE x;");
        File.WriteAllText(Path.Combine(_dir, "0002_more.sql"), "SELECT 3;\n");
        File.WriteAllText(Path.Combine(_dir, "readme.txt"), "ignored");

        var migrations = MigrationCatalog.LoadFromDirectory(_dir);

        Assert.Equal(2, migrations.Count);
        var first = migrations.Single(m => m.MigrationId == 1);
        Assert.Equal("init", first.Name);
        Assert.Equal(SqlBatch.Checksum("SELECT 1;\nGO\nSELECT 2;\n"), first.ChecksumSha256);
        Assert.NotNull(first.RollbackSql);
        Assert.Contains("DROP TABLE x", first.RollbackSql);
        Assert.Null(migrations.Single(m => m.MigrationId == 2).RollbackSql);
    }

    [Fact]
    public void LoadFromDirectory_missing_directory_throws()
        => Assert.Throws<MigrationException>(() => MigrationCatalog.LoadFromDirectory(Path.Combine(_dir, "nope")));
}

// Test-only transactional model. This is not SQL Server/DDL acceptance evidence.
public class FakeExecutor : IMigrationExecutor
{
    public List<string> ExecutedBatches { get; } = new();
    public Dictionary<int, string> Journal { get; } = new();
    public List<int> Removed { get; } = new();
    public bool FailOnMarker { get; set; }
    public bool FailJournal { get; set; }
    public bool FailCommit { get; set; }
    public int EnsureCalls { get; private set; }
    public int Rollbacks { get; private set; }
    public Task EnsureJournalTableAsync(CancellationToken ct = default) { EnsureCalls++; return Task.CompletedTask; }
    public Task<IReadOnlyDictionary<int, string>> GetAppliedAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyDictionary<int, string>>(new Dictionary<int, string>(Journal));
    public Task<IMigrationTransaction> BeginMigrationAsync(CancellationToken ct = default)
        => Task.FromResult<IMigrationTransaction>(new Transaction(this));
    private sealed class Transaction(FakeExecutor owner) : IMigrationTransaction
    {
        private readonly List<string> _batches = new();
        private readonly Dictionary<int, string> _journal = new(owner.Journal);
        private readonly List<int> _removed = new();
        private bool _committed;
        public Task<IReadOnlyDictionary<int, string>> GetAppliedAsync(CancellationToken ct = default)
            => Task.FromResult<IReadOnlyDictionary<int, string>>(new Dictionary<int, string>(_journal));
        public Task ExecuteBatchAsync(string batch, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (owner.FailOnMarker && batch.Contains("THROW_TEST", StringComparison.Ordinal))
                throw new InvalidOperationException("simulated batch failure");
            _batches.Add(batch);
            return Task.CompletedTask;
        }
        public Task RecordAppliedAsync(MigrationScript migration, long durationMs, CancellationToken ct = default)
        {
            if (owner.FailJournal) throw new InvalidOperationException("simulated journal failure");
            _journal.Add(migration.MigrationId, migration.ChecksumSha256);
            return Task.CompletedTask;
        }
        public Task RecordRemovedAsync(int id, CancellationToken ct = default)
        { _journal.Remove(id); _removed.Add(id); return Task.CompletedTask; }
        public Task CommitAsync(CancellationToken ct = default)
        {
            if (owner.FailCommit) throw new InvalidOperationException("simulated commit failure");
            owner.ExecutedBatches.AddRange(_batches);
            owner.Journal.Clear(); foreach (var (id, sum) in _journal) owner.Journal.Add(id, sum);
            owner.Removed.AddRange(_removed);
            _committed = true;
            return Task.CompletedTask;
        }
        public ValueTask DisposeAsync() { if (!_committed) owner.Rollbacks++; return ValueTask.CompletedTask; }
    }
}

public class MigrationRunnerTests
{
    private static MigrationScript Script(int id, string name, string sql, string? rollback = null)
        => new()
        {
            MigrationId = id,
            Name = name,
            ForwardSql = sql,
            RollbackSql = rollback,
            ChecksumSha256 = SqlBatch.Checksum(sql),
            SourcePath = $"test://{id}_{name}",
        };

    private static readonly string Sql1 = "CREATE TABLE a (id int);\nGO\nINSERT INTO a VALUES (1);\n";
    private static readonly string Sql2 = "CREATE TABLE b (id int);\nGO\nTHROW_TEST_MARKER;\n";
    private static readonly string Sql3 = "CREATE TABLE c (id int);\n";

    [Fact]
    public async Task Apply_applies_pending_in_order_and_journals()
    {
        var fx = new FakeExecutor();
        var runner = new MigrationRunner(fx);
        var migrations = new List<MigrationScript> { Script(2, "second", Sql3), Script(1, "first", Sql1) };

        var applied = await runner.ApplyAsync(migrations);

        Assert.Equal(2, applied);
        Assert.Equal(3, fx.ExecutedBatches.Count); // 2 batches for 0001 + 1 batch for 0002
        Assert.Equal([.. SqlBatch.SplitBatches(Sql1), .. SqlBatch.SplitBatches(Sql3)], fx.ExecutedBatches);
        Assert.True(fx.Journal.ContainsKey(1) && fx.Journal.ContainsKey(2));
    }

    [Fact]
    public async Task Apply_is_idempotent_on_second_run()
    {
        var fx = new FakeExecutor();
        var runner = new MigrationRunner(fx);
        var migrations = new List<MigrationScript> { Script(1, "first", Sql1) };

        Assert.Equal(1, await runner.ApplyAsync(migrations));
        var countAfterFirst = fx.ExecutedBatches.Count;
        Assert.Equal(0, await runner.ApplyAsync(migrations));
        Assert.Equal(countAfterFirst, fx.ExecutedBatches.Count);
    }

    [Fact]
    public async Task Apply_fails_closed_on_checksum_mismatch()
    {
        var fx = new FakeExecutor();
        var runner = new MigrationRunner(fx);
        var migrations = new List<MigrationScript> { Script(1, "first", Sql1) };
        await runner.ApplyAsync(migrations);

        var edited = new List<MigrationScript> { Script(1, "first", Sql1 + "-- edited") };
        var ex = await Assert.ThrowsAsync<MigrationException>(() => runner.ApplyAsync(edited));
        Assert.Contains("Checksum mismatch", ex.Message);
    }

    [Fact]
    public async Task Apply_stops_on_failure_leaving_earlier_migrations_applied()
    {
        var fx = new FakeExecutor { FailOnMarker = true };
        var runner = new MigrationRunner(fx);
        var migrations = new List<MigrationScript>
        {
            Script(1, "first", Sql1),
            Script(2, "second", Sql2),   // second batch throws
            Script(3, "third", Sql3),
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.ApplyAsync(migrations));

        Assert.True(fx.Journal.ContainsKey(1), "0001 must remain applied");
        Assert.False(fx.Journal.ContainsKey(2), "0002 must not be journaled after failure");
        Assert.False(fx.Journal.ContainsKey(3), "0003 must never be attempted after failure");
    }

    [Fact]
    public async Task RollbackTo_runs_rollback_scripts_in_reverse_and_updates_journal()
    {
        var fx = new FakeExecutor();
        var runner = new MigrationRunner(fx);
        var migrations = new List<MigrationScript>
        {
            Script(1, "first", Sql1, "DROP TABLE a;"),
            Script(2, "second", Sql3, "DROP TABLE b;"),
        };
        await runner.ApplyAsync(migrations);

        var rolled = await runner.RollbackToAsync(migrations, targetId: 1);

        Assert.Equal(2, rolled);
        Assert.Equal([2, 1], fx.Removed); // reverse order
        Assert.Contains("DROP TABLE b;", fx.ExecutedBatches);
        Assert.Contains("DROP TABLE a;", fx.ExecutedBatches);
        Assert.Empty(fx.Journal);
    }

    [Fact]
    public async Task RollbackTo_throws_when_rollback_script_missing()
    {
        var fx = new FakeExecutor();
        var runner = new MigrationRunner(fx);
        var migrations = new List<MigrationScript> { Script(1, "first", Sql1, rollback: null) };
        await runner.ApplyAsync(migrations);

        await Assert.ThrowsAsync<MigrationException>(() => runner.RollbackToAsync(migrations, 1));
    }

    [Fact]
    public async Task Plan_reports_applied_flags_without_changes()
    {
        var fx = new FakeExecutor();
        var runner = new MigrationRunner(fx);
        var migrations = new List<MigrationScript> { Script(1, "first", Sql1) };

        var before = await runner.PlanAsync(migrations);
        Assert.False(before[0].AlreadyApplied);
        Assert.Empty(fx.ExecutedBatches);

        await runner.ApplyAsync(migrations);
        var after = await runner.PlanAsync(migrations);
        Assert.True(after[0].AlreadyApplied);
        Assert.Equal(before[0].ChecksumSha256, after[0].ChecksumSha256);
    }

    [Fact]
    public async Task Apply_rejects_duplicate_ids()
    {
        var runner = new MigrationRunner(new FakeExecutor());
        var migrations = new List<MigrationScript> { Script(1, "a", Sql1), Script(1, "b", Sql3) };
        await Assert.ThrowsAsync<MigrationException>(() => runner.ApplyAsync(migrations));
    }
}

public class ContractsTests
{
    [Fact]
    public void ActivationMode_covers_all_twelve_modes_from_agent_md()
    {
        var names = Enum.GetNames<ActivationMode>();
        Assert.Equal(
            new[]
            {
                "IMMEDIATE", "NEXT_OPERATION", "NEXT_TELEPORT", "NEXT_LOGIN", "CLIENT_RESTART", "CLIENT_UPDATE",
                "FILTER_RESTART", "GAMESERVER_RESTART", "SHARDMANAGER_RESTART", "DATABASE_MIGRATION",
                "INFRASTRUCTURE_CHANGE", "UNSUPPORTED",
            },
            names);
        Assert.Equal(12, names.Length);
    }

    [Theory]
    [InlineData("NET-001", true)]
    [InlineData("SEC-123", true)]
    [InlineData("PLAYER-1234", true)]
    [InlineData("net-001", false)]        // lowercase rejected
    [InlineData("NET-1", false)]          // needs 3 digits minimum
    [InlineData("FOO-001", false)]        // unknown domain
    [InlineData("NET001", false)]
    [InlineData("", false)]
    public void FeatureId_validation_enforces_agent_md_format(string id, bool expected)
        => Assert.Equal(expected, FeatureId.IsValid(id));

    [Fact]
    public void FeatureId_build_produces_padded_ids()
    {
        Assert.Equal("DIAG-007", FeatureId.Build(FeatureDomain.Diagnostics, 7));
        Assert.Throws<ArgumentException>(() => FeatureId.Build("XXX", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => FeatureId.Build(FeatureDomain.Data, 0));
    }

    [Fact]
    public void SettingSnapshot_is_effective_only_when_values_match()
    {
        var snapshot = new SettingSnapshot
        {
            SettingKey = "k",
            SavedValue = "4",
            EffectiveValue = "4", HasRuntimeAcknowledgement = true,
        };
        Assert.True(snapshot.IsEffective);

        var pending = snapshot with { EffectiveValue = "2" };
        Assert.False(pending.IsEffective);
        Assert.Null(pending.LastApplyResult);
    }
}
