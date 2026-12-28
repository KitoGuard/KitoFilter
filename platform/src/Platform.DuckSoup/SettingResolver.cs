using System.Globalization;
using System.Text.Json;
using Platform.Contracts;
using Serilog;

namespace Platform.DuckSoup;

/// <summary>
/// Saved values and owner-acknowledged effective values are independent. Registration/save
/// alone never activates a value. Revisions prevent a late acknowledgment from applying a
/// superseded save. Persistence remains optional/explicit, with ordered writes and drain.
/// </summary>
public sealed class SettingResolver
{
    private sealed class Entry(SettingDescriptor descriptor)
    {
        public SettingDescriptor Descriptor { get; } = descriptor;
        public string? Saved { get; set; } = descriptor.DefaultValue;
        public string? Effective { get; set; }
        public long SavedRevision { get; set; } = 1;
        public long PersistedRevision { get; set; }
        public string? PersistenceResult { get; set; }
        public long EffectiveRevision { get; set; }
        public bool Acknowledged { get; set; }
        public ActivationMode Pending { get; set; } = descriptor.ActivationMode;
        public string? Result { get; set; }
        public DateTimeOffset? AppliedAt { get; set; }
    }

    private readonly object _gate = new();
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private Task _saveTail = Task.CompletedTask;
    public IPersistence? Sink { get; set; }
    /// <summary>Trusted runtime owners may subscribe. Never expose an acknowledgment endpoint to clients.</summary>
    public event Action<SettingChange>? ValueSaved;
    public int Count { get { lock (_gate) return _entries.Count; } }

    public bool TryRegister(SettingDescriptor descriptor)
    {
        if (descriptor is null || !FeatureId.IsValid(descriptor.FeatureId) || !IsValidKey(descriptor.SettingKey)
            || !Enum.IsDefined(descriptor.ActivationMode) || !Enum.IsDefined(descriptor.Owner)
            || !IsKnownType(descriptor.ValueType) || !ValidateValue(descriptor, descriptor.DefaultValue)) return false;
        if (descriptor.MinLength < 0 || descriptor.MaxLength < descriptor.MinLength || descriptor.MaxValue < descriptor.MinValue) return false;
        lock (_gate) return _entries.TryAdd(Key(descriptor.FeatureId, descriptor.SettingKey), new Entry(descriptor));
    }

    /// <summary>Memory save acceptance, not a durable DB save or proof of runtime activation.</summary>
    public bool TrySetValue(string featureId, string settingKey, string? value)
        => TrySaveValue(featureId, settingKey, value, null, out _);

    public bool TrySaveValue(string featureId, string settingKey, string? value, long? expectedRevision, out string? error)
    {
        error = null;
        SettingChange change;
        lock (_gate)
        {
            if (!_entries.TryGetValue(Key(featureId, settingKey), out var entry)) { error = "Unknown setting."; return false; }
            if (expectedRevision is not null && expectedRevision != entry.SavedRevision) { error = "Revision conflict."; return false; }
            if (!ValidateValue(entry.Descriptor, value)) { error = "Value violates the setting contract."; return false; }
            entry.Saved = value;
            entry.SavedRevision = checked(entry.SavedRevision + 1);
            entry.PersistenceResult = "awaiting-persistence-confirmation";
            entry.Pending = entry.Descriptor.ActivationMode;
            change = new SettingChange(entry.Descriptor, value, entry.SavedRevision);
            QueueSave(entry);
        }
        // Owners acknowledge the captured revision, so concurrent saves cannot apply the wrong one.
        ValueSaved?.Invoke(change);
        return true;
    }

    public bool TryRequestActivation(string featureId, string settingKey, ActivationMode mode, out string? error)
    {
        error = null;
        if (!Enum.IsDefined(mode) || mode is ActivationMode.IMMEDIATE or ActivationMode.UNSUPPORTED)
        { error = "A supported deferred activation boundary is required."; return false; }
        lock (_gate)
        {
            if (!_entries.TryGetValue(Key(featureId, settingKey), out var entry)) { error = "Unknown setting."; return false; }
            if (entry.Descriptor.ActivationMode != ActivationMode.IMMEDIATE && mode != entry.Descriptor.ActivationMode)
            { error = "Cannot bypass the owner's required activation boundary."; return false; }
            entry.Pending = mode;
            QueueSave(entry);
            return true;
        }
    }

    public bool TryAcknowledge(string featureId, string settingKey, long revision, string? effectiveValue,
        ComponentOwner owner, ActivationMode boundary, string result, out string? error)
    {
        error = null;
        lock (_gate)
        {
            if (!_entries.TryGetValue(Key(featureId, settingKey), out var entry)) { error = "Unknown setting."; return false; }
            if (owner != entry.Descriptor.Owner) { error = "Wrong runtime owner."; return false; }
            if (revision != entry.SavedRevision || !string.Equals(effectiveValue, entry.Saved, StringComparison.Ordinal))
            { error = "Stale or mismatched runtime acknowledgment."; return false; }
            if (boundary == ActivationMode.UNSUPPORTED || boundary != entry.Pending)
            { error = "Required activation boundary has not occurred."; return false; }
            if (string.IsNullOrWhiteSpace(result) || result.Length > 64) { error = "A bounded apply result is required."; return false; }
            entry.Effective = effectiveValue;
            entry.EffectiveRevision = revision;
            entry.Acknowledged = true;
            entry.Pending = ActivationMode.IMMEDIATE;
            entry.Result = result;
            entry.AppliedAt = DateTimeOffset.UtcNow;
            QueueSave(entry);
            return true;
        }
    }

