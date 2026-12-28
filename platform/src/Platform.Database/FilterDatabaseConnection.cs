using Microsoft.Data.SqlClient;

namespace Platform.Database;

/// <summary>Fail closed on obvious game/system DB misconfiguration before any product DDL/write.</summary>
public static class FilterDatabaseConnection
{
    public static string Validate(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        string db = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(db) || db.StartsWith("SRO_VT_", StringComparison.OrdinalIgnoreCase)
            || new[] { "master", "model", "msdb", "tempdb" }.Contains(db, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("A separate product Filter DB is required; game/system databases are forbidden.");
        if (builder.Encrypt == SqlConnectionEncryptOption.Optional || builder.TrustServerCertificate)
            throw new ArgumentException("Encrypted SQL with a verified server certificate is required.");
        if (!string.IsNullOrEmpty(builder.AttachDBFilename)) throw new ArgumentException("Attached database files are not supported.");
        return builder.ConnectionString;
    }
}
