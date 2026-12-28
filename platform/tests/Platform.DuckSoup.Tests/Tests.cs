using API;
using API.Server;
using API.Plugin;
using API.Command;
using Platform.Contracts;
using Platform.DuckSoup;
using Platform.Modules.NoticeModule;
using Xunit;

namespace Platform.DuckSoup.Tests;

public sealed class TestModule : FeatureModuleBase
{
    public override string Name => "TestModule";
    public override string Version => "0.1.0-test";
    public override string Author => "tests";
    public override ServerType ServerType => ServerType.None;

    public bool HandlerResult { get; set; } = true;

    protected override void OnInitializeContract()
    {
        FeatureRegistry.TryRegister("AUTO-001", "Scheduled commands/tasks (test registration)", ActivationMode.FILTER_RESTART);
        Settings.TryRegister(new SettingDescriptor
        {
            SettingKey = "Interval", FeatureId = "AUTO-001", ValueType = "int",
            DefaultValue = "60", ActivationMode = ActivationMode.IMMEDIATE, Owner = ComponentOwner.DuckSoupPlugin,
        });
        Settings.TryRegister(new SettingDescriptor
        {
            SettingKey = "Banner", FeatureId = "AUTO-001", ValueType = "string",
            DefaultValue = "hello", ActivationMode = ActivationMode.FILTER_RESTART, Owner = ComponentOwner.DuckSoupPlugin,
        });
        Actions.TryRegisterContract(new ActionContract
        {
            ActionId = "TEST-OP", FeatureId = "AUTO-001", MinArgs = 0, MaxArgs = 2,
            Executor = ComponentOwner.DuckSoupPlugin, ActivationMode = ActivationMode.IMMEDIATE,
        });
        Actions.Handler = (_, _) => Task.FromResult(HandlerResult);
    }
}

public class FeatureModuleLifecycleTests
{
    private static TestModule CreateEnabled()
    {
        var module = new TestModule();
        module.OnEnable();
        return module;
    }

    [Fact]
    public void OnEnable_InitializesContract()
    {
        TestModule module = CreateEnabled();
        Assert.True(module.ContractInitialized);
        Assert.Equal(1, module.FeatureRegistry.Count);
        Assert.Equal(2, module.Settings.Count);
        Assert.Equal(1, module.Actions.ContractCount);
    }

    [Fact]
    public void RegisterCommands_ExposesPlatformGroup()
    {
        TestModule module = CreateEnabled();
        List<Command> commands = module.RegisterCommands();
        Command command = Assert.Single(commands);
        Assert.Equal("platform", command.GetName());
    }

    [Fact]
    public void Commands_HandleEmptyAndUnknownArgsWithoutThrowing()
    {
        TestModule module = CreateEnabled();
        PlatformModuleCommand command = (PlatformModuleCommand)module.RegisterCommands().Single();
        command.Execute(null);
        command.Execute(Array.Empty<string>());
        command.Execute(new[] { "does-not-exist" });
        command.Execute(new[] { "status" });
        command.Execute(new[] { "features" });
        command.Execute(new[] { "settings", "AUTO-001" });
        command.Execute(new[] { "actions" });
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        TestModule module = CreateEnabled();
        module.Dispose();
        module.Dispose();
    }

    [Fact]
    public void OnEnable_CanRunTwice_RegistryStaysDeduplicated()
    {
        var module = new TestModule();
        module.OnEnable();
        module.OnEnable();
        Assert.Equal(1, module.FeatureRegistry.Count);
    }
}

public class FeatureRegistryTests
{
    [Fact]
    public void TryRegister_RejectsInvalidFeatureId()
    {
        var registry = new FeatureRegistry();
        Assert.False(registry.TryRegister("NOT-A-FEATURE", "x", ActivationMode.IMMEDIATE));
    }

