using Platform.Contracts;
using Platform.DuckSoup;
using Xunit;

namespace Platform.DuckSoup.Tests;

public class PersistenceTruthTests
{
    private sealed class Sink : IPersistence
    {
        public bool IsAvailable => true;
        public bool Fail, Throw;
        public Task<PersistenceOutcome> SaveSettingSnapshotAsync(SettingDescriptor d, SettingSnapshot s, string type, string id, CancellationToken ct)
            => Throw ? throw new InvalidOperationException("test-only failure") : Task.FromResult(Fail ? PersistenceOutcome.Fail("test-only failed write") : PersistenceOutcome.Ok());
        public Task<PersistenceOutcome> SaveActionRequestAsync(ActionRequestSnapshot s, CancellationToken ct) => Task.FromResult(PersistenceOutcome.Ok());
    }
    private static SettingResolver Create()
    {
        var r=new SettingResolver();r.TryRegister(new SettingDescriptor{FeatureId="AUTO-001",SettingKey="K",ValueType="int",DefaultValue="60",Owner=ComponentOwner.DuckSoupPlugin,ActivationMode=ActivationMode.IMMEDIATE});return r;
    }
    [Fact]
    public void DefaultAndVolatileMemorySavesNeverClaimDbPersistence()
    {
        var r=Create();Assert.False(r.Resolve("AUTO-001","K")!.IsPersisted);
        r.TrySetValue("AUTO-001","K","120");Assert.False(r.Resolve("AUTO-001","K")!.IsPersisted);Assert.Equal(0,r.Resolve("AUTO-001","K")!.PersistedRevision);
    }
    [Fact]
    public async Task SuccessfulSinkConfirmationDoesNotImplyRuntimeApplication()
    {
        var r=Create();r.Sink=new Sink();r.TrySetValue("AUTO-001","K","120");await r.WhenSavesCompleteAsync();
        var state=r.Resolve("AUTO-001","K")!;Assert.True(state.IsPersisted);Assert.Equal(2,state.PersistedRevision);Assert.False(state.IsEffective);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public async Task FailedOrThrownSavePreservesPriorConfirmedRevision_AndAppliedStateIsIndependent(bool throws)
    {
        var r=Create();var sink=new Sink();r.Sink=sink;r.TrySetValue("AUTO-001","K","120");await r.WhenSavesCompleteAsync();
        sink.Fail=!throws;sink.Throw=throws;r.TrySetValue("AUTO-001","K","180");
        Assert.True(r.TryAcknowledge("AUTO-001","K",3,"180",ComponentOwner.DuckSoupPlugin,ActivationMode.IMMEDIATE,"test-owner-applied",out _));
        await r.WhenSavesCompleteAsync();var state=r.Resolve("AUTO-001","K")!;
        Assert.True(state.IsEffective);Assert.False(state.IsPersisted);Assert.Equal(2,state.PersistedRevision);Assert.Equal("persistence-not-confirmed",state.LastPersistenceResult);
    }
    [Fact]
    public void HydrationConfirmsSavedRevision_NotPreviousProcessEffectiveState()
    {
        var r=Create();Assert.True(r.RestoreSavedSnapshot("AUTO-001",new SettingSnapshot{SettingKey="K",SavedValue="120",SavedRevision=7,EffectiveRevision=7,EffectiveValue="120",HasRuntimeAcknowledgement=true}));
        var state=r.Resolve("AUTO-001","K")!;Assert.True(state.IsPersisted);Assert.Equal(7,state.PersistedRevision);Assert.False(state.IsEffective);
    }
    [Fact]
    public void LatePersistenceResultCannotConfirmANewerSavedRevision()
    {
        var r=Create();r.TrySetValue("AUTO-001","K","120");r.TrySetValue("AUTO-001","K","180");
        r.RecordPersistenceOutcome("AUTO-001","K",2,PersistenceOutcome.Ok());
        var state=r.Resolve("AUTO-001","K")!;Assert.Equal(2,state.PersistedRevision);Assert.False(state.IsPersisted);
        r.RecordPersistenceOutcome("AUTO-001","K",99,PersistenceOutcome.Ok());Assert.Equal(2,r.Resolve("AUTO-001","K")!.PersistedRevision);
    }
}
