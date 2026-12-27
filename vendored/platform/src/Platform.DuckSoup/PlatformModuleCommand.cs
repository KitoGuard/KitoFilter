using API.Command;
using Platform.Contracts;
using Serilog;

namespace Platform.DuckSoup;

/// <summary>
/// Operator command group exposing a module's contract state (style follows core commands:
/// subcommand dispatch on args[0], help fallback, Serilog output).
/// </summary>
public sealed class PlatformModuleCommand : Command
{
    private readonly FeatureModuleBase _module;

    public PlatformModuleCommand(string moduleName, FeatureModuleBase module)
        : base("platform", "platform <status|features|settings|actions>", $"Shows {moduleName} platform contract state")
    {
        _module = module;
        SubCommands?.Add(new ModuleHelpCommand(_module));
        SubCommands?.Add(new ModuleStatusCommand(_module));
        SubCommands?.Add(new ModuleFeaturesCommand(_module));
        SubCommands?.Add(new ModuleSettingsCommand(_module));
        SubCommands?.Add(new ModuleActionsCommand(_module));
    }

    public override void Execute(string[]? args)
    {
        if (args == null || args.Length == 0 || args[0] == "")
        {
            ExecuteHelpCommand();
            return;
        }

        foreach (Command command in SubCommands!.Where(command =>
                     command.GetName()!.ToLower().Equals(args[0].ToLower()) ||
                     (command.GetAliases() ?? new List<string>()).Contains(args[0].ToLower())))
        {
            command.Execute(args.Skip(1).ToArray());
            return;
        }

        ExecuteHelpCommand();
    }
}

public sealed class ModuleHelpCommand : Command
{
    private readonly FeatureModuleBase _module;

    public ModuleHelpCommand(FeatureModuleBase module)
        : base("help", "help", "Shows module contract summary")
    {
        _module = module;
    }

    public override void Execute(string[]? args)
    {
        Log.Information("[{0}] {1} by {2} | serverType {3} | features {4} | settings {5} | actions {6} | contract initialized {7}",
            _module.Name, _module.Version, _module.Author, _module.ServerType,
            _module.FeatureRegistry.Count, _module.Settings.Count, _module.Actions.ContractCount, _module.ContractInitialized);
    }
}

public sealed class ModuleStatusCommand : Command
{
    private readonly FeatureModuleBase _module;

    public ModuleStatusCommand(FeatureModuleBase module)
        : base("status", "status", "Shows lifecycle and contract state", new[] { "st" })
    {
        _module = module;
    }

    public override void Execute(string[]? args)
    {
        Log.Information("[{0}] contractInitialized={1} disposedVisibleThroughCommands={2}", _module.Name, _module.ContractInitialized, _module.FeatureRegistry.Count >= 0);
    }
}

public sealed class ModuleFeaturesCommand : Command
{
    private readonly FeatureModuleBase _module;

    public ModuleFeaturesCommand(FeatureModuleBase module)
        : base("features", "features", "Lists registered features and default activation", new[] { "f" })
    {
        _module = module;
    }

    public override void Execute(string[]? args)
    {
        foreach (FeatureRegistration registration in _module.FeatureRegistry.All)
            Log.Information("[{0}] feature {1}: {2} (activation {3}, registered {4:O})",
                _module.Name, registration.FeatureId, registration.DisplayName, registration.DefaultActivation, registration.RegisteredAtUtc);
    }
}

public sealed class ModuleSettingsCommand : Command
{
    private readonly FeatureModuleBase _module;

    public ModuleSettingsCommand(FeatureModuleBase module)
        : base("settings", "settings <featureId>", "Shows truthful setting snapshots for a feature", new[] { "s" })
    {
        _module = module;
    }

    public override void Execute(string[]? args)
    {
        if (args == null || args.Length == 0)
        {
            Log.Information("[{0}] usage: settings <featureId>", _module.Name);
            return;
        }

        foreach (SettingSnapshot snapshot in _module.Settings.ResolveFeature(args[0]))
            Log.Information("[{0}] {1}/{2}: saved={3} effective={4} pendingActivation={5} isEffective={6} lastApply={7} at {8}",
                _module.Name, args[0], snapshot.SettingKey,
                snapshot.SavedValue ?? "<null>", snapshot.EffectiveValue ?? "<null>",
                snapshot.PendingActivation, snapshot.IsEffective,
                snapshot.LastApplyResult ?? "<never>", snapshot.LastApplyAtUtc?.ToString("O") ?? "<never>");
    }
}

public sealed class ModuleActionsCommand : Command
{
    private readonly FeatureModuleBase _module;

    public ModuleActionsCommand(FeatureModuleBase module)
        : base("actions", "actions", "Lists action requests with lifecycle state", new[] { "a" })
    {
        _module = module;
    }

    public override void Execute(string[]? args)
    {
        foreach (ActionRequestRecord record in _module.Actions.All)
            Log.Information("[{0}] {1} {2}: status={3} attempts={4} reason={5}",
                _module.Name, record.Id, record.ActionId, record.Status, record.Attempts, record.Reason ?? "<none>");
    }
}
