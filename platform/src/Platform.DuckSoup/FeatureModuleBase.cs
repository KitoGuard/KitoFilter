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
public abstract class FeatureModuleBase : IPlugin, IControlFeatureModule
{
    private bool _disposed;
    public bool RuntimeInitialized { get; private set; }
    private readonly SemaphoreSlim _controlSaveGate = new(1, 1);
    public bool IsDisposed => _disposed;
    public virtual bool ControlHostAvailable => false;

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
        if (_disposed) throw new ObjectDisposedException(Name);
        if (ContractInitialized) return; // DuckSoup reload uses a new instance, never re-applies a live instance.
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

        if (Persistence is ISettingPersistenceReader reader)
        {
            try
            {
                // DuckSoup's OnEnable is synchronous. Startup I/O is not done on a packet/session hot path.
                foreach (var feature in FeatureRegistry.All)
                    foreach (var saved in reader.LoadSettingSnapshotsAsync(feature.FeatureId, "Global", string.Empty, CancellationToken.None).GetAwaiter().GetResult())
                        if (!Settings.RestoreSavedSnapshot(feature.FeatureId, saved)) throw new InvalidOperationException("Invalid persisted setting contract.");
            }
            catch (Exception ex)
            {
                Log.Warning("[{0}] settings hydration failed ({1}); runtime not activated", Name, ex.GetType().Name);
                return; // Never consume defaults when configured persistence cannot be read safely.
            }
        }
        OnSettingsRestored();
        OnEnabled();
        RuntimeInitialized = true;
    }

    public void OnServerStart(IAsyncServer server)
    {
        if (_disposed || !RuntimeInitialized) return;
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

    public RuntimeFeature[] InspectControlFeatures() => FeatureRegistry.All.Select(f => new RuntimeFeature(
        f.FeatureId, f.DisplayName, Name, Version, !_disposed && ControlHostAvailable,
        Settings.DescribeFeature(f.FeatureId), Settings.ResolveFeature(f.FeatureId))).ToArray();

    public void ConfigureControlPersistence(IPersistence persistence)
    {
        Persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
        Settings.Sink = persistence;
        Actions.Sink = persistence;
    }

    public async Task<RuntimeResult> SaveControlSettingAsync(string featureId, string key, string? value, long expectedRevision, CancellationToken ct)
    {
        if (_disposed || !ContractInitialized || !ControlHostAvailable) return new RuntimeResult(ControlOperationState.Rejected, "module-runtime-unavailable");
        if (!Persistence.IsAvailable) return new RuntimeResult(ControlOperationState.Rejected, "filter-db-not-configured");
        await _controlSaveGate.WaitAsync(ct);
        try
        {
            if (!Settings.TrySaveValue(featureId, key, value, expectedRevision, out var error))
                return new RuntimeResult(ControlOperationState.Rejected, error == "Revision conflict." ? "revision-conflict" : "setting-validation-failed");
            await Settings.WhenSavesCompleteAsync();
            var descriptor = Settings.FindDescriptor(featureId, key)!;
            var snapshot = Settings.Resolve(featureId, key)!;
            var outcome = await Persistence.SaveSettingSnapshotAsync(descriptor, snapshot, "Global", string.Empty, ct);
            Settings.RecordPersistenceOutcome(featureId, key, snapshot.SavedRevision, outcome);
            snapshot = Settings.Resolve(featureId, key)!;
            if (!outcome.Succeeded) return new RuntimeResult(ControlOperationState.InDoubt, "setting-save-not-durable", snapshot);
            return new RuntimeResult(snapshot.IsEffective ? ControlOperationState.Succeeded : ControlOperationState.SavedPending,
                snapshot.IsEffective ? "saved-and-owner-acknowledged" : "saved-awaiting-runtime-boundary", snapshot);
        }
        finally { _controlSaveGate.Release(); }
    }

    public virtual Task<RuntimeResult> SendControlNoticeAsync(string text, string scope, string key, string principalId, CancellationToken ct)
        => Task.FromResult(new RuntimeResult(ControlOperationState.Rejected, "notice-not-owned-by-module"));

    /// <summary>Registers features, settings and action contracts. Called once by OnEnable.</summary>
    protected abstract void OnInitializeContract();

    protected virtual void OnSettingsRestored() { }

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
