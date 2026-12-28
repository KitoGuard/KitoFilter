using System;
using Platform.Contracts;
using Platform.Database;
using Serilog;

namespace DuckSoup.Library.Plugins;

/// <summary>Optional product persistence injected BEFORE IPlugin.OnEnable, without changing that lifecycle.</summary>
internal static class ProductModuleBootstrap
{
    public static void Configure(object plugin)
    {
        if (plugin is not IControlFeatureModule module) return;
        string connection = Environment.GetEnvironmentVariable("KITOFILTER_CMP_FILTER_DB");
        if (string.IsNullOrWhiteSpace(connection)) return; // legacy/volatile mode remains explicit
        if (!int.TryParse(Environment.GetEnvironmentVariable("KITOFILTER_CUSTOMER_ID"), out int customer) || customer < 1
            || !Guid.TryParse(Environment.GetEnvironmentVariable("KITOFILTER_INSTALLATION_ID"), out Guid installation) || installation == Guid.Empty)
            throw new InvalidOperationException("Product persistence requires a fixed customer/installation binding.");
        global::Database.DuckContext.ConnectionStrings.TryGetValue(typeof(API.Database.Context.DuckSoup), out string? proxy);
        connection = SharedProductDatabaseConnection.ForDuckSoupHost(connection, proxy);
        var scope = new InstallationScope(customer, installation);
        DuckSoupDatabaseContract.RequireInstallationAsync(connection, scope, default).GetAwaiter().GetResult();
        module.ConfigureControlPersistence(new InstallationPersistence(scope, new FilterDbPersistence(connection)));
        Log.Information("Product module persistence configured for installation {0}", installation);
    }
}
