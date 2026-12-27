using API;
using API.Server;
using Platform.Contracts;
using Platform.DuckSoup;
using Serilog;

namespace Platform.Modules.NoticeModule;

/// <summary>
/// First product feature module on the contracts wiring. Catalog rows: AUTO-011
/// (announcement automation) and EVT-017 (event notices). v1 scope is honest wiring:
/// contract registration, truthful setting snapshots, validated/authorized notice action.
/// Broadcast to live Gateway sessions is deferred until the typed packet path is wired
/// (SERVER_GLOBAL_CHAT family) — nothing here pretends to have delivered anything.
/// </summary>
public sealed class NoticeModule : FeatureModuleBase
{
    public const string FeatureId = "AUTO-011";

    public override string Name => "NoticeModule";

    public override string Version => "0.1.0-alpha1";

    public override string Author => "Silkroad Premium Filter Platform";

    public override ServerType ServerType => API.ServerType.GatewayServer;

    protected override void OnInitializeContract()
    {
        FeatureRegistry.TryRegister(
            FeatureId,
            "Announcement automation (v1: operator-triggered notice action; scheduled broadcast deferred)",
            ActivationMode.FILTER_RESTART);

        Settings.TryRegister(new SettingDescriptor
        {
            SettingKey = "NoticeText",
            FeatureId = FeatureId,
            ValueType = "string",
            DefaultValue = "Hello from NoticeModule",
            ActivationMode = ActivationMode.IMMEDIATE,
            Owner = ComponentOwner.DuckSoupPlugin,
            Description = "Notice text delivered by the NOTICE-SEND action.",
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
    }

    protected override void OnEnabled()
    {
        Log.Information("[{0}] AUTO-011 wiring live. Broadcast to sessions deferred (typed packet handler pending); "
                        + "operator path: NoticeModule platform actions / NOTICE-SEND", Name);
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

        Log.Information("[{0}] NOTICE: {1}", Name, text);
        await Task.CompletedTask;
        return true;
    }
}