    [Fact]
    public void TryRegister_RejectsDuplicateId()
    {
        var registry = new FeatureRegistry();
        Assert.True(registry.TryRegister("AUTO-001", "a", ActivationMode.IMMEDIATE));
        Assert.False(registry.TryRegister("AUTO-001", "b", ActivationMode.IMMEDIATE));
    }

    [Fact]
    public void Find_ReturnsRegistration()
    {
        var registry = new FeatureRegistry();
        registry.TryRegister("AUTO-001", "a", ActivationMode.NEXT_LOGIN);
        FeatureRegistration? registration = registry.Find("AUTO-001");
        Assert.NotNull(registration);
        Assert.Equal(ActivationMode.NEXT_LOGIN, registration!.DefaultActivation);
        Assert.Null(registry.Find("AUTO-002"));
    }
}

public class SettingResolverTests
{
    private static SettingResolver Create()
    {
        var resolver = new SettingResolver();
        resolver.TryRegister(new SettingDescriptor
        {
            SettingKey = "Interval", FeatureId = "AUTO-001", ValueType = "int",
            DefaultValue = "60", ActivationMode = ActivationMode.IMMEDIATE, Owner = ComponentOwner.DuckSoupPlugin,
        });
        return resolver;
    }

    [Fact]
    public void Resolve_UnknownSetting_ReturnsNull()
    {
        Assert.Null(Create().Resolve("AUTO-001", "Missing"));
    }

    [Fact]
    public void Resolve_Default_IsNotEffectiveUntilOwnerAcknowledges()
    {
        SettingSnapshot? snapshot = Create().Resolve("AUTO-001", "Interval");
        Assert.NotNull(snapshot);
        Assert.Equal("60", snapshot!.SavedValue);
        Assert.Null(snapshot.EffectiveValue);
        Assert.False(snapshot.IsEffective);
        Assert.Null(snapshot.LastApplyResult);
    }

    [Fact]
    public void TrySetValue_RejectsNonParseableValue()
    {
        Assert.False(Create().TrySetValue("AUTO-001", "Interval", "not-a-number"));
    }

    [Fact]
    public void TrySetValue_UnknownSetting_ReturnsFalse()
    {
        Assert.False(Create().TrySetValue("AUTO-999", "Interval", "10"));
    }

    [Fact]
    public void PendingActivation_MakesSnapshotNotEffective()
    {
        SettingResolver resolver = Create();
        Assert.True(resolver.TryRequestActivation("AUTO-001", "Interval", ActivationMode.FILTER_RESTART, out string? error));
        Assert.Null(error);

        SettingSnapshot? snapshot = resolver.Resolve("AUTO-001", "Interval");
        Assert.NotNull(snapshot);
        Assert.Equal(ActivationMode.FILTER_RESTART, snapshot!.PendingActivation);
        Assert.Null(snapshot.EffectiveValue);
        Assert.False(snapshot.IsEffective);
    }

    [Fact]
    public void PendingActivation_ThenMarkApplied_RestoresEffective()
    {
        SettingResolver resolver = Create();
        resolver.TryRequestActivation("AUTO-001", "Interval", ActivationMode.NEXT_LOGIN, out _);
        var pending = resolver.Resolve("AUTO-001", "Interval")!;
        Assert.True(resolver.TryAcknowledge("AUTO-001", "Interval", pending.SavedRevision, pending.SavedValue,
            ComponentOwner.DuckSoupPlugin, ActivationMode.NEXT_LOGIN, "applied-by-owner", out _));

        SettingSnapshot? snapshot = resolver.Resolve("AUTO-001", "Interval");
        Assert.True(snapshot!.IsEffective);
        Assert.Equal("applied-by-owner", snapshot.LastApplyResult);
        Assert.NotNull(snapshot.LastApplyAtUtc);
    }

    [Fact]
    public void TryRequestActivation_RejectsImmediate()
    {
        Assert.False(Create().TryRequestActivation("AUTO-001", "Interval", ActivationMode.IMMEDIATE, out string? error));
        Assert.NotNull(error);
    }

