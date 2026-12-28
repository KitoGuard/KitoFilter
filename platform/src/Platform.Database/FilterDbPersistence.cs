// Filter DB persistence for the runtime seam (Platform.Contracts.IPersistence).
// Honesty notes: compile-verified only in this environment; live execution requires a staging
// SQL Server (blocker B-2). All statements are static constants with parameterized values —
// no caller-supplied text is ever concatenated into SQL (AGENT.md §12).

using System.Data;
using Microsoft.Data.SqlClient;
using Platform.Contracts;

namespace Platform.Database;

public sealed class FilterDbPersistence : IPersistence, ISettingPersistenceReader, ISecurityAuditPersistence
{
    private readonly string _connectionString;

    public FilterDbPersistence(string connectionString)
    {
        _connectionString = FilterDatabaseConnection.Validate(connectionString);
    }

    public bool IsAvailable => true;

    public const string SecurityAuditInsertSql = "INSERT INTO control.Audit(AuditId,PrincipalId,Audience,CustomerId,InstallationId,Action,Outcome,OperationId,AtUtc) "
        + "VALUES(@AuditId,NULL,'Customer',@CustomerId,@InstallationId,@Action,@Outcome,NULL,@AtUtc);";
    public static List<(string Name, object? Value)> BuildSecurityAuditParameters(SecurityAuditEvent audit, int customerId, Guid installationId)
    {
        if (audit.AuditId == Guid.Empty || !FeatureId.IsValid(audit.FeatureId) || customerId < 1 || installationId == Guid.Empty
            || string.IsNullOrWhiteSpace(audit.Code) || audit.Code.Length > 64 || audit.Code.Any(char.IsControl)
            || string.IsNullOrWhiteSpace(audit.Outcome) || audit.Outcome.Length > 32 || audit.Outcome.Any(char.IsControl))
            throw new ArgumentException("Invalid content-free security audit contract.");
        return [("@AuditId", audit.AuditId), ("@CustomerId", customerId), ("@InstallationId", installationId),
            ("@Action", audit.FeatureId + "/" + audit.Code), ("@Outcome", audit.Outcome), ("@AtUtc", audit.AtUtc.UtcDateTime)];
    }
    public async Task<PersistenceOutcome> SaveSecurityAuditAsync(SecurityAuditEvent audit, int customerId, Guid installationId, CancellationToken ct)
    {
        var parameters = BuildSecurityAuditParameters(audit, customerId, installationId);
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(ct);
            await DuckSoupDatabaseContract.RequireAsync(connection, null, true, ct);
            await using var command = new SqlCommand(SecurityAuditInsertSql, connection) { CommandTimeout = 5 };
            foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            await command.ExecuteNonQueryAsync(ct);
            return PersistenceOutcome.Ok();
        }
        catch (SqlException) { return PersistenceOutcome.Fail("security-audit-sql-unavailable"); }
        catch (ProductDatabaseContractException) { return PersistenceOutcome.Fail("shared-database-contract-unavailable"); }
    }


    // ---- static SQL (filter schema from migrations/0001_initial_filter_db.sql) ----

    public static string FeatureInsertSql { get; } =
        "IF NOT EXISTS (SELECT 1 FROM filter.FeatureDefinition WHERE FeatureId = @FeatureId) " +
        "INSERT INTO filter.FeatureDefinition (FeatureId, Name, Domain, Description, IsEnabled, ActivationMode) " +
        "VALUES (@FeatureId, @FeatureName, @Domain, @Description, 0, 11);";

    public static string SettingDefinitionInsertSql { get; } =
        "IF NOT EXISTS (SELECT 1 FROM filter.SettingDefinition WHERE FeatureId = @FeatureId AND SettingKey = @SettingKey) " +
        "INSERT INTO filter.SettingDefinition (FeatureId, SettingKey, ValueType, DefaultValue, ActivationMode, OwnerComponent, Description) " +
        "VALUES (@FeatureId, @SettingKey, @ValueType, @DefaultValue, @ActivationMode, @OwnerComponent, @Description);";

    public static string SettingValueUpdateSql { get; } =
        "UPDATE filter.SettingValue SET SavedValue = @SavedValue, EffectiveValue = @EffectiveValue, " +
        "PendingActivation = @PendingActivation, LastApplyResult = @LastApplyResult, LastApplyAtUtc = @LastApplyAtUtc, " +
        "SavedAtUtc = SYSUTCDATETIME(), SavedRevision = @SavedRevision, EffectiveRevision = @EffectiveRevision, " +
        "HasRuntimeAcknowledgement = @HasAck " +
        "WHERE ScopeType = @ScopeType AND ScopeId = @ScopeId AND SettingId = " +
        "(SELECT SettingId FROM filter.SettingDefinition WHERE FeatureId = @FeatureId AND SettingKey = @SettingKey) " +
        "AND (SavedRevision < @SavedRevision OR (SavedRevision = @SavedRevision AND EffectiveRevision <= @EffectiveRevision " +
        "AND ((SavedValue IS NULL AND @SavedValue IS NULL) OR (SavedValue COLLATE Latin1_General_100_BIN2 = @SavedValue COLLATE Latin1_General_100_BIN2 " +
        "AND DATALENGTH(SavedValue)=DATALENGTH(@SavedValue)))));";

    public static string SettingValueInsertSql { get; } =
        "INSERT INTO filter.SettingValue (SettingId, ScopeType, ScopeId, SavedValue, EffectiveValue, " +
        "PendingActivation, LastApplyResult, LastApplyAtUtc, SavedRevision, EffectiveRevision, HasRuntimeAcknowledgement) " +
        "SELECT SettingId, @ScopeType, @ScopeId, @SavedValue, @EffectiveValue, @PendingActivation, @LastApplyResult, @LastApplyAtUtc, " +
        "@SavedRevision, @EffectiveRevision, @HasAck " +
        "FROM filter.SettingDefinition " +
        "WHERE FeatureId = @FeatureId AND SettingKey = @SettingKey AND NOT EXISTS " +
        "(SELECT 1 FROM filter.SettingValue v WHERE v.SettingId = filter.SettingDefinition.SettingId " +
        "AND v.ScopeType = @ScopeType AND v.ScopeId = @ScopeId);";

    // Successful transaction/zero-row stale updates are NOT proof that this revision was persisted.
    public const string SettingValueConfirmSql = "SELECT COUNT(*) FROM filter.SettingValue v JOIN filter.SettingDefinition d ON d.SettingId=v.SettingId "
        + "WHERE d.FeatureId=@FeatureId AND d.SettingKey=@SettingKey AND v.ScopeType=@ScopeType AND v.ScopeId=@ScopeId AND v.SavedRevision=@SavedRevision "
        + "AND ((v.SavedValue IS NULL AND @SavedValue IS NULL) OR (v.SavedValue COLLATE Latin1_General_100_BIN2 = @SavedValue COLLATE Latin1_General_100_BIN2 "
        + "AND DATALENGTH(v.SavedValue)=DATALENGTH(@SavedValue)));";

    public static string ActionRequestInsertSql { get; } =
        "IF NOT EXISTS (SELECT 1 FROM filter.ActionRequest WHERE IdempotencyKey = @IdempotencyKey) " +
        "INSERT INTO filter.ActionRequest (RequestId, IdempotencyKey, ActionId, PrincipalId, Payload, Status, " +
        "ResultCode, RetryCount, CreatedAtUtc, ProcessedAtUtc, DeadLetterReason) " +
        "VALUES (@RequestId, @IdempotencyKey, @ActionId, @PrincipalId, @Payload, @Status, @ResultCode, " +
        "@RetryCount, @CreatedAtUtc, @ProcessedAtUtc, @DeadLetterReason);";

    public static string ActionRequestUpdateSql { get; } =
        "UPDATE filter.ActionRequest SET Status = @Status, RetryCount = @RetryCount, Payload = @Payload, " +
        "ProcessedAtUtc = @ProcessedAtUtc, DeadLetterReason = @DeadLetterReason " +
        "WHERE IdempotencyKey = @IdempotencyKey AND RequestId = @RequestId " +
        "AND PrincipalId = @PrincipalId AND ActionId = @ActionId AND RetryCount <= @RetryCount " +
        "AND Status NOT IN (3,5,6) AND (Status <> 2 OR @Status <> 1);";

    // ---- pure parameter builders (unit-testable without a database) ----

    public static List<(string Name, object? Value)> BuildFeatureParameters(SettingDescriptor descriptor, string featureName, string domain)
    {
        return new List<(string, object?)>
        {
            ("@FeatureId", descriptor.FeatureId),
            ("@FeatureName", featureName),
            ("@Domain", domain),
            ("@Description", (string?)null),
        };
    }

    public static List<(string Name, object? Value)> BuildSettingParameters(SettingDescriptor descriptor, SettingSnapshot snapshot, string scopeType, string scopeId)
    {
        byte? pending = snapshot.PendingActivation == ActivationMode.IMMEDIATE ? null : (byte)snapshot.PendingActivation;
        return new List<(string, object?)>
        {
            ("@FeatureId", descriptor.FeatureId),
            ("@SettingKey", descriptor.SettingKey),
            ("@ValueType", descriptor.ValueType),
            ("@DefaultValue", descriptor.DefaultValue),
            ("@ActivationMode", (byte)descriptor.ActivationMode),
            ("@OwnerComponent", (byte)descriptor.Owner),
            ("@Description", descriptor.Description),
            ("@ScopeType", scopeType),
            ("@ScopeId", scopeId),
            ("@SavedRevision", snapshot.SavedRevision),
            ("@EffectiveRevision", snapshot.EffectiveRevision),
            ("@HasAck", snapshot.HasRuntimeAcknowledgement),
            ("@SavedValue", snapshot.SavedValue),
            ("@EffectiveValue", snapshot.EffectiveValue),
            ("@PendingActivation", pending),
            ("@LastApplyResult", snapshot.LastApplyResult),
            ("@LastApplyAtUtc", snapshot.LastApplyAtUtc?.UtcDateTime),
        };
    }

    public static List<(string Name, object? Value)> BuildActionParameters(ActionRequestSnapshot request)
    {
        return new List<(string, object?)>
        {
            ("@RequestId", request.RequestId),
            ("@IdempotencyKey", request.IdempotencyKey),
            ("@ActionId", request.ActionId),
            ("@PrincipalId", request.PrincipalId),
            ("@Payload", string.Join('\u001f', request.Args)),
            ("@Status", (byte)request.Status),
            ("@ResultCode", (int?)null),
            ("@RetryCount", request.RetryCount),
            ("@CreatedAtUtc", request.CreatedAtUtc.UtcDateTime),
            ("@ProcessedAtUtc", request.ProcessedAtUtc?.UtcDateTime),
            ("@DeadLetterReason", request.DeadLetterReason),
        };
    }

    // ---- IPersistence (compile-verified only until B-2 clears) ----

    public async Task<PersistenceOutcome> SaveSettingSnapshotAsync(SettingDescriptor descriptor, SettingSnapshot snapshot, string scopeType, string scopeId, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await DuckSoupDatabaseContract.RequireAsync(connection, null, true, cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            await ExecuteAsync(connection, transaction, FeatureInsertSql, BuildFeatureParameters(descriptor, descriptor.FeatureId, DomainOf(descriptor.FeatureId)), cancellationToken);
            await ExecuteAsync(connection, transaction, SettingDefinitionInsertSql, BuildSettingParameters(descriptor, snapshot, scopeType, scopeId), cancellationToken);
            await ExecuteAsync(connection, transaction, SettingValueUpdateSql, BuildSettingParameters(descriptor, snapshot, scopeType, scopeId), cancellationToken);
            await ExecuteAsync(connection, transaction, SettingValueInsertSql, BuildSettingParameters(descriptor, snapshot, scopeType, scopeId), cancellationToken);
            await using var confirm = new SqlCommand(SettingValueConfirmSql, connection, transaction);
            foreach (var (name, value) in BuildSettingParameters(descriptor, snapshot, scopeType, scopeId)) confirm.Parameters.AddWithValue(name, value ?? DBNull.Value);
            if (Convert.ToInt32(await confirm.ExecuteScalarAsync(cancellationToken)) != 1)
                return PersistenceOutcome.Fail("saved-revision-conflict-not-persisted");

            await transaction.CommitAsync(cancellationToken);
            return PersistenceOutcome.Ok();
        }
        catch (Exception)
        {
            return PersistenceOutcome.Fail("filter-db-save-not-confirmed");
        }
    }

    public async Task<PersistenceOutcome> SaveActionRequestAsync(ActionRequestSnapshot request, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await DuckSoupDatabaseContract.RequireAsync(connection, null, true, cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            await ExecuteAsync(connection, transaction, ActionRequestInsertSql, BuildActionParameters(request), cancellationToken);
            await ExecuteAsync(connection, transaction, ActionRequestUpdateSql, BuildActionParameters(request), cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return PersistenceOutcome.Ok();
        }
        catch (Exception)
        {
            return PersistenceOutcome.Fail("filter-db-save-not-confirmed");
        }
    }

    public async Task<IReadOnlyList<SettingSnapshot>> LoadSettingSnapshotsAsync(string featureId, string scopeType, string scopeId, CancellationToken ct)
    {
        await using var c = new SqlConnection(_connectionString);
        await c.OpenAsync(ct);
        await DuckSoupDatabaseContract.RequireAsync(c, null, true, ct);
        await using var command = new SqlCommand("""
            SELECT d.SettingKey,v.SavedValue,v.SavedRevision FROM filter.SettingValue v
            JOIN filter.SettingDefinition d ON d.SettingId=v.SettingId
            WHERE d.FeatureId=@feature AND v.ScopeType=@type AND v.ScopeId=@scope;
            """, c);
        command.Parameters.AddWithValue("@feature", featureId);
        command.Parameters.AddWithValue("@type", scopeType);
        command.Parameters.AddWithValue("@scope", scopeId);
        await using var r = await command.ExecuteReaderAsync(ct);
        var result = new List<SettingSnapshot>();
        while (await r.ReadAsync(ct)) result.Add(new SettingSnapshot { SettingKey = r.GetString(0), SavedValue = r.IsDBNull(1) ? null : r.GetString(1), SavedRevision = r.GetInt64(2) });
        return result;
    }

    private static string DomainOf(string featureId)
    {
        int dash = featureId.IndexOf('-');
        return dash > 0 ? featureId[..dash] : "DIAG";
    }

    private static async Task ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql, List<(string Name, object? Value)> parameters, CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection, transaction);
        foreach ((string name, object? value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
