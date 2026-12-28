using System.Globalization;
using API;
using API.Server;
using API.ServiceFactory;
using PacketLibrary.Handler;
using PacketLibrary.VSRO188.Agent.Client;
using PacketLibrary.VSRO188.Agent.Enums.Chat;
using Platform.Contracts;
using Platform.DuckSoup;
using Serilog;
using SilkroadSecurityAPI;
using SilkroadSecurityAPI.Message;

namespace Platform.Modules.ChatFloodModule;

/// <summary>
/// SEC-019 chat-edge slice. Existing vSRO 1.188 packet/lifecycle only: no native ABI change, SQL hot path,
/// fabricated chat ACK, client-declared identity, account ban, arbitrary packet endpoint or GameServer mutation.
/// </summary>
public sealed class ChatFloodModule : FeatureModuleBase
{
    public const string FeatureId = "SEC-019";
    private readonly object _runtimeGate = new();
    private readonly Dictionary<IPacketHandler, bool> _handlers = new();
    private readonly TimeProvider _clock;
    private IServerManager? _serverManager;
    private BoundedSecurityAudit? _audit;
    private volatile bool _settingsRestored;
    private int _attachedCount;
    private long _lastInvalidReport;
    private bool _invalidReported;

    public ChatFloodModule() : this(TimeProvider.System) { }
    public ChatFloodModule(TimeProvider clock, int trackedSessionCapacity = 4096)
    { _clock = clock ?? throw new ArgumentNullException(nameof(clock)); Limiter = new ChatFloodLimiter(clock, trackedSessionCapacity); }
    public ChatFloodLimiter Limiter { get; }
    public SecurityAuditCounters AuditCounters => _audit?.Inspect() ?? new(0, 0, 0, 0);
    public override string Name => "ChatFloodModule";
    public override string Version => "0.1.0-alpha1";
    public override string Author => "Silkroad Premium Filter Platform";
    public override ServerType ServerType => API.ServerType.AgentServer;
    public override bool ControlHostAvailable => !IsDisposed && _settingsRestored && Volatile.Read(ref _attachedCount) > 0;

