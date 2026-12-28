using Platform.Contracts;

namespace Platform.DuckSoup;

/// <summary>
/// In-memory feature registration for a DuckSoup feature module.
/// Persistence into filter.FeatureDefinition/FeatureRuntimeState is blocked (B-2: no MSSQL
/// here) and intentionally NOT simulated; registration is volatile and logged by callers.
/// </summary>
public sealed class FeatureRegistry
{
    private readonly object _gate = new();
    private readonly Dictionary<string, FeatureRegistration> _features = new(StringComparer.Ordinal);

    public int Count { get { lock (_gate) return _features.Count; } }

    public bool TryRegister(string featureId, string displayName, ActivationMode defaultActivation)
    {
        if (!FeatureId.IsValid(featureId)) return false;
        lock (_gate) return _features.TryAdd(featureId, new FeatureRegistration(featureId, displayName, defaultActivation, DateTimeOffset.UtcNow));
    }

    public FeatureRegistration? Find(string featureId)
    {
        lock (_gate) return _features.TryGetValue(featureId, out FeatureRegistration? registration) ? registration : null;
    }

    public IReadOnlyCollection<FeatureRegistration> All { get { lock (_gate) return _features.Values.ToArray(); } }
}

public sealed record FeatureRegistration(
    string FeatureId,
    string DisplayName,
    ActivationMode DefaultActivation,
    DateTimeOffset RegisteredAtUtc);
