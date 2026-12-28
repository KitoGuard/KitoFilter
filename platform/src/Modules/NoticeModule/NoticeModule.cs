using API;
using API.Command;
using API.Extensions;
using API.Server;
using API.ServiceFactory;
using PacketLibrary.Handler;
using PacketLibrary.VSRO188.Gateway.Objects;
using PacketLibrary.VSRO188.Gateway.Server;
using Platform.Contracts;
using Platform.DuckSoup;
using Serilog;
using SilkroadSecurityAPI.Message;

namespace Platform.Modules.NoticeModule;

/// <summary>
/// Product feature module AUTO-011 / EVT-017 (announcements + event notices).
/// Delivery paths (all real, no simulation): in-game notice via session.SendNotice()
/// (SERVER_CHAT_UPDATE, ChatType.Notice) to every AgentSession; operator command
/// "notice &lt;text&gt;" and NOTICE-SEND action requests go through the same
/// authorize→execute pipeline. Without host services (tests/tooling) the module runs
/// degraded: NOTICE-SEND honestly fails with "host services unavailable".
/// </summary>
public sealed class NoticeModule : FeatureModuleBase
{
    public const string FeatureId = "AUTO-011";

    private IServerManager? _serverManager;
    private ISharedObjects? _sharedObjects;
    private NoticeScheduler? _scheduler;

    /// <summary>Deferred broadcast loop; available after OnEnable (contract initialized).</summary>
    public NoticeScheduler Scheduler => _scheduler!;

    public override string Name => "NoticeModule";

    public override string Version => "0.1.0-alpha1";

    public override string Author => "Silkroad Premium Filter Platform";

    public override ServerType ServerType => API.ServerType.GatewayServer;

    /// <summary>
    /// Delivery implementation. Set when host services load; tests may replace it.
    /// Null = no delivery path available → NOTICE-SEND reports failure honestly.
    /// Returns the number of sessions the notice was delivered to.
    /// </summary>
    public Func<string, Task<int>>? BroadcastImplementation { get; set; }

    protected override void OnInitializeContract()
    {
        FeatureRegistry.TryRegister(
            FeatureId,
            "Announcement automation (operator + in-game notice broadcast via SERVER_CHAT_UPDATE)",
            ActivationMode.FILTER_RESTART);

        Settings.TryRegister(new SettingDescriptor
        {
            SettingKey = "NoticeText",
            FeatureId = FeatureId,
            ValueType = "string",
            DefaultValue = "Hello from NoticeModule",
            ActivationMode = ActivationMode.IMMEDIATE,
            Owner = ComponentOwner.DuckSoupPlugin,
            Description = "Notice text delivered by the NOTICE-SEND action when no explicit text is given.",
        });

        Settings.TryRegister(new SettingDescriptor
        {
            SettingKey = "NoticeIntervalSeconds",
            FeatureId = FeatureId,
            ValueType = "int",
            DefaultValue = "300",
            ActivationMode = ActivationMode.FILTER_RESTART,
            Owner = ComponentOwner.DuckSoupPlugin,
            Description = "Broadcast interval for the deferred scheduler; changes need a filter restart.",
        });

        Actions.TryRegisterContract(new ActionContract
        {
            ActionId = "NOTICE-SEND",
            FeatureId = FeatureId,
            MinArgs = 0,
            MaxArgs = 8,
            RequiresGameServerAuthority = false,
            IsSqlBacked = false,
            Executor = ComponentOwner.DuckSoupPlugin,
            ActivationMode = ActivationMode.IMMEDIATE,
        });

        Actions.Handler = DeliverNoticeAsync;

        _scheduler = new NoticeScheduler(
            // effective NoticeText: deferred value wins, saved value is the fallback
            () => Settings.Resolve(FeatureId, "NoticeText") is { } text
                ? text.EffectiveValue ?? text.SavedValue
                : null,
            // effective NoticeIntervalSeconds (<=0 = scheduler disabled)
            () => int.TryParse(
                Settings.Resolve(FeatureId, "NoticeIntervalSeconds") is { } interval
                    ? interval.EffectiveValue ?? interval.SavedValue
                    : null, out int seconds)
                ? seconds
                : 0,
            // one dispatch path for scheduler + actions + command: the swappable delegate
            text => DispatchBroadcastAsync(text));
    }

    protected override void OnEnabled()
    {
        try
        {
            _serverManager = ServiceFactory.Load<IServerManager>(typeof(IServerManager));
            _sharedObjects = ServiceFactory.Load<ISharedObjects>(typeof(ISharedObjects));
            BroadcastImplementation = BroadcastToAgentSessionsAsync;
            _scheduler!.Start();
            _serverManager.RegisterModuleHandler<SERVER_GATEWAY_NOTICE_RESPONSE>(ServerType, GatewayNoticeHandler);
            Log.Information("[{0}] AUTO-011 live: in-game AgentSessions broadcast + scheduler + gateway login-screen notice injection armed",
                Name);
        }
        catch (Exception ex)
        {
            Log.Warning("[{0}] host services unavailable ({1}) — running degraded: NOTICE-SEND will report "
                        + "failure instead of pretending to deliver", Name, ex.Message);
        }
    }

