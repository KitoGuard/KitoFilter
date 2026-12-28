using API;
using API.Command;
using API.Plugin;
using API.Server;
using Platform.Contracts;
using Serilog;

namespace Platform.DuckSoup;

/// <summary>
/// Base class for product feature modules loaded by DuckSoup's PluginManager (IPlugin).
/// Wires Platform.Contracts (feature registration, setting snapshots, action requests)
/// into the plugin lifecycle: OnEnable initializes the contract, RegisterCommands exposes
/// an operator command group, OnServerStart announces server attach, Dispose is idempotent.
/// Host services are optional: modules run degraded outside a live DuckSoup host (tests,
/// tooling) and never claim more state than they actually have.
/// Persistence is honest by construction: with a configured IPersistence every state
/// change is written through; without one the module logs that its state is volatile.
/// </summary>
public abstract class FeatureModuleBase : IPlugin
{
    private bool _disposed;

    public abstract string Name { get; }

    public abstract string Version { get; }

    public abstract string Author { get; }

    public abstract ServerType ServerType { get; }

    public FeatureRegistry FeatureRegistry { get; } = new();

    public SettingResolver Settings { get; } = new();

    public ActionRequestTracker Actions { get; } = new();

    /// <summary>
    /// Filter DB write-through. Default = none (volatile state, honestly logged).
    /// The staging host injects FilterDbPersistence (Platform.Database) when MSSQL exists.
    /// </summary>
    public IPersistence Persistence { get; set; } = NullPersistence.Instance;

    public bool ContractInitialized { get; private set; }

    public void OnEnable()
    {
        Log.Information("[{0}] enabling (version {1}, serverType {2})", Name, Version, ServerType);

        OnInitializeContract();
        ContractInitialized = true;

        if (Persistence.IsAvailable)
        {
            Settings.Sink = Persistence;
            Actions.Sink = Persistence;
            Log.Information("[{0}] persistence bridge active ({1})", Name, Persistence.GetType().Name);
        }
        else
        {
            Log.Information("[{0}] persistence not configured — state is volatile and logged only "
                            + "(filter.SettingValue/filter.ActionRequest writes activate with B-2 staging)", Name);
        }

        Log.Information("[{0}] contract initialized: {1} feature(s), {2} setting(s), {3} action contract(s)",
            Name, FeatureRegistry.Count, Settings.Count, Actions.ContractCount);

        OnEnabled();
    }

    public void OnServerStart(IAsyncServer server)
    {
        Log.Information("[{0}] server attach: {1} ({2})", Name, server.Service.Name, server.Service.ServiceId);
        OnServerStarted(server);
    }

    public virtual List<Command> RegisterCommands()
    {
        var result = new List<Command>
        {
            new PlatformModuleCommand(Name, this),
        };
        return result;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            OnDisposing();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "[{0}] OnDisposing failed", Name);
        }

        Log.Information("[{0}] disposed", Name);
    }

    /// <summary>Registers features, settings and action contracts. Called once by OnEnable.</summary>
    protected abstract void OnInitializeContract();

    protected virtual void OnEnabled()
    {
    }

    protected virtual void OnServerStarted(IAsyncServer server)
    {
    }

    protected virtual void OnDisposing()
    {
    }
}
