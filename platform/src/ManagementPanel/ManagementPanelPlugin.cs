using API;
using API.Command;
using API.Plugin;
using API.Server;
using API.ServiceFactory;
using Microsoft.AspNetCore.Builder;
using Platform.Contracts;
using Platform.ControlPlane.Web;
using Platform.Database;
using Platform.DuckSoup;
using Serilog;

namespace Platform.ManagementPanel;

/// <summary>Real in-process customer runtime adapter; never replaced by a mock standalone runtime.</summary>
public sealed class ManagementPanelPlugin : IPlugin
{
    private WebApplication? _application;
    private bool _disposed;
    public string Name => "ManagementPanel";
    public string Version => "0.1.0-alpha1";
    public string Author => "Silkroad Premium Filter Platform";
    public ServerType ServerType => API.ServerType.None;
    public bool IsListening { get; private set; }
    public void OnEnable()
    {
        if (_disposed) throw new ObjectDisposedException(Name);
        if (_application is not null) return;
        try
        {
            string connection = Environment.GetEnvironmentVariable("KITOFILTER_CMP_FILTER_DB")
                ?? throw new InvalidOperationException("Product Filter DB is not configured.");
            if (!int.TryParse(Environment.GetEnvironmentVariable("KITOFILTER_CUSTOMER_ID"), out int customer) || customer < 1
                || !Guid.TryParse(Environment.GetEnvironmentVariable("KITOFILTER_INSTALLATION_ID"), out Guid installation) || installation == Guid.Empty)
                throw new InvalidOperationException("A fixed customer/installation binding is required.");
            global::Database.DuckContext.ConnectionStrings.TryGetValue(typeof(API.Database.Context.DuckSoup), out string? proxy);
            connection = SharedProductDatabaseConnection.ForDuckSoupHost(connection, proxy);
            var scope = new InstallationScope(customer, installation);
            DuckSoupDatabaseContract.RequireInstallationAsync(connection, scope, default).GetAwaiter().GetResult();
            var manager = ServiceFactory.Load<IPluginManager>(typeof(IPluginManager));
            var persistence = new InstallationPersistence(scope, new FilterDbPersistence(connection));
            var runtime = new DuckSoupInstallationRuntime(scope, manager, persistence);
            _application = ControlWebHost.Create(new ControlHostOptions(PanelAudience.Customer,
                Environment.GetEnvironmentVariable("KITOFILTER_CMP_URL") ?? "http://127.0.0.1:9010",
                Environment.GetEnvironmentVariable("KITOFILTER_ALLOW_DEVELOPMENT_HTTP") == "1"), new SqlControlStore(connection), runtime);
            _application.StartAsync().GetAwaiter().GetResult(); // IPlugin.OnEnable is synchronous, not a packet callback.
            IsListening = true;
            Log.Information("ManagementPanel listener started for installation {0}; DB readiness and module states are reported separately", installation);
        }
        catch (Exception ex)
        {
            IsListening = false;
            Log.Warning("ManagementPanel startup blocked ({0}); no runtime/control success claimed", ex.GetType().Name);
            if (_application is not null) _application.DisposeAsync().AsTask().GetAwaiter().GetResult();
            _application = null;
        }
    }
    public void OnServerStart(IAsyncServer server) { }
    public List<Command> RegisterCommands() => [new PanelStatusCommand(this)];
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        IsListening = false;
        if (_application is null) return;
        _application.StopAsync().GetAwaiter().GetResult();
        _application.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _application = null;
    }
}
public sealed class PanelStatusCommand(ManagementPanelPlugin panel) : Command("status", "status", "Shows the actual CMP listener state")
{
    public override void Execute(string[]? args) => Log.Information("ManagementPanel listening={0}; inspect /api/v1/health for DB readiness", panel.IsListening);
}
