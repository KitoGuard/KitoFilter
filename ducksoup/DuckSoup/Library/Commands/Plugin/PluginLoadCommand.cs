using API.Command;
using API.Plugin;
using API.ServiceFactory;
using McMaster.NETCore.Plugins;
using Serilog;

namespace DuckSoup.Library.Commands.Plugin;

public class PluginLoadCommand : Command
{
    private IPluginManager _pluginManager;

    public PluginLoadCommand() : base("load", "plugin load <name>", "Loads a given plugin", new[]
    {
        "l"
    })
    {
    }

    public override void Execute(string[]? args)
    {
        _pluginManager ??= ServiceFactory.Load<IPluginManager>(typeof(IPluginManager));

        if (args == null || args.Length == 0 || args[0].Replace(" ", "") == "" || _pluginManager.IsLoaded(args[0])) return;

        string? pluginList = _pluginManager.SearchPluginDirectory("plugins", args[0]);
        if (pluginList == null)
        {
            Log.Information("No plugin found named {0}", args[0]);
            return;
        }

        PluginLoader? pluginLoader = _pluginManager.LoadPlugin(pluginList);

        if (pluginLoader == null)
        {
            Log.Information("Couldn't load plugin {0}", args[0]);
            return;
        }

        IPlugin? plugin = _pluginManager.StartPlugin(pluginLoader);

        if (plugin == null)
        {
            pluginLoader.Dispose();
            Log.Warning("Error while loading plugin {0}; core continues.", args[0]);
            return;
        }
        Log.Information("Plugin: {0} ({1}) by [{2}] started.", plugin.Name, plugin.Version, plugin.Author);
    }
}