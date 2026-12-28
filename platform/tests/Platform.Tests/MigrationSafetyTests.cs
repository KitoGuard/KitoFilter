using Platform.Contracts;
using Platform.Database;
using Xunit;

namespace Platform.Tests;

public class MigrationSafetyTests
{
    private static MigrationScript Script(int id, string sql, string? rollback = "DROP TABLE x;") => new()
    { MigrationId = id, Name = "test", ForwardSql = sql, RollbackSql = rollback, ChecksumSha256 = SqlBatch.Checksum(sql), SourcePath = "test" };

    [Fact]
    public async Task FailedSecondBatch_RollsBackFirstBatch_AndJournal()
    {
        var executor = new FakeExecutor { FailOnMarker = true };
        await Assert.ThrowsAsync<InvalidOperationException>(() => new MigrationRunner(executor).ApplyAsync([
            Script(1, "CREATE TABLE x (id int);\nGO\nTHROW_TEST;") ]));
        Assert.Empty(executor.ExecutedBatches);
        Assert.Empty(executor.Journal);
        Assert.Equal(1, executor.Rollbacks);
    }
    [Fact]
    public async Task JournalFailure_RollsBackAllBatches()
    {
        var executor = new FakeExecutor { FailJournal = true };
        await Assert.ThrowsAsync<InvalidOperationException>(() => new MigrationRunner(executor).ApplyAsync([Script(1, "SELECT 1;\nGO\nSELECT 2;")]));
        Assert.Empty(executor.ExecutedBatches);
        Assert.Empty(executor.Journal);
    }
    [Fact]
    public async Task CommitFailure_DoesNotPublishAppliedState()
    {
        var executor = new FakeExecutor { FailCommit = true };
        await Assert.ThrowsAsync<InvalidOperationException>(() => new MigrationRunner(executor).ApplyAsync([Script(1, "SELECT 1;")]));
        Assert.Empty(executor.ExecutedBatches);
        Assert.Empty(executor.Journal);
    }
    [Fact]
    public async Task Plan_NeverEnsuresJournal_OrBeginsWrites()
    {
        var executor = new FakeExecutor();
        var plan = await new MigrationRunner(executor).PlanAsync([Script(1, "SELECT 1;")]);
        Assert.Single(plan);
        Assert.Equal(0, executor.EnsureCalls);
        Assert.Empty(executor.Journal);
        Assert.Equal(0, executor.Rollbacks);
    }
    [Fact]
    public async Task Plan_RejectsEditedAppliedScript()
    {
        var executor = new FakeExecutor();
        var runner = new MigrationRunner(executor);
        await runner.ApplyAsync([Script(1, "SELECT 1;")]);
        await Assert.ThrowsAsync<MigrationException>(() => runner.PlanAsync([Script(1, "SELECT 2;")]));
    }
    [Fact]
    public async Task UnknownJournalVersion_FailsClosed()
    {
        var executor = new FakeExecutor(); executor.Journal[2] = SqlBatch.Checksum("SELECT 2;");
        await Assert.ThrowsAsync<MigrationException>(() => new MigrationRunner(executor).ApplyAsync([Script(1, "SELECT 1;")]));
        Assert.Empty(executor.ExecutedBatches);
        Assert.Equal(0, executor.EnsureCalls);
    }
    [Fact]
    public async Task Rollback_PreflightsAllScriptsBeforeRemovingAny()
    {
        var executor = new FakeExecutor(); var runner = new MigrationRunner(executor);
        var scripts = new[] { Script(1, "SELECT 1;", null), Script(2, "SELECT 2;") };
        await runner.ApplyAsync(scripts);
        await Assert.ThrowsAsync<MigrationException>(() => runner.RollbackToAsync(scripts, 1));
        Assert.Empty(executor.Removed);
        Assert.Equal(2, executor.Journal.Count);
    }
    [Fact]
    public async Task RollbackFailure_PreservesJournalAndPreviousState()
    {
        var executor = new FakeExecutor(); var runner = new MigrationRunner(executor);
        var scripts = new[] { Script(1, "SELECT 1;", "DROP TABLE x;\nGO\nTHROW_TEST;") };
        await runner.ApplyAsync(scripts); executor.FailOnMarker = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.RollbackToAsync(scripts, 1));
        Assert.Single(executor.Journal);
        Assert.Single(executor.ExecutedBatches);
        Assert.Empty(executor.Removed);
    }
    [Fact]
    public async Task TamperedDeclaredChecksum_IsRejectedBeforeWrites()
    {
        var executor = new FakeExecutor();
        await Assert.ThrowsAsync<MigrationException>(() => new MigrationRunner(executor).ApplyAsync([Script(1, "SELECT 1;") with { ChecksumSha256 = new string('0', 64) }]));
        Assert.Equal(0, executor.EnsureCalls);
    }
    [Theory]
    [InlineData(0)] [InlineData(10000)]
    public async Task InvalidVersion_IsRejected(int id)
        => await Assert.ThrowsAsync<MigrationException>(() => new MigrationRunner(new FakeExecutor()).PlanAsync([Script(id, "SELECT 1;")]));

    [Fact]
    public void SettingNullEquality_DoesNotPretendRuntimeWasAcknowledged()
    {
        var snapshot = new SettingSnapshot { SettingKey = "K" };
        Assert.False(snapshot.IsEffective);
        Assert.False((snapshot with { HasRuntimeAcknowledgement = true, PendingActivation = ActivationMode.NEXT_LOGIN }).IsEffective);
    }

    [Fact]
    public void InitialRollback_CoversAllFilterTables_AndPreservesJournal()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "AGENT.md"))) root = Directory.GetParent(root)!.FullName;
        string forward = File.ReadAllText(Path.Combine(root, "platform/migrations/0001_initial_filter_db.sql"));
        string rollback = File.ReadAllText(Path.Combine(root, "platform/migrations/0001_initial_filter_db.rollback.sql"));
        var names = System.Text.RegularExpressions.Regex.Matches(forward, @"CREATE TABLE (filter\.\w+)")
            .Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(9, names.Length);
        foreach (string name in names) Assert.Contains("DROP TABLE " + name + ";", rollback);
        Assert.DoesNotContain("DROP TABLE platform.__SchemaMigration", rollback);
        Assert.DoesNotContain("SRO_VT_", forward);
    }
}