    [Fact]
    public void TryRegister_RejectsUnknownValueType()
    {
        var resolver = new SettingResolver();
        Assert.False(resolver.TryRegister(new SettingDescriptor
        {
            SettingKey = "X", FeatureId = "AUTO-001", ValueType = "float",
            DefaultValue = "1", ActivationMode = ActivationMode.IMMEDIATE, Owner = ComponentOwner.DuckSoupPlugin,
        }));
    }
}

public class ActionRequestTrackerTests
{
    private static ActionRequestTracker Create()
    {
        var tracker = new ActionRequestTracker();
        tracker.TryRegisterContract(new ActionContract
        {
            ActionId = "TEST-OP", FeatureId = "AUTO-001", MinArgs = 0, MaxArgs = 2,
            Executor = ComponentOwner.DuckSoupPlugin, ActivationMode = ActivationMode.IMMEDIATE,
        });
        return tracker;
    }

    [Fact]
    public void Submit_UnknownActionId_StartsRejected()
    {
        ActionRequestTracker tracker = Create();
        ActionRequestRecord record = tracker.Submit("k1", "NOPE", Array.Empty<string>());
        Assert.Equal(ActionRequestStatus.Rejected, record.Status);
        Assert.Null(record.Contract);
    }

    [Fact]
    public void Submit_IsIdempotentByIdempotencyKey()
    {
        ActionRequestTracker tracker = Create();
        ActionRequestRecord first = tracker.Submit("key", "TEST-OP", Array.Empty<string>());
        ActionRequestRecord second = tracker.Submit("key", "TEST-OP", Array.Empty<string>());
        Assert.Same(first, second);
        Assert.Equal(1, tracker.All.Count);
    }

