using Platform.Contracts;
using Serilog;

namespace Platform.DuckSoup;

/// <summary>
/// Settings resolution with the SettingSnapshot truth semantics from AGENT.md §10:
/// saved value, effective value, pending activation and last apply result are tracked
/// separately; IsEffective is only true when the saved value is actually in effect.
/// When a persistence Sink is configured every state change is written through to the
/// Filter DB (failures are logged, never hidden); without one the state stays volatile
/// and that fact is reported (blocker B-2 until a staging MSSQL exists).
/// </summary>
public sealed class SettingResolver
{
    private readonly Dictionary<string, SettingDescriptor> _descriptors = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _saved = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ActivationMode> _pending = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _lastApplyResult = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DateTimeOffset?> _lastApplyAt = new(StringComparer.Ordinal);

    /// <summary>Write-through target. Null/unavailable = volatile state (logged by FeatureModuleBase).</summary>
    public IPersistence? Sink { get; set; }

    public int Count => _descriptors.Count;

    public bool TryRegister(SettingDescriptor descriptor)
    {
        if (descriptor is null) return false;
        if (!FeatureId.IsValid(descriptor.FeatureId)) return false;
        if (!IsKnownValueType(descriptor.ValueType)) return false;

        string key = CompositeKey(descriptor.FeatureId, descriptor.SettingKey);
        if (_descriptors.ContainsKey(key)) return false;

        _descriptors[key] = descriptor;
        _saved[key] = descriptor.DefaultValue;
        _pending[key] = ActivationMode.IMMEDIATE;
        _lastApplyResult[key] = null;
        _lastApplyAt[key] = null;
        return true;
    }

    /// <summary>
    /// Saves a new value. A new save supersedes any pending activation and becomes
    /// effective immediately; deferring requires TryRequestActivation afterwards.
    /// </summary>
    public bool TrySetValue(string featureId, string settingKey, string? value)
    {
        SettingDescriptor? descriptor = FindDescriptor(featureId, settingKey);
        if (descriptor is null) return false;
        if (value is not null && !IsParseable(descriptor.ValueType, value)) return false;

        string key = CompositeKey(featureId, settingKey);
        _saved[key] = value;
        _pending[key] = ActivationMode.IMMEDIATE;
        NotifyPersistence(featureId, settingKey);
        return true;
    }

    /// <summary>Defers activation of the current saved value until the given activation point.</summary>
    public bool TryRequestActivation(string featureId, string settingKey, ActivationMode mode, out string? error)
    {
        error = null;
        if (mode == ActivationMode.IMMEDIATE)
        {
            error = "Use TrySetValue for immediate activation.";
            return false;
        }

        if (FindDescriptor(featureId, settingKey) is null)
        {
            error = "Unknown setting.";
            return false;
        }

        _pending[CompositeKey(featureId, settingKey)] = mode;
        NotifyPersistence(featureId, settingKey);
        return true;
    }

    /// <summary>Records that the effective state now matches the saved state (apply performed by the owner).</summary>
    public bool TryMarkApplied(string featureId, string settingKey, string applyResult)
    {
        if (FindDescriptor(featureId, settingKey) is null) return false;

        string key = CompositeKey(featureId, settingKey);
        _pending[key] = ActivationMode.IMMEDIATE;
        _lastApplyResult[key] = applyResult;
        _lastApplyAt[key] = DateTimeOffset.UtcNow;
        NotifyPersistence(featureId, settingKey);
        return true;
    }

    public SettingSnapshot? Resolve(string featureId, string settingKey)
    {
        if (FindDescriptor(featureId, settingKey) is null) return null;

        string key = CompositeKey(featureId, settingKey);
        ActivationMode pending = _pending[key];
        string? saved = _saved[key];

        return new SettingSnapshot
        {
            SettingKey = settingKey,
            SavedValue = saved,
            EffectiveValue = pending == ActivationMode.IMMEDIATE ? saved : null,
            PendingActivation = pending,
            LastApplyResult = _lastApplyResult[key],
            LastApplyAtUtc = _lastApplyAt[key],
        };
    }

    public IReadOnlyList<SettingSnapshot> ResolveFeature(string featureId)
    {
        var result = new List<SettingSnapshot>();
        foreach (SettingDescriptor descriptor in _descriptors.Values.Where(d => d.FeatureId.Equals(featureId, StringComparison.Ordinal)))
        {
            SettingSnapshot? snapshot = Resolve(featureId, descriptor.SettingKey);
            if (snapshot is not null) result.Add(snapshot);
        }

        return result;
    }

    private readonly List<Task> _inFlightSaves = new();

    /// <summary>Awaits all in-flight write-through saves (test/tooling drain; runtime never blocks).</summary>
    internal Task WhenSavesCompleteAsync()
    {
        Task[] tasks;
        lock (_inFlightSaves)
        {
            tasks = _inFlightSaves.Where(t => !t.IsCompleted).ToArray();
        }

        return Task.WhenAll(tasks);
    }

    private void NotifyPersistence(string featureId, string settingKey)
    {
        IPersistence? sink = Sink;
        if (sink is null || !sink.IsAvailable) return;

        SettingDescriptor? descriptor = FindDescriptor(featureId, settingKey);
        SettingSnapshot? snapshot = Resolve(featureId, settingKey);
        if (descriptor is null || snapshot is null) return;

        Task save = Task.Run(async () =>
        {
            try
            {
                PersistenceOutcome outcome = await sink.SaveSettingSnapshotAsync(descriptor, snapshot, "Global", string.Empty, CancellationToken.None);
                if (!outcome.Succeeded && !outcome.Skipped)
                    Log.Warning("[persistence] setting {0}/{1} save failed: {2}", featureId, settingKey, outcome.Error);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "[persistence] setting {0}/{1} save threw", featureId, settingKey);
            }
        });

        lock (_inFlightSaves)
        {
            _inFlightSaves.Add(save);
            if (_inFlightSaves.Count > 256) _inFlightSaves.RemoveAll(t => t.IsCompleted);
        }
    }

    private SettingDescriptor? FindDescriptor(string featureId, string settingKey)
    {
        return _descriptors.TryGetValue(CompositeKey(featureId, settingKey), out SettingDescriptor? descriptor) ? descriptor : null;
    }

    private static string CompositeKey(string featureId, string settingKey)
    {
        return featureId + "/" + settingKey;
    }

    private static bool IsKnownValueType(string valueType)
    {
        return valueType is "bool" or "int" or "string" or "json";
    }

    private static bool IsParseable(string valueType, string value)
    {
        return valueType switch
        {
            "bool" => bool.TryParse(value, out _),
            "int" => int.TryParse(value, out _),
            _ => value.Length > 0,
        };
    }
}
