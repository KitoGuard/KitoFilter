using Microsoft.Data.SqlClient;

namespace Platform.Database;

/// <summary>Fail closed on obvious game/system DB misconfiguration before any product DDL/write.</summary>
public static class FilterDatabaseConnection
{
    public static string Validate(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        string db = builder.InitialCatalog.Trim();
        builder.InitialCatalog = db;
        if (string.IsNullOrWhiteSpace(builder.DataSource)) throw new ArgumentException("Explicit SQL server required.");
        if (string.IsNullOrWhiteSpace(db) || db.StartsWith("SRO_VT_", StringComparison.OrdinalIgnoreCase)
            || new[] { "master", "model", "msdb", "tempdb" }.Contains(db, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("A DuckSoup product database separate from original game/system DBs is required.");
        if (builder.Encrypt == SqlConnectionEncryptOption.Optional || builder.TrustServerCertificate)
            throw new ArgumentException("Encrypted SQL with a verified server certificate is required.");
        if (!string.IsNullOrEmpty(builder.AttachDBFilename)) throw new ArgumentException("Attached database files are not supported.");
        return builder.ConnectionString;
    }
}