    [Fact]
    public void Execute_WithoutAuthorize_IsRefused()
    {
        ActionRequestTracker tracker = Create();
        ActionRequestRecord record = tracker.Submit("k", "TEST-OP", Array.Empty<string>());
        Assert.False(tracker.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(ActionRequestStatus.Pending, record.Status);
    }

    [Fact]
    public void HappyPath_Pending_Authorized_Executing_Succeeded()
    {
        ActionRequestTracker tracker = Create();
        tracker.Handler = (_, _) => Task.FromResult(true);
        ActionRequestRecord record = tracker.Submit("k", "TEST-OP", Array.Empty<string>());
        Assert.True(tracker.TryAuthorize(record.Id));
        Assert.True(tracker.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(ActionRequestStatus.Succeeded, record.Status);
        Assert.Equal(1, record.Attempts);
    }

    [Fact]
    public void HandlerFailure_Retries_ThenDeadLetters()
    {
        ActionRequestTracker tracker = Create();
        tracker.Handler = (_, _) => Task.FromResult(false);
        ActionRequestRecord record = tracker.Submit("k", "TEST-OP", Array.Empty<string>());
        tracker.TryAuthorize(record.Id);

        Assert.False(tracker.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(ActionRequestStatus.Failed, record.Status);
        Assert.Equal(1, record.Attempts);

        Assert.True(tracker.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult() == false);
        Assert.Equal(2, record.Attempts);

        Assert.False(tracker.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(ActionRequestStatus.DeadLettered, record.Status);
        Assert.Equal(3, record.Attempts);
    }

    [Fact]
    public void HandlerException_FailsWithReason()
    {
        ActionRequestTracker tracker = Create();
        tracker.Handler = (_, _) => throw new InvalidOperationException("boom");
        ActionRequestRecord record = tracker.Submit("k", "TEST-OP", Array.Empty<string>());
        tracker.TryAuthorize(record.Id);

        Assert.False(tracker.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(ActionRequestStatus.Failed, record.Status);
        Assert.Equal("InvalidOperationException", record.Reason);
    }

    [Fact]
    public void Reject_BlocksExecution()
    {
        ActionRequestTracker tracker = Create();
        ActionRequestRecord record = tracker.Submit("k", "TEST-OP", Array.Empty<string>());
        Assert.True(tracker.TryReject(record.Id, "policy"));
        Assert.False(tracker.TryAuthorize(record.Id));
        Assert.Equal(ActionRequestStatus.Rejected, record.Status);
        Assert.Equal("policy", record.Reason);
    }

    [Fact]
    public void ArgumentCount_OutOfContractBounds_IsRejected()
    {
        ActionRequestTracker tracker = Create();
        ActionRequestRecord record = tracker.Submit("k", "TEST-OP", new[] { "a", "b", "c", "d" });
        tracker.TryAuthorize(record.Id);
        Assert.False(tracker.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(ActionRequestStatus.Rejected, record.Status);
    }

    [Fact]
    public void TryRegisterContract_Validates()
    {
        var tracker = new ActionRequestTracker();
        Assert.False(tracker.TryRegisterContract(new ActionContract
        {
            ActionId = "", FeatureId = "AUTO-001", Executor = ComponentOwner.DuckSoupPlugin, ActivationMode = ActivationMode.IMMEDIATE,
        }));
        Assert.False(tracker.TryRegisterContract(new ActionContract
        {
            ActionId = "X", FeatureId = "BAD-ID", Executor = ComponentOwner.DuckSoupPlugin, ActivationMode = ActivationMode.IMMEDIATE,
        }));
    }
}

public class NoticeModuleTests
{
    [Fact]
    public void NoticeModule_RegistersAuto011()
    {
        var module = new NoticeModule();
        module.OnEnable();

        Assert.True(module.ContractInitialized);
        Assert.NotNull(module.FeatureRegistry.Find(NoticeModule.FeatureId));
        Assert.Equal(2, module.Settings.Count);
        Assert.Equal(1, module.Actions.ContractCount);
        Assert.NotNull(module.Actions.FindContract("NOTICE-SEND"));
    }

    [Fact]
    public void NoticeAction_UsesArgsWhenProvided()
    {
        var module = new NoticeModule();
        module.OnEnable();
        module.BroadcastImplementation = _ => Task.FromResult(3);

        ActionRequestRecord record = module.Actions.Submit("notice-1", "NOTICE-SEND", new[] { "hello", "world" });
        module.Actions.TryAuthorize(record.Id);
        Assert.True(module.Actions.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(ActionRequestStatus.Succeeded, record.Status);
    }

    [Fact]
    public void NoticeAction_FallsBackToEffectiveSetting()
    {
        var module = new NoticeModule();
        module.OnEnable();
        Assert.True(module.Settings.TrySetValue(NoticeModule.FeatureId, "NoticeText", "custom text"));
        module.BroadcastImplementation = _ => Task.FromResult(1);

        ActionRequestRecord record = module.Actions.Submit("notice-2", "NOTICE-SEND", Array.Empty<string>());
        module.Actions.TryAuthorize(record.Id);
        Assert.True(module.Actions.TryExecuteAsync(record.Id, CancellationToken.None).GetAwaiter().GetResult());
        Assert.Equal(ActionRequestStatus.Succeeded, record.Status);
    }

    [Fact]
    public void DuplicateNoticeKey_DoesNotExecuteTwice()
    {
        var module = new NoticeModule();
        module.OnEnable();
        int executions = 0;
        module.Actions.Handler = (_, _) =>
        {
            Interlocked.Increment(ref executions);
            return Task.FromResult(true);
        };

        ActionRequestRecord first = module.Actions.Submit("same-key", "NOTICE-SEND", new[] { "x" });
        module.Actions.TryAuthorize(first.Id);
        Assert.True(module.Actions.TryExecuteAsync(first.Id, CancellationToken.None).GetAwaiter().GetResult());

        ActionRequestRecord second = module.Actions.Submit("same-key", "NOTICE-SEND", new[] { "y" });
        Assert.Same(first, second);
        Assert.Equal(1, executions);
    }
}
