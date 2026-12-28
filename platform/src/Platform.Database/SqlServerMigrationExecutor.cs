// Real SQL Server executor for IMigrationExecutor. Journal + script batches run in explicit transactions.
// NOTE (honesty): compile-verified only in this environment; execution requires a staging SQL Server (blocker B-2).

using Microsoft.Data.SqlClient;

namespace Platform.Database;

public sealed class SqlServerMigrationExecutor : IMigrationExecutor
{
    private readonly string _connectionString;
    private readonly string _appliedBy;

    public SqlServerMigrationExecutor(string connectionString, string? appliedBy = null)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        _appliedBy = string.IsNullOrWhiteSpace(appliedBy) ? "platform-migration-runner" : appliedBy;
    }

    public async Task EnsureJournalTableAsync(CancellationToken ct = default)
    {
        const string sql = """
            IF OBJECT_ID(N'platform.__SchemaMigration', N'U') IS NULL
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'platform')
                    EXEC(N'CREATE SCHEMA platform;');
                CREATE TABLE platform.__SchemaMigration
                (
                    MigrationId   int           NOT NULL PRIMARY KEY,
                    Name          nvarchar(128) NOT NULL,
                    ChecksumSha   char(64)      NOT NULL,
                    AppliedAtUtc  datetime2(3)  NOT NULL CONSTRAINT DF_SchemaMigration_AppliedAt DEFAULT (SYSUTCDATETIME()),
                    AppliedBy     nvarchar(128) NOT NULL CONSTRAINT DF_SchemaMigration_AppliedBy DEFAULT (SUSER_SNAME()),
                    DurationMs    bigint        NOT NULL CONSTRAINT DF_SchemaMigration_Duration DEFAULT (0)
                );
            END
            """;
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, conn);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetAppliedAsync(CancellationToken ct = default)
    {
        var result = new Dictionary<int, string>();
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(
            "SELECT MigrationId, ChecksumSha FROM platform.__SchemaMigration", conn);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
            result.Add(reader.GetInt32(0), reader.GetString(1));
        return result;
    }

    public async Task ExecuteBatchAsync(string batch, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var tx = (SqlTransaction)await conn.BeginTransactionAsync(ct);
        try
        {
            await using var cmd = new SqlCommand(batch, conn, tx) { CommandTimeout = 120 };
            await cmd.ExecuteNonQueryAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task RecordAppliedAsync(MigrationScript migration, long durationMs, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(
            "INSERT INTO platform.__SchemaMigration (MigrationId, Name, ChecksumSha, AppliedBy, DurationMs) " +
            "VALUES (@id, @name, @checksum, @by, @duration)", conn);
        cmd.Parameters.AddWithValue("@id", migration.MigrationId);
        cmd.Parameters.AddWithValue("@name", migration.Name);
        cmd.Parameters.AddWithValue("@checksum", migration.ChecksumSha256);
        cmd.Parameters.AddWithValue("@by", _appliedBy);
        cmd.Parameters.AddWithValue("@duration", durationMs);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task RecordRemovedAsync(int migrationId, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        await using var cmd = new SqlCommand(
            "DELETE FROM platform.__SchemaMigration WHERE MigrationId = @id", conn);
        cmd.Parameters.AddWithValue("@id", migrationId);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
