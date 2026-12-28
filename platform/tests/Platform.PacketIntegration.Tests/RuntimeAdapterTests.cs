using API.Plugin;
using McMaster.NETCore.Plugins;
using Platform.Contracts;
using Platform.Database;
using Platform.DuckSoup;
using Platform.Modules.ChatFloodModule;
using Xunit;

namespace Platform.PacketIntegration.Tests;

internal sealed class TestPluginManager : IPluginManager
{
    // TEST ONLY dictionary host: no replacement production loader/runtime is deployed.
    public Dictionary<PluginLoader,IPlugin> Loaders { get; } = new();
    public bool IsLoaded(string name)=>Loaders.Values.Any(p=>p.Name==name);
    public PluginLoader? LoadPlugin(string folder)=>throw new NotSupportedException();
    public IPlugin StartPlugin(PluginLoader loader)=>throw new NotSupportedException();
    public bool UnloadPlugin(string name)=>throw new NotSupportedException();
    public bool UnloadPlugin(IPlugin plugin)=>throw new NotSupportedException();
    public bool UnloadPlugin(PluginLoader loader)=>throw new NotSupportedException();
    public List<string> GetFilesInDirectory(string directory)=>throw new NotSupportedException();
    public string? SearchPluginDirectory(string directory,string name)=>throw new NotSupportedException();
    public void Dispose(){ }
}
public class RuntimeAdapterTests
{
    private static PluginLoader Loader()=>PluginLoader.CreateFromAssemblyFile(typeof(ChatFloodModule).Assembly.Location,
        sharedTypes:[typeof(IPlugin),typeof(IControlFeatureModule)],configure:c=>{c.PreferSharedTypes=true;c.IsUnloadable=true;});
    [Fact]
    public async Task RealPluginLoadSharesPacketAndControlContracts_AndAppliesRealModuleSettings()
    {
        using var loader=Loader();var type=loader.LoadDefaultAssembly().GetTypes().Single(t=>t.Name=="ChatFloodModule");
        using var plugin=(IPlugin)Activator.CreateInstance(type)!;var control=Assert.IsAssignableFrom<IControlFeatureModule>(plugin);
        var scope=new InstallationScope(1,Guid.NewGuid());control.ConfigureControlPersistence(new InstallationPersistence(scope,new TestPersistence()));
        plugin.OnEnable();using var server=new TestAgentServer();plugin.OnServerStart(server);
        Assert.True(Assert.Single(control.InspectControlFeatures()).HostAvailable);
        var result=await control.SaveControlSettingAsync("SEC-019","MaxMessages","1",1,default);
        Assert.Equal(ControlOperationState.Succeeded,result.State);Assert.True(result.Setting!.IsPersisted);Assert.True(result.Setting.IsEffective);
    }
    [Fact]
    public async Task RealInProcessCmpAdapterFindsLoadedModuleAndReturnsOwnerState_NotBrowserOptimism()
    {
        using var loader=Loader();using var module=new ChatFloodModule();var scope=new InstallationScope(1,Guid.NewGuid());var persistence=new InstallationPersistence(scope,new TestPersistence());
        module.ConfigureControlPersistence(persistence);module.OnEnable();using var server=new TestAgentServer();module.OnServerStart(server);
        using var manager=new TestPluginManager();manager.Loaders.Add(loader,module);var adapter=new DuckSoupInstallationRuntime(scope,manager,persistence);
        Assert.Equal(scope,adapter.Scope);Assert.Equal("SEC-019",Assert.Single(await adapter.InspectAsync(default)).FeatureId);
        var result=await adapter.SaveSettingAsync("SEC-019","MaxMessages","1",1,default);
        Assert.Equal(ControlOperationState.Succeeded,result.State);Assert.Equal(1,module.Limiter.Policy.MaxMessages);
        Assert.Equal(ControlOperationState.Rejected,(await adapter.SendNoticeAsync("x","key","principal",default)).State);
    }
    [Fact]
    public async Task AmbiguousFeatureOwnershipFailsClosedBeforeEitherModuleChanges()
    {
        using var oneLoader=Loader();using var twoLoader=Loader();using var one=new ChatFloodModule();using var two=new ChatFloodModule();
        one.OnEnable();two.OnEnable();var scope=new InstallationScope(1,Guid.NewGuid());using var manager=new TestPluginManager();manager.Loaders.Add(oneLoader,one);manager.Loaders.Add(twoLoader,two);
        var adapter=new DuckSoupInstallationRuntime(scope,manager,new InstallationPersistence(scope,new TestPersistence()));
        Assert.Equal(ControlOperationState.Rejected,(await adapter.SaveSettingAsync("SEC-019","MaxMessages","1",1,default)).State);
        Assert.Equal("8",one.Settings.Resolve("SEC-019","MaxMessages")!.SavedValue);Assert.Equal("8",two.Settings.Resolve("SEC-019","MaxMessages")!.SavedValue);
    }
}
