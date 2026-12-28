// Production SQL Server control-store. Static parameterized SQL; no game DB access.
// Compiled and source/parameter reviewed here. Live transaction/permission tests remain B-2.
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Platform.Contracts;

namespace Platform.Database;

public sealed class SqlControlStore(string connectionString) : IControlStore
{
    private readonly string _connectionString = FilterDatabaseConnection.Validate(connectionString);
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = false };
    public static string SerializeStoredReceipt(OperationReceipt receipt) => JsonSerializer.Serialize(receipt with { OneTimeLicenseKey = null }, Json);
    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    private static SqlCommand Command(SqlConnection c, SqlTransaction? t, string sql, params (string Name, object? Value)[] args)
    {
        var command = new SqlCommand(sql, c, t) { CommandTimeout = 30 };
        foreach (var (name, value) in args) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }
    private async Task<SqlConnection> OpenAsync(CancellationToken ct)
    {
        var c = new SqlConnection(_connectionString);
        try { await c.OpenAsync(ct); await DuckSoupDatabaseContract.RequireAsync(c, null, true, ct); return c; } catch { await c.DisposeAsync(); throw; }
    }
    private static DateTimeOffset Date(SqlDataReader r, int i) => new(DateTime.SpecifyKind(r.GetDateTime(i), DateTimeKind.Utc));
    private static async Task<int> Execute(SqlConnection c, SqlTransaction? t, string sql, CancellationToken ct, params (string Name, object? Value)[] args)
    { await using var cmd = Command(c, t, sql, args); return await cmd.ExecuteNonQueryAsync(ct); }
    private static async Task<object?> Scalar(SqlConnection c, SqlTransaction? t, string sql, CancellationToken ct, params (string Name, object? Value)[] args)
    { await using var cmd = Command(c, t, sql, args); return await cmd.ExecuteScalarAsync(ct); }

    public async Task<OperatorCredential?> FindOperatorAsync(string normalizedLogin, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct);
        await using var cmd = Command(c, null, "SELECT PrincipalId,Login,Enabled,SecurityVersion,PasswordSalt,PasswordHash,PasswordIterations FROM control.Operator WHERE NormalizedLogin=@login", ("@login", normalizedLogin));
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? new OperatorCredential(r.GetGuid(0), r.GetString(1), r.GetBoolean(2), r.GetInt32(3), (byte[])r[4], (byte[])r[5], r.GetInt32(6)) : null;
    }
    public async Task StoreSessionAsync(ControlSession session, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct);
        await Execute(c, null, """
            INSERT INTO control.Session(SessionId,PrincipalId,Audience,TokenHash,SecurityVersion,ExpiresAtUtc)
            SELECT @id,@principal,@audience,@hash,@version,@expires FROM control.Operator
            WHERE PrincipalId=@principal AND Enabled=1 AND SecurityVersion=@version;
            IF @@ROWCOUNT <> 1 THROW 51010, 'Operator disabled or changed.', 1;
            """, ct, ("@id", session.SessionId), ("@principal", session.PrincipalId), ("@audience", session.Audience.ToString()),
            ("@hash", session.TokenHash), ("@version", session.SecurityVersion), ("@expires", session.ExpiresAtUtc.UtcDateTime));
    }
    public async Task<ControlActor?> ResolveSessionAsync(string tokenHash, PanelAudience audience, DateTimeOffset now, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct);
        return await ReadActor(c, null, tokenHash, null, audience, now, ct);
    }
    private static async Task<ControlActor?> ReadActor(SqlConnection c, SqlTransaction? t, string? hash, Guid? sessionId, PanelAudience audience, DateTimeOffset now, CancellationToken ct)
    {
        const string sql = """
            SELECT o.PrincipalId,s.SessionId,o.Login,s.ElevatedUntilUtc FROM control.Session s JOIN control.Operator o ON o.PrincipalId=s.PrincipalId
            WHERE ((@hash IS NOT NULL AND s.TokenHash=@hash) OR (@id IS NOT NULL AND s.SessionId=@id))
            AND s.Audience=@audience AND s.Revoked=0 AND o.Enabled=1 AND s.ExpiresAtUtc>@now AND s.SecurityVersion=o.SecurityVersion;
            """;
        Guid principal, sid; string login; DateTimeOffset? elevated;
        await using (var cmd = Command(c, t, sql, ("@hash", hash), ("@id", sessionId), ("@audience", audience.ToString()), ("@now", now.UtcDateTime)))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
        { if (!await r.ReadAsync(ct)) return null; principal = r.GetGuid(0); sid = r.GetGuid(1); login = r.GetString(2); elevated = r.IsDBNull(3) ? null : Date(r, 3); }
        var grants = new List<OperatorGrant>();
        await using (var cmd = Command(c, t, "SELECT Role,CustomerId,InstallationId FROM control.OperatorGrant WHERE PrincipalId=@principal", ("@principal", principal)))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct))
                if (Enum.TryParse<PanelRole>(r.GetString(0), false, out var role) && Enum.IsDefined(role))
                    grants.Add(new OperatorGrant(role, r.IsDBNull(1) ? null : r.GetInt32(1), r.IsDBNull(2) ? null : r.GetGuid(2)));
        return new ControlActor(principal, sid, login, audience, grants, elevated);
    }
    private static async Task RequireCurrent(SqlConnection c, SqlTransaction t, ControlActor actor, ControlPermission permission, InstallationScope? scope, CancellationToken ct)
    {
        var current = await ReadActor(c, t, null, actor.SessionId, actor.Audience, DateTimeOffset.UtcNow, ct);
        if (current is null || current.PrincipalId != actor.PrincipalId || !ControlAuthorization.Allows(current, permission, scope))
            throw new UnauthorizedAccessException("Session or grants changed.");
        if (permission is ControlPermission.IssueLicense or ControlPermission.RevokeLicense
            && (current.SensitiveApprovalUntilUtc is null || current.SensitiveApprovalUntilUtc <= DateTimeOffset.UtcNow))
            throw new UnauthorizedAccessException("Sensitive approval expired.");
    }
    public async Task RevokeSessionAsync(Guid sessionId, CancellationToken ct)
    { await using var c = await OpenAsync(ct); await Execute(c, null, "UPDATE control.Session SET Revoked=1 WHERE SessionId=@id", ct, ("@id", sessionId)); }
    public async Task ElevateSessionAsync(Guid sessionId, DateTimeOffset untilUtc, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct);
        await Execute(c, null, "UPDATE control.Session SET ElevatedUntilUtc=@until WHERE SessionId=@id AND Revoked=0 AND ExpiresAtUtc>SYSUTCDATETIME();", ct,
            ("@id", sessionId), ("@until", untilUtc.UtcDateTime));
    }
    // Minimum real control-store readiness, not game/native/schema-checksum/release acceptance.
    public const string ReadinessSql = "SELECT CASE WHEN " + DuckSoupDatabaseContract.ProductCompatibleExpression + " AND (" + """
         (SELECT COUNT(*) FROM platform.__SchemaMigration)=4
        AND (SELECT COUNT(*) FROM platform.__SchemaMigration WHERE MigrationId IN (1,2,3,4))=4
        AND OBJECT_ID(N'control.Installation',N'U') IS NOT NULL
        AND OBJECT_ID(N'control.Operator',N'U') IS NOT NULL
        AND OBJECT_ID(N'control.OperatorGrant',N'U') IS NOT NULL
        AND OBJECT_ID(N'control.Session',N'U') IS NOT NULL
        AND OBJECT_ID(N'control.LicenseBinding',N'U') IS NOT NULL
        AND OBJECT_ID(N'control.LicenseEntitlement',N'U') IS NOT NULL
        AND OBJECT_ID(N'control.Operation',N'U') IS NOT NULL
        AND OBJECT_ID(N'control.Audit',N'U') IS NOT NULL
        AND COL_LENGTH(N'control.Session',N'ElevatedUntilUtc') IS NOT NULL
        AND COL_LENGTH(N'control.LicenseBinding',N'CustomerId') IS NOT NULL
        AND HAS_PERMS_BY_NAME(N'control.Operator','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'control.OperatorGrant','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'control.Session','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'control.Session','OBJECT','INSERT')=1
        AND HAS_PERMS_BY_NAME(N'control.Session','OBJECT','UPDATE')=1
        AND HAS_PERMS_BY_NAME(N'control.Operation','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'control.Operation','OBJECT','INSERT')=1
        AND HAS_PERMS_BY_NAME(N'control.Operation','OBJECT','UPDATE')=1
        AND HAS_PERMS_BY_NAME(N'control.Audit','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'control.Audit','OBJECT','INSERT')=1
        AND HAS_PERMS_BY_NAME(N'control.Installation','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'filter.Customer','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'filter.LicenseRef','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'control.LicenseBinding','OBJECT','SELECT')=1
        AND HAS_PERMS_BY_NAME(N'control.LicenseEntitlement','OBJECT','SELECT')=1
        ) THEN 1 ELSE 0 END;
        """;

    public async Task<bool> IsReadyAsync(CancellationToken ct)
    {
        try
        {
            await using var c = await OpenAsync(ct);
            var ready = await Scalar(c, null, ReadinessSql, ct);
            return Convert.ToInt32(ready) == 1;
        }
        catch (SqlException) { return false; }
        catch (ProductDatabaseContractException) { return false; }
    }
    public async Task<IReadOnlyList<CustomerInfo>> GetCustomersAsync(CancellationToken ct)
    {
        await using var c = await OpenAsync(ct); await using var cmd = Command(c, null, "SELECT TOP(200) CustomerId,DisplayName,Status FROM filter.Customer ORDER BY CustomerId DESC");
        await using var r = await cmd.ExecuteReaderAsync(ct); var items = new List<CustomerInfo>();
        while (await r.ReadAsync(ct)) items.Add(new CustomerInfo(r.GetInt32(0), r.GetString(1), r.GetString(2))); return items;
    }
    public async Task<IReadOnlyList<InstallationInfo>> GetInstallationsAsync(int customerId, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct); await using var cmd = Command(c, null, "SELECT TOP(200) InstallationId,CustomerId,DisplayName,Status FROM control.Installation WHERE CustomerId=@customer ORDER BY CreatedAtUtc DESC", ("@customer", customerId));
        await using var r = await cmd.ExecuteReaderAsync(ct); var items = new List<InstallationInfo>();
        while (await r.ReadAsync(ct)) items.Add(new InstallationInfo(r.GetGuid(0), r.GetInt32(1), r.GetString(2), r.GetString(3))); return items;
    }
    public async Task<IReadOnlyList<LicenseInfo>> GetLicensesAsync(int customerId, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct); var items = new List<LicenseInfo>();
        await using (var cmd = Command(c, null, "SELECT TOP(200) l.LicenseId,l.CustomerId,b.InstallationId,l.Status,l.ExpiresAtUtc FROM filter.LicenseRef l JOIN control.LicenseBinding b ON b.LicenseId=l.LicenseId WHERE l.CustomerId=@customer ORDER BY l.LicenseId DESC", ("@customer", customerId)))
        await using (var r = await cmd.ExecuteReaderAsync(ct))
            while (await r.ReadAsync(ct)) items.Add(new LicenseInfo(r.GetInt32(0), r.GetInt32(1), r.GetGuid(2), r.GetString(3), Date(r, 4), []));
        for (int i = 0; i < items.Count; i++)
        {
            var features = new List<string>();
            await using var cmd = Command(c, null, "SELECT FeatureId FROM control.LicenseEntitlement WHERE LicenseId=@id ORDER BY FeatureId", ("@id", items[i].LicenseId));
            await using var r = await cmd.ExecuteReaderAsync(ct); while (await r.ReadAsync(ct)) features.Add(r.GetString(0));
            items[i] = items[i] with { Entitlements = features.ToArray() };
        }
        return items;
    }
    public async Task<bool> HasEntitlementAsync(InstallationScope scope, string featureId, DateTimeOffset now, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct);
        return await Entitlement(c, null, scope, featureId, now, ct);
    }
    private static async Task<bool> Entitlement(SqlConnection c, SqlTransaction? t, InstallationScope scope, string feature, DateTimeOffset now, CancellationToken ct)
    {
        return Convert.ToInt32(await Scalar(c, t, """
            SELECT COUNT(*) FROM control.LicenseBinding b JOIN filter.LicenseRef l ON l.LicenseId=b.LicenseId
            JOIN control.Installation i ON i.InstallationId=b.InstallationId AND i.CustomerId=l.CustomerId
            JOIN filter.Customer c ON c.CustomerId=i.CustomerId JOIN control.LicenseEntitlement e ON e.LicenseId=l.LicenseId
            WHERE i.CustomerId=@customer AND i.InstallationId=@installation AND e.FeatureId=@feature
            AND i.Status='Active' AND c.Status='Active' AND l.Status='Active' AND b.RevokedAtUtc IS NULL
            AND l.ExpiresAtUtc>@now AND l.IssuedAtUtc<=@now;
            """, ct, ("@customer", scope.CustomerId), ("@installation", scope.InstallationId), ("@feature", feature), ("@now", now.UtcDateTime))) > 0;
    }
    private static Task<int> Audit(SqlConnection c, SqlTransaction? t, ControlAudit audit, CancellationToken ct) => Execute(c, t, """
        INSERT INTO control.Audit(AuditId,PrincipalId,Audience,CustomerId,InstallationId,Action,Outcome,OperationId,AtUtc)
        VALUES(@id,@principal,@audience,@customer,@installation,@action,@outcome,@operation,@at);
        """, ct, ("@id", audit.AuditId), ("@principal", audit.PrincipalId), ("@audience", audit.Audience.ToString()),
        ("@customer", audit.CustomerId), ("@installation", audit.InstallationId), ("@action", audit.Action), ("@outcome", audit.Outcome),
        ("@operation", audit.OperationId), ("@at", audit.AtUtc.UtcDateTime));
    public async Task AppendAuditAsync(ControlAudit audit, CancellationToken ct)
    { await using var c = await OpenAsync(ct); await Audit(c, null, audit, ct); }
    public async Task<IReadOnlyList<ControlAudit>> ReadAuditAsync(PanelAudience audience, InstallationScope? scope, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct);
        await using var cmd = Command(c, null, """
            SELECT TOP(100) AuditId,PrincipalId,Audience,CustomerId,InstallationId,Action,Outcome,OperationId,AtUtc
            FROM control.Audit WHERE Audience=@audience AND
            ((@customer IS NULL AND @installation IS NULL) OR (CustomerId=@customer AND InstallationId=@installation)) ORDER BY AtUtc DESC;
            """, ("@audience", audience.ToString()), ("@customer", scope?.CustomerId), ("@installation", scope?.InstallationId));
        await using var r = await cmd.ExecuteReaderAsync(ct); var items = new List<ControlAudit>();
        while (await r.ReadAsync(ct)) items.Add(new ControlAudit(r.GetGuid(0), r.IsDBNull(1) ? null : r.GetGuid(1), Enum.Parse<PanelAudience>(r.GetString(2)),
            r.IsDBNull(3) ? null : r.GetInt32(3), r.IsDBNull(4) ? null : r.GetGuid(4), r.GetString(5), r.GetString(6), r.IsDBNull(7) ? null : r.GetGuid(7), Date(r, 8)));
        return items;
    }

    private static async Task<OperationReceipt?> Existing(SqlConnection c, SqlTransaction t, ControlActor actor, InstallationScope? scope, string key, ControlOperation op, CancellationToken ct)
    {
        await using var cmd = Command(c, t, """
            SELECT PayloadHash,ResultJson FROM control.Operation WITH(UPDLOCK,HOLDLOCK)
            WHERE Audience=@audience AND PrincipalId=@principal AND IdempotencyKey=@key
            AND (CustomerId=@customer OR (CustomerId IS NULL AND @customer IS NULL))
            AND (InstallationId=@installation OR (InstallationId IS NULL AND @installation IS NULL));
            """, ("@audience", actor.Audience.ToString()), ("@principal", actor.PrincipalId), ("@key", key),
            ("@customer", scope?.CustomerId), ("@installation", scope?.InstallationId));
        await using var r = await cmd.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) return null;
        if (!string.Equals(r.GetString(0), Hash(JsonSerializer.Serialize(op, Json)), StringComparison.Ordinal)) throw new InvalidOperationException("idempotency-conflict");
        return JsonSerializer.Deserialize<OperationReceipt>(r.GetString(1), Json) ?? throw new InvalidOperationException("invalid-stored-receipt");
    }
    private static async Task InsertOperation(SqlConnection c, SqlTransaction t, ControlActor actor, InstallationScope? scope, string key, ControlOperation op, OperationReceipt receipt, CancellationToken ct)
    {
        await Execute(c, t, """
            INSERT INTO control.Operation(OperationId,Audience,PrincipalId,CustomerId,InstallationId,IdempotencyKey,PayloadHash,OperationKind,State,ResultJson)
            VALUES(@id,@audience,@principal,@customer,@installation,@key,@hash,@kind,@state,@result);
            """, ct, ("@id", receipt.OperationId), ("@audience", actor.Audience.ToString()), ("@principal", actor.PrincipalId),
            ("@customer", scope?.CustomerId), ("@installation", scope?.InstallationId), ("@key", key), ("@hash", Hash(JsonSerializer.Serialize(op, Json))),
            ("@kind", op.Kind.ToString()), ("@state", receipt.State.ToString()), ("@result", SerializeStoredReceipt(receipt)));
        await Audit(c, t, new ControlAudit(Guid.NewGuid(), actor.PrincipalId, actor.Audience, scope?.CustomerId ?? op.CustomerId,
            scope?.InstallationId ?? op.InstallationId, op.Kind.ToString(), "accepted", receipt.OperationId, DateTimeOffset.UtcNow), ct);
    }
    public async Task<OperationStart> BeginRuntimeOperationAsync(ControlActor actor, InstallationScope scope, string key, ControlOperation op, CancellationToken ct)
    {
        if (actor.Audience != PanelAudience.Customer || op.Kind is not (ControlOperationKind.SaveSetting or ControlOperationKind.SendNotice)) throw new UnauthorizedAccessException();
        await using var c = await OpenAsync(ct); await using var t = (SqlTransaction)await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await RequireCurrent(c, t, actor, ControlAuthorization.PermissionFor(op.Kind), scope, ct);
        if (!await Entitlement(c, t, scope, op.Kind == ControlOperationKind.SendNotice ? "AUTO-011" : op.FeatureId!, DateTimeOffset.UtcNow, ct)) throw new UnauthorizedAccessException("entitlement-changed");
        var old = await Existing(c, t, actor, scope, key, op, ct);
        if (old is not null) { await t.CommitAsync(ct); return new OperationStart(false, old); }
        var receipt = new OperationReceipt(Guid.NewGuid(), ControlOperationState.Pending, "accepted-pending-runtime", true, scope.CustomerId, scope.InstallationId);
        await InsertOperation(c, t, actor, scope, key, op, receipt, ct); await t.CommitAsync(ct); return new OperationStart(true, receipt);
    }
    public async Task CompleteRuntimeOperationAsync(ControlActor actor, InstallationScope scope, OperationReceipt result, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct); await using var t = (SqlTransaction)await c.BeginTransactionAsync(ct);
        // Completion is allowed after session expiry/revocation: it records an already-authorized side effect, not a new effect.
        int changed = await Execute(c, t, """
            UPDATE control.Operation SET State=@state,ResultJson=@result,UpdatedAtUtc=SYSUTCDATETIME()
            WHERE OperationId=@id AND PrincipalId=@principal AND Audience='Customer' AND CustomerId=@customer
            AND InstallationId=@installation AND State='Pending';
            """, ct, ("@state", result.State.ToString()), ("@result", SerializeStoredReceipt(result)),
            ("@id", result.OperationId), ("@principal", actor.PrincipalId), ("@customer", scope.CustomerId), ("@installation", scope.InstallationId));
        if (changed != 1) throw new InvalidOperationException("operation-completion-conflict");
        await Audit(c, t, new ControlAudit(Guid.NewGuid(), actor.PrincipalId, PanelAudience.Customer, scope.CustomerId, scope.InstallationId,
            "runtime-complete", result.State.ToString(), result.OperationId, DateTimeOffset.UtcNow), ct);
        await t.CommitAsync(ct);
    }
    public async Task<OperationReceipt> ExecuteOwnerOperationAsync(ControlActor actor, string key, ControlOperation op, CancellationToken ct)
    {
        if (actor.Audience != PanelAudience.Central || op.Kind is ControlOperationKind.SaveSetting or ControlOperationKind.SendNotice) throw new UnauthorizedAccessException();
        await using var c = await OpenAsync(ct); await using var t = (SqlTransaction)await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await RequireCurrent(c, t, actor, ControlAuthorization.PermissionFor(op.Kind), null, ct);
        var old = await Existing(c, t, actor, null, key, op, ct);
        if (old is not null) { await t.CommitAsync(ct); return old; }
        var receipt = new OperationReceipt(Guid.NewGuid(), ControlOperationState.Pending, "accepted", true);
        await InsertOperation(c, t, actor, null, key, op, receipt, ct);
        string? oneTimeKey = null;
        switch (op.Kind)
        {
            case ControlOperationKind.CreateCustomer:
                int customer = Convert.ToInt32(await Scalar(c, t, "INSERT INTO filter.Customer(DisplayName) OUTPUT INSERTED.CustomerId VALUES(@name);", ct, ("@name", op.DisplayName)));
                receipt = receipt with { CustomerId = customer }; break;
            case ControlOperationKind.RegisterInstallation:
                Guid installation = Guid.NewGuid();
                await Execute(c, t, """
                    INSERT INTO control.Installation(InstallationId,CustomerId,DisplayName)
                    SELECT @id,CustomerId,@name FROM filter.Customer WHERE CustomerId=@customer AND Status='Active';
                    IF @@ROWCOUNT <> 1 THROW 51011, 'Customer not active.', 1;
                    INSERT INTO platform.DuckSoupInstallationBinding(InstallationId,CustomerId,ContractKey) VALUES(@id,@customer,'ducksoup-proxy-v1');
                    """, ct, ("@id", installation), ("@customer", op.CustomerId), ("@name", op.DisplayName));
                receipt = receipt with { CustomerId = op.CustomerId, InstallationId = installation }; break;
            case ControlOperationKind.IssueLicense:
                if (Convert.ToInt32(await Scalar(c, t, "SELECT COUNT(*) FROM control.Installation i JOIN filter.Customer c ON c.CustomerId=i.CustomerId WHERE i.CustomerId=@customer AND i.InstallationId=@installation AND i.Status='Active' AND c.Status='Active'", ct,
                    ("@customer", op.CustomerId), ("@installation", op.InstallationId))) != 1) throw new UnauthorizedAccessException("invalid-license-tenant");
                oneTimeKey = "KF-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                int license = Convert.ToInt32(await Scalar(c, t, "INSERT INTO filter.LicenseRef(CustomerId,LicenseKeyHash,Status,ExpiresAtUtc) OUTPUT INSERTED.LicenseId VALUES(@customer,@hash,'Active',@expires)", ct,
                    ("@customer", op.CustomerId), ("@hash", Hash(oneTimeKey)), ("@expires", op.ExpiresAtUtc!.Value.UtcDateTime)));
                await Execute(c, t, "INSERT INTO control.LicenseBinding(LicenseId,CustomerId,InstallationId,IssuedBy) VALUES(@id,@customer,@installation,@principal)", ct,
                    ("@id", license), ("@customer", op.CustomerId), ("@installation", op.InstallationId), ("@principal", actor.PrincipalId));
                foreach (string feature in op.Entitlements!.Order(StringComparer.Ordinal))
                    await Execute(c, t, "INSERT INTO control.LicenseEntitlement(LicenseId,FeatureId) VALUES(@id,@feature)", ct, ("@id", license), ("@feature", feature));
                receipt = receipt with { LicenseId = license, CustomerId = op.CustomerId, InstallationId = op.InstallationId }; break;
            case ControlOperationKind.RevokeLicense:
                int changed = await Execute(c, t, "UPDATE filter.LicenseRef SET Status='Revoked' WHERE LicenseId=@id;", ct, ("@id", op.LicenseId));
                if (changed != 1) throw new InvalidOperationException("license-not-found");
                await Execute(c, t, "UPDATE control.LicenseBinding SET RevokedAtUtc=SYSUTCDATETIME() WHERE LicenseId=@id", ct, ("@id", op.LicenseId));
                receipt = receipt with { LicenseId = op.LicenseId }; break;
            default: throw new UnauthorizedAccessException();
        }
        receipt = receipt with { State = ControlOperationState.Succeeded, Code = "committed" };
        // Persist only redacted receipt. A retry returns metadata, never re-issues or replays the secret key.
        await Execute(c, t, "UPDATE control.Operation SET State=@state,ResultJson=@result,UpdatedAtUtc=SYSUTCDATETIME() WHERE OperationId=@id", ct,
            ("@state", receipt.State.ToString()), ("@result", SerializeStoredReceipt(receipt)), ("@id", receipt.OperationId));
        await Audit(c, t, new ControlAudit(Guid.NewGuid(), actor.PrincipalId, PanelAudience.Central, receipt.CustomerId, receipt.InstallationId,
            op.Kind.ToString(), "committed", receipt.OperationId, DateTimeOffset.UtcNow), ct);
        await t.CommitAsync(ct);
        return receipt with { OneTimeLicenseKey = oneTimeKey };
    }

    /// <summary>Offline trusted provisioning; not exposed as a web route. DB principal must be restricted.</summary>
    public async Task ProvisionOperatorAsync(OperatorCredential credential, IReadOnlyList<OperatorGrant> grants, CancellationToken ct)
    {
        await using var c = await OpenAsync(ct); await using var t = (SqlTransaction)await c.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await Execute(c, t, "INSERT INTO control.Operator(PrincipalId,Login,NormalizedLogin,PasswordSalt,PasswordHash,PasswordIterations,Enabled,SecurityVersion) VALUES(@id,@login,@normalized,@salt,@hash,@iterations,@enabled,@version)", ct,
            ("@id", credential.PrincipalId), ("@login", credential.Login), ("@normalized", credential.Login.ToUpperInvariant()), ("@salt", credential.Salt),
            ("@hash", credential.PasswordHash), ("@iterations", credential.Iterations), ("@enabled", credential.Enabled), ("@version", credential.SecurityVersion));
        foreach (var grant in grants)
            await Execute(c, t, "INSERT INTO control.OperatorGrant(PrincipalId,Role,CustomerId,InstallationId) VALUES(@principal,@role,@customer,@installation)", ct,
                ("@principal", credential.PrincipalId), ("@role", grant.Role.ToString()), ("@customer", grant.CustomerId), ("@installation", grant.InstallationId));
        await Audit(c, t, new ControlAudit(Guid.NewGuid(), credential.PrincipalId, PanelAudience.Central, null, null, "offline-provision-operator", "committed", null, DateTimeOffset.UtcNow), ct);
        await t.CommitAsync(ct);
    }
}