    protected override void OnInitializeContract()
    {
        if (!FeatureRegistry.TryRegister(FeatureId, "Chat anti-flood (existing 0x7025; login/registration/events not implemented)", ActivationMode.IMMEDIATE))
            throw new InvalidOperationException("Duplicate/invalid chat feature contract.");
        Register("Enabled", "bool", "True", "Enable per-session chat rate policy; malformed requests are always rejected.");
        Register("WindowSeconds", "int", "10", "New-window duration; active windows keep their original expiry, never reset credits on save.", 1, 60);
        Register("MaxMessages", "int", "8", "Total chat attempts per session/window across ALL supported channels, including Global.", 1, 100);
        Register("MaxGlobalMessages", "int", "2", "Stricter Global attempts per window; 0 blocks Global. Does not exempt client-declared GM chat.", 0, 20);
        Register("MaxMessageCharacters", "int", "512", "Maximum UTF-16 message characters; never log message content.", 1, 512);
        Register("DisconnectAfterViolations", "int", "20", "Cumulative over-budget attempts before edge disconnect; not an account/IP-wide ban.", 1, 100);
        Settings.ValueSaved += OnValueSaved;
    }
    private void Register(string key, string type, string defaultValue, string description, int? min = null, int? max = null)
    {
        if (!Settings.TryRegister(new SettingDescriptor { FeatureId = FeatureId, SettingKey = key, ValueType = type,
            DefaultValue = defaultValue, Description = description, Owner = ComponentOwner.DuckSoupPlugin,
            ActivationMode = ActivationMode.IMMEDIATE, MinValue = min, MaxValue = max, MaxLength = 16 }))
            throw new InvalidOperationException("Invalid chat setting contract.");
    }
    protected override void OnSettingsRestored() => _settingsRestored = true;
    protected override void OnEnabled()
    {
        _audit = new BoundedSecurityAudit(Persistence);
        try
        {
            _serverManager = ServiceFactory.Load<IServerManager>(typeof(IServerManager));
            foreach (IFakeServer server in _serverManager.Servers)
                if (server.Service.ServerType == ServerType && server.Service.SecurityType == SecurityType.VSRO188) Attach(server.PacketHandler);
        }
        catch (Exception ex)
        { Log.Warning("[{0}] host services unavailable ({1}); settings remain unacknowledged", Name, ex.GetType().Name); }
        if (!ControlHostAvailable) Log.Warning("[{0}] no vSRO 1.188 Agent packet owner attached; NOT runtime-effective", Name);
    }
    protected override void OnServerStarted(IAsyncServer server)
    {
        if (server.Service.ServerType == ServerType && server.Service.SecurityType == SecurityType.VSRO188) Attach(server.PacketHandler);
    }
    private void Attach(IPacketHandler handler)
    {
        lock (_runtimeGate)
        {
            if (IsDisposed || !_settingsRestored || _handlers.ContainsKey(handler)) return;
            if (_handlers.Count >= 32) { Log.Warning("[{0}] bounded packet-owner capacity exceeded; owner not attached", Name); return; }
            bool originalWhitelist = handler._clientWhitelist.Contains(0x7025);
            handler.RegisterClientHandler<CLIENT_CHAT_REQUEST>(100, HandleChatAsync);
            _handlers.Add(handler, originalWhitelist); Volatile.Write(ref _attachedCount, _handlers.Count);
            ApplyPolicyLocked();
        }
    }
    private void OnValueSaved(SettingChange change)
    {
        if (change.Descriptor.FeatureId != FeatureId) return;
        lock (_runtimeGate) { if (ControlHostAvailable) ApplyPolicyLocked(); }
    }
    private void ApplyPolicyLocked()
    {
        var states = Settings.ResolveFeature(FeatureId);
        string Value(string key) => states.Single(s => s.SettingKey == key).SavedValue!;
        int Number(string key) => int.Parse(Value(key), CultureInfo.InvariantCulture);
        var policy = new ChatFloodPolicy(bool.Parse(Value("Enabled")), Number("WindowSeconds"), Number("MaxMessages"),
            Number("MaxGlobalMessages"), Number("MaxMessageCharacters"), Number("DisconnectAfterViolations"));
        Limiter.ApplyPolicy(policy);
        foreach (var state in states)
            Settings.TryAcknowledge(FeatureId, state.SettingKey, state.SavedRevision, state.SavedValue,
                ComponentOwner.DuckSoupPlugin, ActivationMode.IMMEDIATE, "chat-policy-owner-applied", out _);
    }
    private Task<Packet> HandleChatAsync(CLIENT_CHAT_REQUEST data, ISession session)
    {
        if (data.ResultType is PacketResultType.Block or PacketResultType.Disconnect) return Task.FromResult<Packet>(data);
        if (!ControlHostAvailable) { data.ResultType = PacketResultType.Block; return Task.FromResult<Packet>(data); }
        var policy = Limiter.Policy;
        if (session.Guid == Guid.Empty || !Enum.IsDefined(data.ChatType) || string.IsNullOrEmpty(data.Message)
            || data.Message.Length > policy.MaxMessageCharacters || data.Message.Contains('\0')
            || (data.ChatType == ChatType.PM && (string.IsNullOrWhiteSpace(data.Receiver) || data.Receiver.Length > 64 || data.Receiver.Contains('\0'))))
        {
            data.ResultType = PacketResultType.Disconnect;
            bool report;
            lock (_runtimeGate)
            {
                long now = _clock.GetTimestamp();
                report = !_invalidReported || _clock.GetElapsedTime(_lastInvalidReport, now) >= TimeSpan.FromSeconds(10);
                if (report) { _invalidReported = true; _lastInvalidReport = now; }
            }
            if (report) RecordAudit("chat-invalid", "Disconnect");
            return Task.FromResult<Packet>(data);
        }
        ChatFloodOutcome outcome = Limiter.Evaluate(session.Guid, data.ChatType == ChatType.Global);
        if (!outcome.Allowed)
        {
            data.ResultType = outcome.Disconnect ? PacketResultType.Disconnect : PacketResultType.Block;
            if (outcome.EmitAudit) RecordAudit("chat-flood", outcome.Decision.ToString());
        }
        return Task.FromResult<Packet>(data); // No unverified 0xB025 ACK/error is manufactured.
    }
    private void RecordAudit(string code, string outcome)
    {
        bool queued = _audit?.TryEnqueue(new SecurityAuditEvent(Guid.NewGuid(), FeatureId, code, outcome, _clock.GetUtcNow())) == true;
        Log.Warning("[{0}] {1}: {2}; audit {3}", Name, code, outcome, queued ? "queued (not yet durable)" : "NOT queued/durable");
    }
    protected override void OnDisposing()
    {
        lock (_runtimeGate)
        {
            _settingsRestored = false; Settings.ValueSaved -= OnValueSaved;
            foreach (var pair in _handlers)
            {
                pair.Key.UnregisterClientHandler<CLIENT_CHAT_REQUEST>(HandleChatAsync);
                if (!pair.Value && (!pair.Key._clientHandlers.TryGetValue(0x7025, out var remaining) || remaining.Count == 0))
                    pair.Key.RemoveWhitelist(0x7025);
            }
            _handlers.Clear(); Volatile.Write(ref _attachedCount, 0); Limiter.Clear();
        }
        _audit?.DisposeAsync().AsTask().GetAwaiter().GetResult(); // Bounded drain on the synchronous IPlugin shutdown seam, never packet hot path.
        var audit = AuditCounters;
        Log.Information("[{0}] security audit offered={1} persisted={2} failed={3} dropped={4}; no uncertain write replay", Name,
            audit.Offered, audit.Persisted, audit.Failed, audit.Dropped);
    }
}