    private async Task<int> BroadcastToAgentSessionsAsync(string text)
    {
        if (_sharedObjects is null) return 0;

        int delivered = 0;
        int failed = 0;
        foreach (ISession session in _sharedObjects.AgentSessions)
        {
            try
            {
                await session.SendNotice(text);
                delivered++;
            }
            catch (Exception ex)
            {
                failed++;
                Log.Error(ex, "[{0}] notice delivery to session failed", Name);
            }
        }

        Log.Information("[{0}] broadcast delivered={1} failed={2} online={3}", Name, delivered, failed, _sharedObjects.AgentSessions.Count);
        return delivered;
    }

    /// <summary>Single broadcast dispatch: the swappable delegate when set, honest skip otherwise.</summary>
    private Task<int> DispatchBroadcastAsync(string text)
    {
        Func<string, Task<int>>? broadcast = BroadcastImplementation;
        if (broadcast is null)
        {
            Log.Warning("[{0}] broadcast skipped: no delivery path configured (degraded mode)", Name);
            return Task.FromResult(0);
        }

        return broadcast(text);
    }

    /// <summary>
    /// Login-screen notice injection: the gateway's SERVER_GATEWAY_NOTICE_RESPONSE (0xA104)
    /// passes through the module-handler pipeline (same proven path as IPLimit's login
    /// response mutation); this appends the effective NoticeText and re-counts. When no
    /// text is configured the response leaves untouched — no fake notices.
    /// </summary>
    public static Packet InjectGatewayNotice(SERVER_GATEWAY_NOTICE_RESPONSE data, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return data;

        data.Notices.Add(new Notice("KitoFilter", text, DateTime.Now));
        data.Count = (byte)data.Notices.Count;
        return data;
    }

    private Task<Packet> GatewayNoticeHandler(SERVER_GATEWAY_NOTICE_RESPONSE data, ISession session)
    {
        SettingSnapshot? snapshot = Settings.Resolve(FeatureId, "NoticeText");
        string? text = snapshot?.EffectiveValue ?? snapshot?.SavedValue;
        Packet result = InjectGatewayNotice(data, text);
        if (!ReferenceEquals(result, data))
            Log.Information("[{0}] gateway login-screen notice injected (total={1})", Name, data.Count);
        return Task.FromResult(result);
    }

    private async Task<bool> DeliverNoticeAsync(ActionRequestRecord record, CancellationToken cancellationToken)
    {
        string? text = record.Args.Length > 0
            ? string.Join(' ', record.Args)
            : null;

        if (text is null)
        {
            SettingSnapshot? snapshot = Settings.Resolve(FeatureId, "NoticeText");
            text = snapshot?.EffectiveValue ?? snapshot?.SavedValue;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            Log.Warning("[{0}] NOTICE-SEND rejected: no text (args empty, NoticeText unset)", Name);
            return false;
        }

        Func<string, Task<int>>? broadcast = BroadcastImplementation;
        if (broadcast is null)
        {
            Log.Warning("[{0}] NOTICE-SEND failed: host services unavailable — no delivery path (degraded mode)", Name);
            return false;
        }

        int delivered = await broadcast(text);
        Log.Information("[{0}] NOTICE-SEND executed: \"{1}\" delivered to {2} session(s)", Name, text, delivered);
        return true;
    }

    public override List<Command> RegisterCommands()
    {
        List<Command> result = base.RegisterCommands();
        result.Add(new NoticeSendCommand(this));
        return result;
    }

    protected override void OnDisposing()
    {
        if (_scheduler is not null)
        {
            _scheduler.StopAsync().GetAwaiter().GetResult(); // deterministic teardown inside Dispose
            Log.Information("[{0}] scheduler stopped", Name);
        }

        if (_serverManager is not null)
            _serverManager.UnregisterModuleHandler<SERVER_GATEWAY_NOTICE_RESPONSE>(ServerType, GatewayNoticeHandler);
    }
}

/// <summary>
/// Operator console command "notice &lt;text&gt;": submits NOTICE-SEND through the full
/// authorize→execute pipeline. The operator console is the authorization source here
/// (same trust level as DuckSoup's core admin commands); every request is idempotency-
/// keyed, tracked and persisted when a persistence bridge is configured.
/// </summary>
public sealed class NoticeSendCommand : Command
{
    private readonly NoticeModule _module;

    public NoticeSendCommand(NoticeModule module)
        : base("notice", "notice <text>", "Broadcasts a notice to all online players")
    {
        _module = module;
    }

    public override async void Execute(string[]? args)
    {
        if (args == null || args.Length == 0 || string.IsNullOrWhiteSpace(string.Join(' ', args)))
        {
            Log.Information("[{0}] usage: notice <text>", _module.Name);
            return;
        }

        string text = string.Join(' ', args);
        string idempotencyKey = $"notice-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..128];

        ActionRequestRecord record = _module.Actions.Submit(idempotencyKey, "NOTICE-SEND", new[] { text });
        _module.Actions.TryAuthorize(record.Id);
        bool executed = await _module.Actions.TryExecuteAsync(record.Id, CancellationToken.None);

        Log.Information("[{0}] notice command: idempotencyKey={1} status={2} executed={3}",
            _module.Name, record.IdempotencyKey, record.Status, executed);
    }
}
