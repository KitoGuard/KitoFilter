namespace Platform.Modules.ChatFloodModule;

/// <summary>Server-owned limits. Current windows keep their original expiry when the policy changes.</summary>
public sealed record ChatFloodPolicy(bool Enabled, int WindowSeconds, int MaxMessages, int MaxGlobalMessages,
    int MaxMessageCharacters, int DisconnectAfterViolations)
{
    public static ChatFloodPolicy Default { get; } = new(true, 10, 8, 2, 512, 20);
    public bool IsValid => WindowSeconds is >= 1 and <= 60 && MaxMessages is >= 1 and <= 100
        && MaxGlobalMessages is >= 0 and <= 20 && MaxMessageCharacters is >= 1 and <= 512
        && DisconnectAfterViolations is >= 1 and <= 100;
}

public enum ChatFloodDecision { Allow, BlockTotal, BlockGlobal, DisconnectTotal, DisconnectGlobal, CapacityExceeded, InvalidSession }
public readonly record struct ChatFloodOutcome(ChatFloodDecision Decision, bool EmitAudit)
{
    public bool Allowed => Decision == ChatFloodDecision.Allow;
    public bool Disconnect => Decision is ChatFloodDecision.DisconnectTotal or ChatFloodDecision.DisconnectGlobal;
}
public sealed record ChatFloodCounters(int TrackedSessions, long Allowed, long Blocked, long DisconnectDecisions, long CapacityRejected);

/// <summary>
/// Bounded process-local session limiter: no chat text, IP, SQL, timers or unbounded queues on the packet path.
/// A single short lock protects lookup and counters. Sweeps run only on new-session admission and at a bounded cadence.
/// Session GUIDs are trusted host identities, not client chat indexes. This is NOT an account/IP-wide mute/ban.
/// </summary>
public sealed class ChatFloodLimiter
{
    private sealed class Entry(long now, int duration)
    {
        public long WindowStart = now;
        public int WindowSeconds = duration;
        public long LastAllowed = now;
        public int TotalAttempts;
        public int GlobalAttempts;
        public int Violations;
        public bool WindowReported;
        public bool DisconnectReported;
    }
    private readonly object _gate = new();
    private readonly Dictionary<Guid, Entry> _entries = new();
    private readonly List<Guid> _expired = new();
    private readonly TimeProvider _clock;
    private readonly int _capacity;
    private readonly TimeSpan _idle;
    private ChatFloodPolicy _policy;
    private long _lastTimestamp;
    private long _lastSweep;
    private long _lastCapacityReport;
    private bool _capacityReported;
    private long _allowed, _blocked, _disconnects, _capacityRejected;

    public ChatFloodLimiter(TimeProvider? clock = null, int capacity = 4096, int idleSeconds = 300)
    {
        if (capacity is < 1 or > 32768) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (idleSeconds is < 61 or > 3600) throw new ArgumentOutOfRangeException(nameof(idleSeconds));
        _clock = clock ?? TimeProvider.System; _capacity = capacity; _idle = TimeSpan.FromSeconds(idleSeconds);
        _policy = ChatFloodPolicy.Default; _lastTimestamp = _lastSweep = _clock.GetTimestamp();
    }
    public ChatFloodPolicy Policy { get { lock (_gate) return _policy; } }
    public void ApplyPolicy(ChatFloodPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        if (!policy.IsValid) throw new ArgumentException("Invalid bounded chat policy.", nameof(policy));
        lock (_gate) _policy = policy; // Never clear counters/windows on a configuration change.
    }
    public ChatFloodOutcome Evaluate(Guid sessionId, bool global)
    {
        if (sessionId == Guid.Empty) return new(ChatFloodDecision.InvalidSession, false);
        lock (_gate)
        {
            if (!_policy.Enabled) { _allowed++; return new(ChatFloodDecision.Allow, false); }
            long now = Math.Max(_lastTimestamp, _clock.GetTimestamp()); _lastTimestamp = now;
            if (!_entries.TryGetValue(sessionId, out Entry? entry))
            {
                if (_clock.GetElapsedTime(_lastSweep, now) >= TimeSpan.FromSeconds(10)) Sweep(now);
                if (_entries.Count >= _capacity)
                {
                    _blocked++; _capacityRejected++;
                    bool report = !_capacityReported || _clock.GetElapsedTime(_lastCapacityReport, now) >= TimeSpan.FromSeconds(_policy.WindowSeconds);
                    if (report) { _capacityReported = true; _lastCapacityReport = now; }
                    return new(ChatFloodDecision.CapacityExceeded, report);
                }
                entry = new Entry(now, _policy.WindowSeconds); _entries.Add(sessionId, entry);
            }
            if (_clock.GetElapsedTime(entry.WindowStart, now) >= TimeSpan.FromSeconds(entry.WindowSeconds))
            {
                entry.WindowStart = now; entry.WindowSeconds = _policy.WindowSeconds;
                entry.TotalAttempts = entry.GlobalAttempts = 0; entry.WindowReported = false;
            }
            if (entry.TotalAttempts < int.MaxValue) entry.TotalAttempts++;
            if (global && entry.GlobalAttempts < int.MaxValue) entry.GlobalAttempts++;
            bool totalExceeded = entry.TotalAttempts > _policy.MaxMessages;
            bool globalExceeded = global && entry.GlobalAttempts > _policy.MaxGlobalMessages;
            if (!totalExceeded && !globalExceeded)
            {
                entry.LastAllowed = now; _allowed++; return new(ChatFloodDecision.Allow, false);
            }
            _blocked++;
            if (entry.Violations < int.MaxValue) entry.Violations++;
            bool disconnect = entry.Violations >= _policy.DisconnectAfterViolations;
            bool audit = !entry.WindowReported || (disconnect && !entry.DisconnectReported);
            entry.WindowReported = true;
            if (disconnect) { _disconnects++; entry.DisconnectReported = true; }
            return new(totalExceeded
                ? disconnect ? ChatFloodDecision.DisconnectTotal : ChatFloodDecision.BlockTotal
                : disconnect ? ChatFloodDecision.DisconnectGlobal : ChatFloodDecision.BlockGlobal, audit);
        }
    }
    private void Sweep(long now)
    {
        _lastSweep = now; _expired.Clear();
        foreach (var pair in _entries)
            if (_clock.GetElapsedTime(pair.Value.LastAllowed, now) >= _idle) _expired.Add(pair.Key);
        foreach (Guid id in _expired) _entries.Remove(id);
        _expired.Clear();
    }
    public void Forget(Guid sessionId) { lock (_gate) _entries.Remove(sessionId); }
    public ChatFloodCounters Inspect() { lock (_gate) return new(_entries.Count, _allowed, _blocked, _disconnects, _capacityRejected); }
    public void Clear() { lock (_gate) _entries.Clear(); }
}
