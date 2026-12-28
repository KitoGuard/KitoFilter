using Microsoft.Data.SqlClient;

namespace Platform.Database;

/// <summary>One physical DuckSoup ProxyDb, separate credentials/schemas. Never infer DNS aliases,
/// fall back to a game DB, merge legacy users/settings, or print connection secrets.</summary>
public static class SharedProductDatabaseConnection
{
    public static string ForDuckSoupHost(string? productConnection, string? registeredProxyConnection)
    {
        if (string.IsNullOrWhiteSpace(productConnection) || string.IsNullOrWhiteSpace(registeredProxyConnection))
            throw new ArgumentException("Explicit product credentials and registered DuckSoup ProxyDb are required.");
        string product = FilterDatabaseConnection.Validate(productConnection);
        string host = FilterDatabaseConnection.Validate(registeredProxyConnection);
        var p = new SqlConnectionStringBuilder(product); var h = new SqlConnectionStringBuilder(host);
        RequireIdentity(p, h.DataSource, h.InitialCatalog);
        return product; // never reuse the core's possibly privileged credentials
    }
    public static string ForStandalone(string? connection, string? expectedServer, string? expectedProxyDb)
    {
        if (string.IsNullOrWhiteSpace(connection) || string.IsNullOrWhiteSpace(expectedServer) || string.IsNullOrWhiteSpace(expectedProxyDb))
            throw new ArgumentException("Explicit DuckSoup server/ProxyDb identity and role connection are required.");
        string value = FilterDatabaseConnection.Validate(connection);
        RequireIdentity(new SqlConnectionStringBuilder(value), expectedServer, expectedProxyDb);
        return value;
    }
    public static string CoreOverride(string connection, string expectedProxyDb)
    {
        string value = FilterDatabaseConnection.Validate(connection);
        if (!string.Equals(new SqlConnectionStringBuilder(value).InitialCatalog, expectedProxyDb.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Secure DuckSoup connection must target the configured ProxyDb, not another database.");
        return value;
    }
    private static void RequireIdentity(SqlConnectionStringBuilder p, string server, string database)
    {
        if (string.IsNullOrWhiteSpace(server) || string.IsNullOrWhiteSpace(database)
            || !string.Equals(p.DataSource.Trim(), server.Trim(), StringComparison.OrdinalIgnoreCase)
            || !string.Equals(p.InitialCatalog.Trim(), database.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Product and DuckSoup ProxyDb identities differ; no implicit move, alias or fallback.");
    }
}
