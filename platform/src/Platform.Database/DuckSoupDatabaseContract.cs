// Source-derived DuckSoup 2.2.0 ProxyDb contract. SQL probes are read-only; never query legacy credentials.
using Microsoft.Data.SqlClient;
using Platform.Contracts;

namespace Platform.Database;

public sealed class ProductDatabaseContractException : InvalidOperationException
{
    public ProductDatabaseContractException() : base("Shared DuckSoup product database contract is unavailable or mismatched.") { }
}

public static class DuckSoupDatabaseContract
{
    public const string ContractKey = "ducksoup-proxy-v1";
    public static IReadOnlyList<string> LegacyMigrationIds { get; } = Array.AsReadOnly(new[] { "20230113152954_initial","20230113154739_2023_01_13_1","20230130080820_2023_01_30_1","20230802152022_2023_08_02_1" });
    public const string LegacyCompatibleExpression = """
OBJECT_ID(N'dbo.__EFMigrationsHistory',N'U') IS NOT NULL
AND (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory WHERE MigrationId IN (N'20230113152954_initial',N'20230113154739_2023_01_13_1',N'20230130080820_2023_01_30_1',N'20230802152022_2023_08_02_1'))=4
AND OBJECT_ID(N'dbo.Event',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Event') AND c.name=N'EventId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Event') AND c.name=N'Eventname' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Event') AND c.name=N'Crontime' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Event') AND c.name=N'Comment' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=1)
AND OBJECT_ID(N'dbo.GlobalSetting',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.GlobalSetting') AND c.name=N'SettingsId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.GlobalSetting') AND c.name=N'key' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.GlobalSetting') AND c.name=N'value' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND OBJECT_ID(N'dbo.Machine',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Machine') AND c.name=N'MachineId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Machine') AND c.name=N'Address' AND t.name=N'nvarchar' AND c.max_length=30 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Machine') AND c.name=N'Notice' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=1)
AND OBJECT_ID(N'dbo.Service',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'ServiceId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'Name' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'ServerType' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'RemotePort' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'BindPort' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'ByteLimitation' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'AutoStart' AND t.name=N'bit' AND c.max_length=1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'LocalMachine_MachineId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'RemoteMachine_MachineId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'SpoofMachine_MachineId' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=1)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.Service') AND c.name=N'SecurityType' AND t.name=N'tinyint' AND c.max_length=1 AND c.is_nullable=0)
AND OBJECT_ID(N'dbo.User',N'U') IS NOT NULL
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'userId' AND t.name=N'uniqueidentifier' AND c.max_length=16 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'username' AND t.name=N'nvarchar' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'passwordHash' AND t.name=N'varbinary' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'passwordSalt' AND t.name=N'varbinary' AND c.max_length=-1 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'tokenVersion' AND t.name=N'int' AND c.max_length=4 AND c.is_nullable=0)
AND EXISTS(SELECT 1 FROM sys.columns c JOIN sys.types t ON t.user_type_id=c.user_type_id WHERE c.object_id=OBJECT_ID(N'dbo.User') AND c.name=N'Role' AND t.name=N'tinyint' AND c.max_length=1 AND c.is_nullable=0)
""";
    public const string ProductCompatibleExpression = LegacyCompatibleExpression + "\n" + """
AND OBJECT_ID(N'platform.HostDatabaseContract',N'U') IS NOT NULL
AND OBJECT_ID(N'platform.DuckSoupInstallationBinding',N'U') IS NOT NULL
AND (SELECT COUNT(*) FROM platform.__SchemaMigration)=4
AND (SELECT COUNT(*) FROM platform.__SchemaMigration WHERE MigrationId IN(1,2,3,4))=4
AND EXISTS(SELECT 1 FROM platform.HostDatabaseContract WHERE ContractKey='ducksoup-proxy-v1' AND ContractVersion=1 AND DatabaseName=DB_NAME() AND HostApiVersion='2.2.0-RELEASE')
""";
    public const string LegacyProbeSql = "SELECT CASE WHEN " + LegacyCompatibleExpression + " THEN 1 ELSE 0 END;";
    public const string ProductProbeSql = "SELECT CASE WHEN " + ProductCompatibleExpression + " THEN 1 ELSE 0 END;";
    public const string InstallationProbeSql = "SELECT COUNT(*) FROM platform.DuckSoupInstallationBinding b JOIN control.Installation i ON i.InstallationId=b.InstallationId AND i.CustomerId=b.CustomerId WHERE b.CustomerId=@customer AND b.InstallationId=@installation AND b.ContractKey='ducksoup-proxy-v1';";

    public static async Task RequireAsync(SqlConnection connection, SqlTransaction? transaction, bool product, CancellationToken ct)
    {
        try
        {
            await using var command = new SqlCommand(product ? ProductProbeSql : LegacyProbeSql, connection, transaction) { CommandTimeout = 10 };
            if (Convert.ToInt32(await command.ExecuteScalarAsync(ct)) != 1) throw new ProductDatabaseContractException();
        }
        catch (SqlException) { throw new ProductDatabaseContractException(); }
    }
    public static async Task RequireInstallationAsync(string connectionString, InstallationScope scope, CancellationToken ct)
    {
        if (scope.CustomerId < 1 || scope.InstallationId == Guid.Empty) throw new ArgumentException("Fixed installation scope required.");
        try
        {
            await using var connection = new SqlConnection(FilterDatabaseConnection.Validate(connectionString));
            await connection.OpenAsync(ct);
            await RequireAsync(connection, null, true, ct);
            await using var command = new SqlCommand(InstallationProbeSql, connection) { CommandTimeout = 10 };
            command.Parameters.AddWithValue("@customer", scope.CustomerId); command.Parameters.AddWithValue("@installation", scope.InstallationId);
            if (Convert.ToInt32(await command.ExecuteScalarAsync(ct)) != 1) throw new ProductDatabaseContractException();
        }
        catch (SqlException) { throw new ProductDatabaseContractException(); }
    }
    public static async Task RequireLegacyAsync(string connectionString, CancellationToken ct)
    {
        try
        {
            await using var connection = new SqlConnection(FilterDatabaseConnection.Validate(connectionString));
            await connection.OpenAsync(ct); await RequireAsync(connection, null, false, ct);
        }
        catch (SqlException) { throw new ProductDatabaseContractException(); }
    }
}
