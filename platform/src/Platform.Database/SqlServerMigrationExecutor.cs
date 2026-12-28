// Compile-verified adapter. Actual SQL Server transactions/DDL require B-2 staging acceptance.
using System.Data;
using Microsoft.Data.SqlClient;

namespace Platform.Database;

public sealed class SqlServerMigrationExecutor : IMigrationExecutor
{
    private readonly string _connectionString;
    private readonly string _appliedBy;
    private const string JournalSelect = """
        IF OBJECT_ID(N'platform.__SchemaMigration', N'U') IS NOT NULL
            SELECT MigrationId, ChecksumSha FROM platform.__SchemaMigration;
        ELSE SELECT CAST(NULL AS int) AS MigrationId, CAST(NULL AS char(64)) AS ChecksumSha WHERE 1 = 0;
        """;
    private const string LockSql = """
        SET XACT_ABORT ON;
        DECLARE @result int;
        EXEC @result = sys.sp_getapplock @Resource = N'KitoFilter.SchemaMigrations.v1',
            @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 30000;
        IF @result < 0 THROW 51000, 'Cannot acquire the product migration lock.', 1;
        """;

    public SqlServerMigrationExecutor(string connectionString, string? appliedBy = null)
    {
        _connectionString = FilterDatabaseConnection.Validate(connectionString);
        _appliedBy = string.IsNullOrWhiteSpace(appliedBy) ? "platform-migration-runner" : appliedBy;
        if (_appliedBy.Length > 128) throw new ArgumentException("AppliedBy is too long.", nameof(appliedBy));
    }

    public async Task EnsureJournalTableAsync(CancellationToken ct = default)
    {
        await using var tx = await BeginMigrationAsync(ct);
        await tx.ExecuteBatchAsync("""
            IF OBJECT_ID(N'platform.__SchemaMigration', N'U') IS NULL
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'platform') EXEC(N'CREATE SCHEMA platform;');
                CREATE TABLE platform.__SchemaMigration
                (
                    MigrationId int NOT NULL PRIMARY KEY, Name nvarchar(128) NOT NULL, ChecksumSha char(64) NOT NULL,
                    AppliedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_SchemaMigration_AppliedAt DEFAULT (SYSUTCDATETIME()),
                    AppliedBy nvarchar(128) NOT NULL CONSTRAINT DF_SchemaMigration_AppliedBy DEFAULT (SUSER_SNAME()),
                    DurationMs bigint NOT NULL CONSTRAINT DF_SchemaMigration_Duration DEFAULT (0)
                );
            END
            """, ct);
        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetAppliedAsync(CancellationToken ct = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await DuckSoupDatabaseContract.RequireAsync(connection, null, false, ct);
        return await ReadJournalAsync(connection, null, ct);
    }

    public async Task<IMigrationTransaction> BeginMigrationAsync(CancellationToken ct = default)
    {
        var connection = new SqlConnection(_connectionString);
        SqlTransaction? transaction = null;
        try
        {
            await connection.OpenAsync(ct);
            transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await DuckSoupDatabaseContract.RequireAsync(connection, transaction, false, ct);
            await using var command = new SqlCommand(LockSql, connection, transaction) { CommandTimeout = 40 };
            await command.ExecuteNonQueryAsync(ct);
            return new Transaction(connection, transaction, _appliedBy);
        }
        catch
        {
            if (transaction is not null) await transaction.DisposeAsync();
            await connection.DisposeAsync();
            throw;
        }
    }

    private static async Task<IReadOnlyDictionary<int, string>> ReadJournalAsync(SqlConnection connection, SqlTransaction? tx, CancellationToken ct)
    {
        await using var command = new SqlCommand(JournalSelect, connection, tx);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new Dictionary<int, string>();
        while (await reader.ReadAsync(ct)) result.Add(reader.GetInt32(0), reader.GetString(1));
        return result;
    }

    private sealed class Transaction(SqlConnection connection, SqlTransaction transaction, string appliedBy) : IMigrationTransaction
    {
        private bool _committed;
        public Task<IReadOnlyDictionary<int, string>> GetAppliedAsync(CancellationToken ct = default) => ReadJournalAsync(connection, transaction, ct);
        public async Task ExecuteBatchAsync(string batch, CancellationToken ct = default)
        {
            await using var command = new SqlCommand(batch, connection, transaction) { CommandTimeout = 120 };
            await command.ExecuteNonQueryAsync(ct);
        }
        public async Task RecordAppliedAsync(MigrationScript migration, long durationMs, CancellationToken ct = default)
        {
            await using var command = new SqlCommand("""
                INSERT INTO platform.__SchemaMigration (MigrationId, Name, ChecksumSha, AppliedBy, DurationMs)
                VALUES (@id, @name, @checksum, @by, @duration);
                """, connection, transaction);
            command.Parameters.Add("@id", SqlDbType.Int).Value = migration.MigrationId;
            command.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = migration.Name;
            command.Parameters.Add("@checksum", SqlDbType.Char, 64).Value = migration.ChecksumSha256;
            command.Parameters.Add("@by", SqlDbType.NVarChar, 128).Value = appliedBy;
            command.Parameters.Add("@duration", SqlDbType.BigInt).Value = durationMs;
            await command.ExecuteNonQueryAsync(ct);
        }
        public async Task RecordRemovedAsync(int migrationId, CancellationToken ct = default)
        {
            await using var command = new SqlCommand("DELETE FROM platform.__SchemaMigration WHERE MigrationId = @id;", connection, transaction);
            command.Parameters.Add("@id", SqlDbType.Int).Value = migrationId;
            await command.ExecuteNonQueryAsync(ct);
        }
        public async Task CommitAsync(CancellationToken ct = default)
        {
            await transaction.CommitAsync(ct);
            _committed = true;
        }
        public async ValueTask DisposeAsync()
        {
            try
            {
                // Rollback uses a non-cancelled token; cleanup must not mask the original cancellation/failure.
                if (!_committed) try { await transaction.RollbackAsync(CancellationToken.None); } catch (SqlException) { }
            }
            finally { await transaction.DisposeAsync(); await connection.DisposeAsync(); }
        }
    }
}
