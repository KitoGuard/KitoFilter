using PacketLibrary.Handler;
using PacketLibrary.VSRO188.Agent.Client;
using PacketLibrary.VSRO188.Agent.Enums.Chat;
using PacketLibrary.VSRO188.Agent.Server;
using Platform.Contracts;
using Platform.Database;
using Platform.DuckSoup;
using Platform.Modules.ChatFloodModule;
using SilkroadSecurityAPI.Message;
using Xunit;

namespace Platform.PacketIntegration.Tests;

public class PacketAndModuleTests
{
    private static Packet Chat(ChatType type = ChatType.All, string? message = "test-only chat", string? receiver = "TestReceiver")
    {
        // Real network contract: serialize bytes, then initialize/read-lock the packet.
        // Passing an unbuilt typed object to the default wrapper was the first fixture's error.
        var packet = new Packet(0x7025); packet.TryWrite(type); packet.TryWrite((byte)7);
        if (type == ChatType.PM) packet.TryWrite(receiver ?? string.Empty);
        if (message is not null) packet.TryWrite(message);
        packet.ToReadOnly(); return packet;
    }
    private static ChatFloodModule Create(TestAgentServer server, TestPersistence? persistence = null)
    {
        var module = new ChatFloodModule(new ManualClock());
        if (persistence is not null) module.ConfigureControlPersistence(persistence);
        module.OnEnable(); module.OnServerStart(server); return module;
    }
    [Fact]
    public async Task ClientTerminalDenyCannotBeClearedByLaterPlugin()
    {
        var handler = new PacketHandler([],[]); bool later=false;
        handler.RegisterClientHandler<CLIENT_CHAT_REQUEST>(1,(p,_)=> { p.ResultType=PacketResultType.Block; return Task.FromResult<Packet>(p); });
        handler.RegisterClientHandler<CLIENT_CHAT_REQUEST>(2,(p,_)=> { later=true;p.ResultType=PacketResultType.Nothing;return Task.FromResult<Packet>(p); });
        var result=await handler.HandleClient(Chat(),new TestSession()); Assert.Equal(PacketResultType.Block,result.ResultType);Assert.False(later);
    }
    [Fact]
    public async Task ServerTerminalDisconnectCannotBeClearedByLaterPlugin()
    {
        var handler = new PacketHandler([],[]); bool later=false;
        handler.RegisterModuleHandler<SERVER_CHAT_RESPONSE>(1,(p,_)=> { p.ResultType=PacketResultType.Disconnect; return Task.FromResult<Packet>(p); });
        handler.RegisterModuleHandler<SERVER_CHAT_RESPONSE>(2,(p,_)=> { later=true;p.ResultType=PacketResultType.Nothing;return Task.FromResult<Packet>(p); });
        var packet=await new SERVER_CHAT_RESPONSE{Result=1,ChatType=ChatType.All}.Build();packet.ToReadOnly();
        var result=await handler.HandleServer(packet,new TestSession()); Assert.Equal(PacketResultType.Disconnect,result.ResultType);Assert.False(later);
    }
    [Fact]
    public async Task ActualTypedPipelineEnforcesTotalAcrossChannels_NoFabricatedClientReply()
    {
        using var server=new TestAgentServer();using var module=Create(server);var session=new TestSession();
        for(int i=0;i<8;i++) Assert.Equal(PacketResultType.Nothing,(await server.PacketHandler.HandleClient(Chat(i%2==0?ChatType.All:ChatType.Guild),session)).ResultType);
        Assert.Equal(PacketResultType.Block,(await server.PacketHandler.HandleClient(Chat(),session)).ResultType);
        Assert.Equal(0,session.ClientPackets); Assert.Equal(0,session.ServerPackets); Assert.Equal(1,module.AuditCounters.Dropped);
    }
    [Fact]
    public async Task ActualTypedPipelineEnforcesSeparateGlobalBudget()
    {
        using var server=new TestAgentServer();using var module=Create(server);var session=new TestSession();
        Assert.Equal(PacketResultType.Nothing,(await server.PacketHandler.HandleClient(Chat(ChatType.Global),session)).ResultType);
        Assert.Equal(PacketResultType.Nothing,(await server.PacketHandler.HandleClient(Chat(ChatType.Global),session)).ResultType);
        Assert.Equal(PacketResultType.Block,(await server.PacketHandler.HandleClient(Chat(ChatType.Global),session)).ResultType);
        Assert.Equal(PacketResultType.Nothing,(await server.PacketHandler.HandleClient(Chat(ChatType.Party),session)).ResultType);
    }
    [Theory] [InlineData((byte)0)] [InlineData((byte)255)]
    public async Task UnknownClientChatTypeIsDisconnected(byte type)
    {
        using var server=new TestAgentServer();using var module=Create(server);
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(Chat((ChatType)type),new TestSession())).ResultType);
    }
    [Theory] [InlineData(null)] [InlineData("")] [InlineData("nul\0message")]
    public async Task MalformedChatIsNotRebuiltOrForwarded(string? text)
    {
        using var server=new TestAgentServer();using var module=Create(server);
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(Chat(message:text),new TestSession())).ResultType);
    }
    [Fact]
    public async Task TruncatedWirePacketIsRejectedWithoutBuildingAnInvalidTypedMessage()
    {
        using var server=new TestAgentServer();using var module=Create(server);var raw=new Packet(0x7025);raw.TryWrite((byte)ChatType.All);raw.TryWrite((byte)7);raw.ToReadOnly();
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(raw,new TestSession())).ResultType);
    }
    [Fact]
    public async Task OversizeMessageAndMissingPmReceiverAreRejected()
    {
        using var server=new TestAgentServer();using var module=Create(server);
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(Chat(message:new string('x',513)),new TestSession())).ResultType);
        var pm=Chat(ChatType.PM,receiver:null);
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(pm,new TestSession())).ResultType);
    }
    [Fact]
    public async Task DeclaredMessageLengthOverrunAndTrailingBytesAreDisconnected()
    {
        using var server=new TestAgentServer();using var module=Create(server);
        var shortPayload=new Packet(0x7025);shortPayload.TryWrite(ChatType.All);shortPayload.TryWrite((byte)7);shortPayload.TryWrite((ushort)500);shortPayload.TryWrite((byte)'x');shortPayload.ToReadOnly();
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(shortPayload,new TestSession())).ResultType);
        var extra=new Packet(0x7025);extra.TryWrite(ChatType.All);extra.TryWrite((byte)7);extra.TryWrite("test");extra.TryWrite((byte)99);extra.ToReadOnly();
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(extra,new TestSession())).ResultType);
    }
    [Fact]
    public void SavedHydrationIsNotEffectiveBeforeAnActualPacketOwnerAppliesIt()
    {
        var persistence=new TestPersistence();persistence.Saved.Add(new SettingSnapshot{SettingKey="MaxMessages",SavedValue="3",SavedRevision=9,EffectiveRevision=9,EffectiveValue="3",HasRuntimeAcknowledgement=true});
        using var module=new ChatFloodModule(new ManualClock());module.ConfigureControlPersistence(persistence);module.OnEnable();
        Assert.False(module.ControlHostAvailable);Assert.False(module.Settings.Resolve("SEC-019","MaxMessages")!.IsEffective);
        using var server=new TestAgentServer();module.OnServerStart(server);
        Assert.True(module.ControlHostAvailable);Assert.Equal(3,module.Limiter.Policy.MaxMessages);
        var setting=module.Settings.Resolve("SEC-019","MaxMessages")!;Assert.Equal(9,setting.EffectiveRevision);Assert.True(setting.IsEffective);
    }
    [Fact]
    public void FailedHydrationCannotAttachRuntimeEvenOnLaterServerStart()
    {
        using var server=new TestAgentServer();using var module=new ChatFloodModule();module.ConfigureControlPersistence(new TestPersistence{ReadFails=true});module.OnEnable();module.OnServerStart(server);
        Assert.False(module.RuntimeInitialized);Assert.False(module.ControlHostAvailable);Assert.Empty(server.PacketHandler._clientHandlers);
    }
    [Fact]
    public async Task ControlSaveAppliesRealOwnerPolicy_WithoutResettingQuota()
    {
        using var server=new TestAgentServer();using var module=Create(server,new TestPersistence());var session=new TestSession();
        for(int i=0;i<3;i++)await server.PacketHandler.HandleClient(Chat(),session);
        var result=await module.SaveControlSettingAsync("SEC-019","MaxMessages","3",1,default);
        Assert.Equal(ControlOperationState.Succeeded,result.State);Assert.True(result.Setting!.IsEffective);Assert.Equal("3",result.Setting.EffectiveValue);
        Assert.Equal(PacketResultType.Block,(await server.PacketHandler.HandleClient(Chat(),session)).ResultType);
        Assert.Equal(ControlOperationState.Rejected,(await module.SaveControlSettingAsync("SEC-019","MaxMessages","4",1,default)).State);
    }
    [Fact]
    public async Task FailedPersistenceAfterOwnerApplyIsInDoubt_NotFakeSuccess()
    {
        using var server=new TestAgentServer();using var module=Create(server,new TestPersistence{SettingFails=true});
        var result=await module.SaveControlSettingAsync("SEC-019","MaxMessages","1",1,default);
        Assert.Equal(ControlOperationState.InDoubt,result.State);Assert.Equal(1,module.Limiter.Policy.MaxMessages);
    }
    [Fact]
    public async Task RepeatedOverBudgetAttemptsReachConfiguredEdgeDisconnect()
    {
        using var server=new TestAgentServer();using var module=Create(server,new TestPersistence());var session=new TestSession();
        await module.SaveControlSettingAsync("SEC-019","MaxMessages","1",1,default);
        await module.SaveControlSettingAsync("SEC-019","DisconnectAfterViolations","2",1,default);
        Assert.Equal(PacketResultType.Nothing,(await server.PacketHandler.HandleClient(Chat(),session)).ResultType);
        Assert.Equal(PacketResultType.Block,(await server.PacketHandler.HandleClient(Chat(),session)).ResultType);
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(Chat(),session)).ResultType);
    }
    [Fact]
    public void DuplicateEnableAndServerAttachDoNotDuplicateHandler_DisposalRestoresWhitelist()
    {
        using var server=new TestAgentServer();var module=Create(server);module.OnEnable();module.OnServerStart(server);
        Assert.Single(server.PacketHandler._clientHandlers[0x7025]);module.Dispose();module.Dispose();
        Assert.Empty(server.PacketHandler._clientHandlers[0x7025]);Assert.DoesNotContain((ushort)0x7025,server.PacketHandler._clientWhitelist);
        Assert.Throws<ObjectDisposedException>(()=>module.OnEnable());module.OnServerStart(server);Assert.Empty(server.PacketHandler._clientHandlers[0x7025]);
    }
    [Fact]
    public void DisposalPreservesOtherPluginWhitelistAndHandler()
    {
        using var server=new TestAgentServer();server.PacketHandler.RegisterClientHandler<CLIENT_CHAT_REQUEST>((p,_)=>Task.FromResult<Packet>(p));
        using var module=Create(server);module.Dispose();Assert.Single(server.PacketHandler._clientHandlers[0x7025]);Assert.Contains((ushort)0x7025,server.PacketHandler._clientWhitelist);
    }
    [Fact]
    public async Task OriginalClientBlacklistCannotBeBypassedByModuleRegistration()
    {
        using var server=new TestAgentServer();server.PacketHandler.AddBlacklist(0x7025);using var module=Create(server);
        Assert.Equal(PacketResultType.Disconnect,(await server.PacketHandler.HandleClient(Chat(),new TestSession())).ResultType);
        Assert.Equal(0,module.Limiter.Inspect().Allowed);
    }
}
