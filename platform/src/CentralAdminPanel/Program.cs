using Platform.Contracts;
using Platform.ControlPlane.Web;
using Platform.Database;

string connection = Environment.GetEnvironmentVariable("KITOFILTER_CAP_FILTER_DB")
    ?? throw new InvalidOperationException("Set KITOFILTER_CAP_FILTER_DB to the shared product DuckSoup ProxyDb via a secret manager.");
connection = SharedProductDatabaseConnection.ForStandalone(connection,
    Environment.GetEnvironmentVariable("KITOFILTER_DUCKSOUP_SERVER"),
    Environment.GetEnvironmentVariable("KITOFILTER_DUCKSOUP_DATABASE"));
var options = new ControlHostOptions(PanelAudience.Central,
    Environment.GetEnvironmentVariable("KITOFILTER_CAP_URL") ?? "http://127.0.0.1:9020",
    Environment.GetEnvironmentVariable("KITOFILTER_ALLOW_DEVELOPMENT_HTTP") == "1");
// No IInstallationRuntime is attached; CAP cannot invoke player/runtime mutations at any role.
await using var app = ControlWebHost.Create(options, new SqlControlStore(connection));
await app.RunAsync();