    public bool TryRecordApplyFailure(string featureId, string settingKey, long revision, ComponentOwner owner, string result)
    {
        lock (_gate)
        {
            if (!_entries.TryGetValue(Key(featureId, settingKey), out var entry) || revision != entry.SavedRevision
                || owner != entry.Descriptor.Owner || string.IsNullOrWhiteSpace(result) || result.Length > 64) return false;
            entry.Result = result;
            entry.AppliedAt = DateTimeOffset.UtcNow;
            QueueSave(entry);
            return true;
        }
    }

    /// <summary>Startup only, before owner activation. Does not trust previous-process effective/ack state.</summary>
    public bool RestoreSavedSnapshot(string featureId, SettingSnapshot snapshot)
    {
        lock (_gate)
        {
            if (!_entries.TryGetValue(Key(featureId, snapshot.SettingKey), out var entry) || !ValidateValue(entry.Descriptor, snapshot.SavedValue)
                || snapshot.SavedRevision < 0) return false;
            entry.Saved = snapshot.SavedValue;
            entry.SavedRevision = Math.Max(1, snapshot.SavedRevision);
            entry.PersistedRevision = snapshot.SavedRevision; entry.PersistenceResult = "loaded-from-persistence";
            entry.Effective = null; entry.EffectiveRevision = 0; entry.Acknowledged = false;
            entry.Pending = entry.Descriptor.ActivationMode; entry.Result = null; entry.AppliedAt = null;
            return true;
        }
    }

    public SettingDescriptor? FindDescriptor(string featureId, string settingKey)
    { lock (_gate) return _entries.TryGetValue(Key(featureId, settingKey), out var entry) ? entry.Descriptor : null; }

    public SettingSnapshot? Resolve(string featureId, string settingKey)
    { lock (_gate) return _entries.TryGetValue(Key(featureId, settingKey), out var entry) ? Snapshot(entry) : null; }

    public IReadOnlyList<SettingDescriptor> DescribeFeature(string featureId)
    { lock (_gate) return _entries.Values.Where(e => e.Descriptor.FeatureId == featureId).Select(e => e.Descriptor).ToArray(); }

    public IReadOnlyList<SettingSnapshot> ResolveFeature(string featureId)
    { lock (_gate) return _entries.Values.Where(e => e.Descriptor.FeatureId == featureId).Select(Snapshot).ToArray(); }

    private static SettingSnapshot Snapshot(Entry e) => new()
    {
        SettingKey = e.Descriptor.SettingKey, SavedValue = e.Saved, EffectiveValue = e.Effective,
        SavedRevision = e.SavedRevision, PersistedRevision = e.PersistedRevision, LastPersistenceResult = e.PersistenceResult,
        EffectiveRevision = e.EffectiveRevision, HasRuntimeAcknowledgement = e.Acknowledged,
        PendingActivation = e.Pending, LastApplyResult = e.Result, LastApplyAtUtc = e.AppliedAt,
    };

    internal void RecordPersistenceOutcome(string featureId, string key, long revision, PersistenceOutcome outcome)
    {
        lock (_gate)
        {
            if (!_entries.TryGetValue(Key(featureId, key), out var entry) || revision < 1 || revision > entry.SavedRevision) return;
            if (outcome.Succeeded) entry.PersistedRevision = Math.Max(entry.PersistedRevision, revision);
            if (revision == entry.SavedRevision)
                entry.PersistenceResult = outcome.Succeeded ? "saved-revision-confirmed" : outcome.Skipped ? "persistence-skipped" : "persistence-not-confirmed";
        }
    }

    internal Task WhenSavesCompleteAsync() { lock (_gate) return _saveTail; }

    private void QueueSave(Entry e)
    {
        var sink = Sink;
        if (sink is null || !sink.IsAvailable) return;
        SettingSnapshot snapshot = Snapshot(e);
        Task previous = _saveTail;
        _saveTail = Task.Run(async () =>
        {
            await previous;
            try
            {
                var outcome = await sink.SaveSettingSnapshotAsync(e.Descriptor, snapshot, "Global", string.Empty, CancellationToken.None);
                RecordPersistenceOutcome(e.Descriptor.FeatureId, e.Descriptor.SettingKey, snapshot.SavedRevision, outcome);
                if (!outcome.Succeeded && !outcome.Skipped) Log.Warning("[persistence] setting {0}/{1} save failed", e.Descriptor.FeatureId, e.Descriptor.SettingKey);
            }
            catch (Exception ex)
            {
                RecordPersistenceOutcome(e.Descriptor.FeatureId, e.Descriptor.SettingKey, snapshot.SavedRevision, PersistenceOutcome.Fail("save-not-confirmed"));
                Log.Warning("[persistence] setting save failed ({0})", ex.GetType().Name);
            }
        });
    }

    private static bool IsValidKey(string key) => !string.IsNullOrWhiteSpace(key) && key.Length <= 128
        && !key.Contains('/') && !key.Any(char.IsControl);
    private static string Key(string feature, string key) => feature + "/" + key;
    private static bool IsKnownType(string type) => type is "bool" or "int" or "string" or "json";
    private static bool ValidateValue(SettingDescriptor d, string? value)
    {
        if (value is null) return d.ValueType is "string" or "json" && d.MinLength is null or 0;
        if (value.Length > (d.MaxLength ?? 4096) || value.Length < (d.MinLength ?? 0)) return false;
        switch (d.ValueType)
        {
            case "bool": return bool.TryParse(value, out _);
            case "int": return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
                && (d.MinValue is null || n >= d.MinValue) && (d.MaxValue is null || n <= d.MaxValue);
            case "json":
                try { using var document = JsonDocument.Parse(value, new JsonDocumentOptions { MaxDepth = 32 }); return true; }
                catch (JsonException) { return false; }
            case "string": return true;
            default: return false;
        }
    }
}
