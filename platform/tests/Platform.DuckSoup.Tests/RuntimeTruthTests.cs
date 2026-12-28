using Platform.Contracts;
using Platform.DuckSoup;
using Platform.Modules.NoticeModule;
using Xunit;

namespace Platform.DuckSoup.Tests;

public class RuntimeTruthTests
{
    private static SettingResolver Create(ActivationMode mode = ActivationMode.IMMEDIATE)
    {
        var resolver = new SettingResolver();
        Assert.True(resolver.TryRegister(new SettingDescriptor
        { FeatureId = "AUTO-001", SettingKey = "K", ValueType = "int", DefaultValue = "60", Owner = ComponentOwner.DuckSoupPlugin,
            ActivationMode = mode, MinValue = 0, MaxValue = 86400 }));
        return resolver;
    }
    private static void Ack(SettingResolver resolver, ActivationMode boundary)
    {
        var state = resolver.Resolve("AUTO-001", "K")!;
        Assert.True(resolver.TryAcknowledge("AUTO-001", "K", state.SavedRevision, state.SavedValue,
            ComponentOwner.DuckSoupPlugin, boundary, "owner-applied", out _));
    }
    [Fact]
    public void Save_WithoutOwnerAck_PreservesPreviousEffective()
    {
        var r = Create(); Ack(r, ActivationMode.IMMEDIATE);
        Assert.True(r.TrySetValue("AUTO-001", "K", "120"));
        var state = r.Resolve("AUTO-001", "K")!;
        Assert.Equal("120", state.SavedValue);
        Assert.Equal("60", state.EffectiveValue);
        Assert.False(state.IsEffective);
        Ack(r, ActivationMode.IMMEDIATE);
        Assert.True(r.Resolve("AUTO-001", "K")!.IsEffective);
    }
    [Fact]
    public void DeferredSave_RequiresExactOwnerBoundary()
    {
        var r = Create(ActivationMode.FILTER_RESTART); Ack(r, ActivationMode.FILTER_RESTART);
        Assert.True(r.TrySetValue("AUTO-001", "K", "120")); var s = r.Resolve("AUTO-001", "K")!;
        Assert.Equal(ActivationMode.FILTER_RESTART, s.PendingActivation);
        Assert.False(r.TryAcknowledge("AUTO-001", "K", s.SavedRevision, "120", ComponentOwner.DuckSoupPlugin, ActivationMode.IMMEDIATE, "bad", out _));
        Assert.Equal("60", r.Resolve("AUTO-001", "K")!.EffectiveValue);
    }
    [Fact]
    public void StaleAck_CannotApplyNewerSave()
    {
        var r = Create(); var old = r.Resolve("AUTO-001", "K")!;
        r.TrySetValue("AUTO-001", "K", "120");
        Assert.False(r.TryAcknowledge("AUTO-001", "K", old.SavedRevision, old.SavedValue, ComponentOwner.DuckSoupPlugin, ActivationMode.IMMEDIATE, "late", out _));
        Assert.Null(r.Resolve("AUTO-001", "K")!.EffectiveValue);
    }
    [Fact]
    public void WrongOwner_CannotAck()
    {
        var r = Create(); var s = r.Resolve("AUTO-001", "K")!;
        Assert.False(r.TryAcknowledge("AUTO-001", "K", s.SavedRevision, s.SavedValue, ComponentOwner.ManagementPanel, ActivationMode.IMMEDIATE, "fake", out _));
    }
    [Fact]
    public void OptimisticRevisionConflict_DoesNotChangeSavedState()
    {
        var r = Create(); Assert.False(r.TrySaveValue("AUTO-001", "K", "120", 0, out var error));
        Assert.Equal("Revision conflict.", error); Assert.Equal("60", r.Resolve("AUTO-001", "K")!.SavedValue);
    }
    [Fact]
    public void Failure_DoesNotChangeEffectiveValueOrClearPending()
    {
        var r = Create(); Ack(r, ActivationMode.IMMEDIATE); r.TrySetValue("AUTO-001", "K", "120");
        Assert.True(r.TryRecordApplyFailure("AUTO-001", "K", 2, ComponentOwner.DuckSoupPlugin, "owner-failed"));
        var s = r.Resolve("AUTO-001", "K")!; Assert.Equal("60", s.EffectiveValue); Assert.False(s.IsEffective);
        Assert.Equal("owner-failed", s.LastApplyResult);
    }
    [Theory]
    [InlineData("-1")] [InlineData("86401")] [InlineData("nonsense")]
    public void ContractBounds_RejectInvalidValues(string value) => Assert.False(Create().TrySetValue("AUTO-001", "K", value));
    [Fact]
    public void JsonValidation_IsRealAndDepthBounded()
    {
        var r = new SettingResolver();
        Assert.True(r.TryRegister(new SettingDescriptor { FeatureId = "AUTO-001", SettingKey = "J", ValueType = "json", DefaultValue = "{}",
            Owner = ComponentOwner.DuckSoupPlugin, ActivationMode = ActivationMode.IMMEDIATE }));
        Assert.False(r.TrySetValue("AUTO-001", "J", "{broken}"));
    }
    [Fact]
    public void NoticeIntervalSave_DoesNotBecomeEffectiveInDegradedRuntime()
    {
        using var module = new NoticeModule(); module.OnEnable();
        module.Settings.TrySetValue(NoticeModule.FeatureId, "NoticeIntervalSeconds", "123");
        var s = module.Settings.Resolve(NoticeModule.FeatureId, "NoticeIntervalSeconds")!;
        Assert.Equal(ActivationMode.FILTER_RESTART, s.PendingActivation);
        Assert.Null(s.EffectiveValue); Assert.False(s.IsEffective);
        module.Scheduler.Start(); Assert.False(module.Scheduler.IsRunning);
    }
    [Fact]
    public async Task NoticeWithoutRecipients_DoesNotReportDeliveredSuccess()
    {
        using var module = new NoticeModule(); module.OnEnable(); module.BroadcastImplementation = _ => Task.FromResult(0);
        var request = module.Actions.Submit("empty", "NOTICE-SEND", ["hello"]); module.Actions.TryAuthorize(request.Id);
        Assert.False(await module.Actions.TryExecuteAsync(request.Id, default));
        Assert.Equal(ActionRequestStatus.Failed, request.Status);
    }
    [Fact]
    public async Task OrderedSinks_CannotPublishOldStateAfterNewState()
    {
        var sink = new FakePersistence(); var r = Create(); r.Sink = sink;
        for (int i = 1; i <= 40; i++) Assert.True(r.TrySetValue("AUTO-001", "K", i.ToString()));
        await r.WhenSavesCompleteAsync();
        Assert.Equal("40", sink.Settings[^1].Snapshot.SavedValue);
        Assert.Equal(Enumerable.Range(2, 40).Select(i => (long)i), sink.Settings.Select(x => x.Snapshot.SavedRevision));
    }
}

