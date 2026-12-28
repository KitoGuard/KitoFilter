using System.Security.Cryptography;
using System.Text;
using Platform.Contracts;

namespace Platform.ControlPlane;

public sealed class ControlException(int statusCode, string code) : Exception(code)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}

public static class ControlSecrets
{
    public const int PasswordIterations = 210000;
    public static string NormalizeLogin(string login)
    {
        if (string.IsNullOrWhiteSpace(login) || login.Length > 128 || login.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '.' and not '@' and not '_' and not '-'))
            throw new ControlException(400, "invalid-login");
        return login.ToUpperInvariant();
    }
    public static (byte[] Salt, byte[] Hash) HashPassword(string password)
    {
        if (password.Length is < 12 or > 200) throw new ControlException(400, "password-length");
        byte[] salt = RandomNumberGenerator.GetBytes(32);
        return (salt, Rfc2898DeriveBytes.Pbkdf2(password, salt, PasswordIterations, HashAlgorithmName.SHA512, 64));
    }
    public static bool VerifyPassword(string password, OperatorCredential? credential)
    {
        if (password.Length > 200) return false;
        int iterations = credential?.Iterations ?? PasswordIterations;
        if (iterations is < 100000 or > 1000000) return false;
        byte[] salt = credential?.Salt ?? new byte[32];
        byte[] expected = credential?.PasswordHash ?? new byte[64];
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA512, 64);
        return CryptographicOperations.FixedTimeEquals(actual, expected) && credential is { Enabled: true };
    }
    public static string NewToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    public static string HashToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    public static bool ValidToken(string? token) => token is { Length: 43 } && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}

/// <summary>Bounded per-process budget. Production edges additionally need a shared abuse budget.</summary>
public sealed class RequestBudget(TimeProvider? clock = null, int maxKeys = 4096)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly object _gate = new();
    private readonly Dictionary<string, (DateTimeOffset Start, int Count)> _entries = new(StringComparer.Ordinal);
    public bool TryConsume(string key, int limit, TimeSpan window)
    {
        lock (_gate)
        {
            var now = _clock.GetUtcNow();
            if (_entries.TryGetValue(key, out var old) && now - old.Start < window)
            {
                if (old.Count >= limit) return false;
                _entries[key] = (old.Start, old.Count + 1); return true;
            }
            if (_entries.Count >= maxKeys)
            {
                foreach (var expired in _entries.Where(e => now - e.Value.Start >= window).Select(e => e.Key).ToArray()) _entries.Remove(expired);
                if (_entries.Count >= maxKeys) return false; // saturation fails closed, never unbounded allocation
            }
            _entries[key] = (now, 1); return true;
        }
    }
}

public sealed class ControlAuthentication(IControlStore store, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly RequestBudget _budget = new(clock);
    public async Task<SessionToken> LoginAsync(string login, string password, PanelAudience audience, string remoteAddress, CancellationToken ct)
    {
        if (!Enum.IsDefined(audience) || password is null) throw new ControlException(400, "invalid-login-request");
        string normalized = ControlSecrets.NormalizeLogin(login);
        if (!_budget.TryConsume(ControlSecrets.HashToken(remoteAddress), 12, TimeSpan.FromMinutes(5))) throw new ControlException(429, "login-rate-limit");
        var credential = await store.FindOperatorAsync(normalized, ct);
        if (!ControlSecrets.VerifyPassword(password, credential))
        {
            await store.AppendAuditAsync(new ControlAudit(Guid.NewGuid(), credential?.PrincipalId, audience, null, null, "login", "denied", null, _clock.GetUtcNow()), ct);
            throw new ControlException(401, "invalid-credentials");
        }
        string token = ControlSecrets.NewToken();
        DateTimeOffset expiry = _clock.GetUtcNow().AddMinutes(30);
        var session = new ControlSession(Guid.NewGuid(), credential!.PrincipalId, audience, ControlSecrets.HashToken(token), credential.SecurityVersion, expiry);
        await store.StoreSessionAsync(session, ct);
        var actor = await store.ResolveSessionAsync(session.TokenHash, audience, _clock.GetUtcNow(), ct);
        bool audienceGrant = actor is not null && actor.Grants.Any(g => audience == PanelAudience.Customer
            ? g.Role is PanelRole.CustomerAdmin or PanelRole.CustomerOperator or PanelRole.CustomerViewer && g.CustomerId > 0
            : g.Role is PanelRole.CentralOwner or PanelRole.CentralViewer or PanelRole.CentralSupport or PanelRole.LicenseManager && g.CustomerId is null);
        if (!audienceGrant) { await store.RevokeSessionAsync(session.SessionId, ct); throw new ControlException(403, "wrong-panel-membership"); }
        await store.AppendAuditAsync(new ControlAudit(Guid.NewGuid(), actor!.PrincipalId, audience, null, null, "login", "succeeded", null, _clock.GetUtcNow()), ct);
        return new SessionToken(token, expiry, actor.Login, audience);
    }
    public async Task ApproveSensitiveAsync(ControlActor actor, string password, CancellationToken ct)
    {
        if (!_budget.TryConsume("step-up:" + actor.PrincipalId, 5, TimeSpan.FromMinutes(5))) throw new ControlException(429, "step-up-rate-limit");
        var credential = await store.FindOperatorAsync(ControlSecrets.NormalizeLogin(actor.Login), ct);
        if (credential?.PrincipalId != actor.PrincipalId || !ControlSecrets.VerifyPassword(password, credential))
        {
            await store.AppendAuditAsync(new ControlAudit(Guid.NewGuid(), actor.PrincipalId, actor.Audience, null, null, "sensitive-step-up", "denied", null, _clock.GetUtcNow()), ct);
            throw new ControlException(401, "invalid-credentials");
        }
        await store.ElevateSessionAsync(actor.SessionId, _clock.GetUtcNow().AddMinutes(5), ct);
        await store.AppendAuditAsync(new ControlAudit(Guid.NewGuid(), actor.PrincipalId, actor.Audience, null, null, "sensitive-step-up", "approved", null, _clock.GetUtcNow()), ct);
    }

    public async Task<ControlActor> AuthenticateAsync(string? token, PanelAudience audience, CancellationToken ct)
    {
        if (!Enum.IsDefined(audience) || !ControlSecrets.ValidToken(token)) throw new ControlException(401, "invalid-session");
        return await store.ResolveSessionAsync(ControlSecrets.HashToken(token!), audience, _clock.GetUtcNow(), ct)
            ?? throw new ControlException(401, "invalid-session");
    }
}
