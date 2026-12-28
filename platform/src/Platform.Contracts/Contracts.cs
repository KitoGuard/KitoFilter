// Platform.Contracts — shared, versioned contracts for the four foundation repositories.
// Contract version: contracts-v1 (see README / Documentation/Architecture/PRODUCT_ARCHITECTURE.md when created).
// AGENT.md §11.6: language/style stays local per repo; contracts are the only shared surface.

using System.Text.RegularExpressions;

namespace Platform.Contracts;

/// <summary>Activation modes required by AGENT.md §10. A saved setting is NOT proof of runtime application.</summary>
public enum ActivationMode
{
    /// <summary>Acknowledged by the active runtime.</summary>
    IMMEDIATE = 0,
    /// <summary>Applied on the next relevant operation.</summary>
    NEXT_OPERATION = 1,
    /// <summary>Applied after teleport.</summary>
    NEXT_TELEPORT = 2,
    /// <summary>Applied on next login.</summary>
    NEXT_LOGIN = 3,
    /// <summary>Client restart required.</summary>
    CLIENT_RESTART = 4,
    /// <summary>Client binary/assets update required.</summary>
    CLIENT_UPDATE = 5,
    /// <summary>Filter restart required.</summary>
    FILTER_RESTART = 6,
    /// <summary>GameServer restart required.</summary>
    GAMESERVER_RESTART = 7,
    /// <summary>ShardManager restart required.</summary>
    SHARDMANAGER_RESTART = 8,
    /// <summary>Database migration required.</summary>
    DATABASE_MIGRATION = 9,
    /// <summary>External infrastructure change required.</summary>
    INFRASTRUCTURE_CHANGE = 10,
    /// <summary>Cannot currently be applied safely.</summary>
    UNSUPPORTED = 11,
}

/// <summary>Which component owns a feature/setting and consumes its runtime value.</summary>
public enum ComponentOwner : byte
{
    DuckSoupCore = 0,
    DuckSoupPlugin = 1,
    GameServerAddon = 2,
    ShardManagerAddon = 3,
    NativeClient = 4,
    Database = 5,
    ManagementPanel = 6,
    CentralAdminPanel = 7,
    Scheduler = 8,
}

/// <summary>Domain prefixes from AGENT.md §15.13. Stable, never reused.</summary>
public static class FeatureDomain
{
    public const string Security = "SEC";
    public const string Network = "NET";
    public const string Rules = "RULE";
    public const string Job = "JOB";
    public const string Social = "SOC";
    public const string Item = "ITEM";
    public const string Event = "EVT";
    public const string Player = "PLAYER";
    public const string Client = "CLIENT";
    public const string Admin = "ADMIN";
    public const string Auto = "AUTO";
    public const string Data = "DATA";
    public const string Diagnostics = "DIAG";

    /// <summary>All valid domain prefixes (single source of truth for validation).</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        Security, Network, Rules, Job, Social, Item, Event, Player, Client, Admin, Auto, Data, Diagnostics,
    };
}

/// <summary>Validates and builds stable feature IDs (format: PREFIX-NNN, at least 3 digits).</summary>
public static partial class FeatureId
{
    [GeneratedRegex(@"^(SEC|NET|RULE|JOB|SOC|ITEM|EVT|PLAYER|CLIENT|ADMIN|AUTO|DATA|DIAG)-\d{3,}$")]
    private static partial Regex PatternRegex();

    public static bool IsValid(string featureId) => !string.IsNullOrWhiteSpace(featureId) && PatternRegex().IsMatch(featureId);

    public static string Build(string domain, int number)
    {
        if (!FeatureDomain.All.Contains(domain, StringComparer.Ordinal))
            throw new ArgumentException($"Unknown domain prefix '{domain}'.", nameof(domain));
        if (number < 1)
            throw new ArgumentOutOfRangeException(nameof(number), "Feature numbers start at 1.");
        return $"{domain}-{number:D3}";
    }
}

/// <summary>
/// Declarative description of one configurable setting (AGENT.md §10):
/// saved value, effective value, pending state, required action, last apply result, timestamp.
/// </summary>
public sealed record SettingDescriptor
{
    public required string SettingKey { get; init; }
    public required string FeatureId { get; init; }
    public required string ValueType { get; init; }        // "bool"|"int"|"string"|"json"
    public required string DefaultValue { get; init; }
    public required ActivationMode ActivationMode { get; init; }
    public required ComponentOwner Owner { get; init; }
    public string? Description { get; init; }
    public int? MinLength { get; init; }
    public int? MaxLength { get; init; }
    public int? MinValue { get; init; }
    public int? MaxValue { get; init; }
}

/// <summary>Truthful runtime snapshot of one setting: never claim success because a SQL save succeeded.</summary>
public sealed record SettingSnapshot
{
    public required string SettingKey { get; init; }
    public string? SavedValue { get; init; }
    public string? EffectiveValue { get; init; }
    public ActivationMode PendingActivation { get; init; }
    public string? LastApplyResult { get; init; }          // null = never applied
    public DateTimeOffset? LastApplyAtUtc { get; init; }
    public long SavedRevision { get; init; }
    /// <summary>Last saved revision confirmed by the trusted persistence sink/read; 0 = unknown/unconfirmed.</summary>
    public long PersistedRevision { get; init; }
    public string? LastPersistenceResult { get; init; }
    public bool IsPersisted => SavedRevision > 0 && PersistedRevision == SavedRevision;

    public long EffectiveRevision { get; init; }
    public bool HasRuntimeAcknowledgement { get; init; }
    public bool IsEffective => HasRuntimeAcknowledgement && PendingActivation == ActivationMode.IMMEDIATE
        && SavedRevision == EffectiveRevision && string.Equals(SavedValue, EffectiveValue, StringComparison.Ordinal);
}

/// <summary>
/// Contract for authenticated, allowlisted server actions (AGENT.md §8/§12).
/// The client sends an action identifier + validated arguments; it NEVER sends SQL.
/// </summary>
public sealed record ActionContract
{
    /// <summary>Stable action identifier, e.g. "PLAYER-OPEN-EVENT-WINDOW", "ADMIN-GRANT-ITEM".</summary>
    public required string ActionId { get; init; }
    public required string FeatureId { get; init; }
    public int MinArgs { get; init; }
    public int MaxArgs { get; init; }
    /// <summary>True when the authoritative execution must happen in GameServer/ShardManager (not filter SQL).</summary>
    public bool RequiresGameServerAuthority { get; init; }
    /// <summary>True when execution is a parameterized, allowlisted SQL-backed operation (never arbitrary SQL).</summary>
    public bool IsSqlBacked { get; init; }
    public required ComponentOwner Executor { get; init; }
    public required ActivationMode ActivationMode { get; init; }
}

/// <summary>Lifecycle of an ActionRequest row (product Filter DB, Filter.ActionRequest).</summary>
public enum ActionRequestStatus : byte
{
    Pending = 0,
    Authorized = 1,
    Executing = 2,
    Succeeded = 3,
    Failed = 4,
    Rejected = 5,
    DeadLettered = 6,
}

/// <summary>Owner-side value/revision captured at save time; never a browser-authored acknowledgment.</summary>
public sealed record SettingChange(SettingDescriptor Descriptor, string? Value, long Revision);