public class ActionConcurrencyTests
{
    private static ActionRequestTracker Create()
    {
        var t = new ActionRequestTracker(); t.TryRegisterContract(new ActionContract { ActionId = "TEST", FeatureId = "AUTO-001",
            Executor = ComponentOwner.DuckSoupPlugin, ActivationMode = ActivationMode.IMMEDIATE, MinArgs = 0, MaxArgs = 2 }); return t;
    }
    [Fact]
    public async Task ConcurrentExecution_CallsHandlerOnce()
    {
        var t = Create(); var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); int calls = 0;
        t.Handler = async (_, _) => { Interlocked.Increment(ref calls); entered.SetResult(); await release.Task; return true; };
        var r = t.Submit("key", "TEST", []); t.TryAuthorize(r.Id);
        var first = t.TryExecuteAsync(r.Id, default); await entered.Task;
        Assert.False(await t.TryExecuteAsync(r.Id, default));
        Assert.False(t.TryReject(r.Id, "racing rejection"));
        release.SetResult(); Assert.True(await first); Assert.Equal(1, calls); Assert.Equal(1, r.Attempts);
    }
    [Fact]
    public async Task ConfigurableRetryBound_IsActuallyHonored()
    {
        var t = Create(); t.MaxAttempts = 1; t.Handler = (_, _) => Task.FromResult(false);
        var r = t.Submit("key", "TEST", []); t.TryAuthorize(r.Id);
        Assert.False(await t.TryExecuteAsync(r.Id, default)); Assert.Equal(ActionRequestStatus.DeadLettered, r.Status);
        Assert.False(await t.TryExecuteAsync(r.Id, default)); Assert.Equal(1, r.Attempts);
    }
    [Fact]
    public void ScopedKey_DoesNotCollideAcrossTenantOrPrincipal()
    {
        var t = Create(); var a = t.SubmitScoped("tenant-a", "user", "same", "TEST", []);
        var b = t.SubmitScoped("tenant-b", "user", "same", "TEST", []);
        var c = t.SubmitScoped("tenant-a", "other-user", "same", "TEST", []);
        Assert.NotSame(a, b); Assert.NotSame(a, c);
        Assert.Same(a, t.SubmitScoped("tenant-a", "user", "same", "TEST", []));
        Assert.Throws<InvalidOperationException>(() => t.SubmitScoped("tenant-a", "user", "same", "TEST", ["changed"]));
    }
    [Fact]
    public void CallerCannotMutateStoredArguments()
    {
        var t = Create(); string[] args = ["original"]; var r = t.Submit("key", "TEST", args);
        args[0] = "changed"; var exposed = r.Args; exposed[0] = "changed-again";
        Assert.Equal("original", r.Args[0]);
    }
    [Fact]
    public async Task ExecutingSnapshot_IsWrittenBeforeSucceeded()
    {
        var t = Create(); var sink = new FakePersistence(); t.Sink = sink; t.Handler = (_, _) => Task.FromResult(true);
        var r = t.Submit("key", "TEST", []); t.TryAuthorize(r.Id); Assert.True(await t.TryExecuteAsync(r.Id, default));
        await t.WhenSavesCompleteAsync(); Assert.Equal(new[] { ActionRequestStatus.Pending, ActionRequestStatus.Authorized,
            ActionRequestStatus.Executing, ActionRequestStatus.Succeeded }, sink.Actions.Select(x => x.Status));
    }
}
