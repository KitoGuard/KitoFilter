using System;
using API.ServiceFactory;
using API.Settings;
using Database;
using Database.VSRO188.Context;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Platform.Database;

namespace DuckSoup.Library.Database;

public class DatabaseManager
{
    public DatabaseManager()
    {
        ServiceFactory.Register<DatabaseManager>(typeof(DatabaseManager), this);
        ISettings settings = ServiceFactory.Load<ISettingsManager>(typeof(ISettingsManager)).Settings;

        // string address, int port, string username, string password, string sharDb, string logDb, string accountDb, string proxyDb
        DuckContext.ConnectionStrings[typeof(SRO_VT_ACCOUNT)] =
            $"data source={settings.Address},{settings.Port};initial catalog={settings.AccountDb};persist security info =True; User Id={settings.Username};Password={settings.Password};MultipleActiveResultSets=True;App=DuckSoupEntityFramework;Encrypt=False;Pooling=true;Max Pool Size={settings.MaximumPool};Min Pool Size={settings.MinimumPool};Connection Lifetime={settings.ConnectionLifetime};";
        DuckContext.ConnectionStrings[typeof(SRO_VT_SHARD)] =
            $"data source={settings.Address},{settings.Port};initial catalog={settings.SharDb};persist security info =True; User Id={settings.Username};Password={settings.Password};MultipleActiveResultSets=True;App=DuckSoupEntityFramework;Encrypt=False;Pooling=true;Max Pool Size={settings.MaximumPool};Min Pool Size={settings.MinimumPool};Connection Lifetime={settings.ConnectionLifetime};";
        DuckContext.ConnectionStrings[typeof(SRO_VT_LOG)] =
            $"data source={settings.Address},{settings.Port};initial catalog={settings.LogDb};persist security info =True; User Id={settings.Username};Password={settings.Password};MultipleActiveResultSets=True;App=DuckSoupEntityFramework;Encrypt=False;Pooling=true;Max Pool Size={settings.MaximumPool};Min Pool Size={settings.MinimumPool};Connection Lifetime={settings.ConnectionLifetime};";
        DuckContext.ConnectionStrings[typeof(API.Database.Context.DuckSoup)] =
            $"data source={settings.Address},{settings.Port};initial catalog={settings.ProxyDb};persist security info =True; User Id={settings.Username};Password={settings.Password};MultipleActiveResultSets=True;App=DuckSoupEntityFramework;Encrypt=False;Pooling=true;Max Pool Size={settings.MaximumPool};Min Pool Size={settings.MinimumPool};Connection Lifetime={settings.ConnectionLifetime};";

        string? secureProxy = Environment.GetEnvironmentVariable("KITOFILTER_DUCKSOUP_DB");
        bool productConfigured = Environment.GetEnvironmentVariable("KITOFILTER_REQUIRE_SHARED_DB") == "1" ||
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("KITOFILTER_CMP_FILTER_DB"));
        if (productConfigured && string.IsNullOrWhiteSpace(secureProxy))
            throw new InvalidOperationException("Product mode requires a secure registered DuckSoup ProxyDb connection; no plaintext fallback.");
        if (!string.IsNullOrWhiteSpace(secureProxy))
        {
            DuckContext.ConnectionStrings[typeof(API.Database.Context.DuckSoup)] = SharedProductDatabaseConnection.CoreOverride(secureProxy, settings.ProxyDb);
            // No legacy DDL at product-runtime startup. A privileged isolated operator migrates first.
            if (Environment.GetEnvironmentVariable("KITOFILTER_DUCKSOUP_RUN_LEGACY_MIGRATIONS") != "1")
            {
                DuckSoupDatabaseContract.RequireLegacyAsync(secureProxy, default).GetAwaiter().GetResult();
                return;
            }
        }

        try
        {
            using API.Database.Context.DuckSoup context = new API.Database.Context.DuckSoup();
            context.Database.Migrate();

            // Cache.FillCache();
        }
        catch (Exception ex)
        {
            Log.Error("An error occurred while migrating the database: {@e}", ex);
        }
    }
}