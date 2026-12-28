using API.Plugin;
using McMaster.NETCore.Plugins;
using Platform.Contracts;
using Platform.Database;
using Platform.DuckSoup;
using Platform.Modules.NoticeModule;
using Xunit;

namespace Platform.ControlPlane.Tests;

internal sealed class StartupPersistence : IPersistence, ISettingPersistenceReader
{
    public bool IsAvailable => true;
    public bool FailRead;
    public List<SettingSnapshot> Saved { get; } = new();
    public List<(string Type, string Id)> Scopes { get; } = new();
    public Task<IReadOnlyList<SettingSnapshot>> LoadSettingSnapshotsAsync(string feature, string type, string id, CancellationToken ct)
    {
        if (FailRead) throw new InvalidOperationException("test-only read failure");
        Scopes.Add((type, id)); return Task.FromResult<IReadOnlyList<SettingSnapshot>>(Saved.ToArray());
    }
    public Task<PersistenceOutcome> SaveSettingSnapshotAsync(SettingDescriptor d, SettingSnapshot s, string type, string id, CancellationToken ct)
    { Scopes.Add((type, id)); return Task.FromResult(PersistenceOutcome.Ok()); }
    public Task<PersistenceOutcome> SaveActionRequestAsync(ActionRequestSnapshot request, CancellationToken ct) => Task.FromResult(PersistenceOutcome.Ok());
}

public class ModuleAndSchemaTests
{
    [Fact]
    public void PersistedAckIsNotTrustedAcrossProcessRestart()
    {
        var resolver = new SettingResolver();
        resolver.TryRegister(new SettingDescriptor { FeatureId = "AUTO-011", SettingKey = "K", ValueType = "int", DefaultValue = "300", ActivationMode = ActivationMode.FILTER_RESTART, Owner = ComponentOwner.DuckSoupPlugin });
        Assert.True(resolver.RestoreSavedSnapshot("AUTO-011", new SettingSnapshot { SettingKey = "K", SavedValue = "123", EffectiveValue = "123", SavedRevision = 7, EffectiveRevision = 7, HasRuntimeAcknowledgement = true }));
        var state = resolver.Resolve("AUTO-011", "K")!;
        Assert.Equal("123", state.SavedValue); Assert.Equal(7, state.SavedRevision); Assert.Null(state.EffectiveValue); Assert.False(state.HasRuntimeAcknowledgement);
        Assert.False(resolver.TryAcknowledge("AUTO-011", "K", 7, "123", ComponentOwner.DuckSoupPlugin, ActivationMode.IMMEDIATE, "fake-restart", out _));
        Assert.True(resolver.TryAcknowledge("AUTO-011", "K", 7, "123", ComponentOwner.DuckSoupPlugin, ActivationMode.FILTER_RESTART, "startup-owner-applied", out _));
    }
    [Fact]
    public void SavedTextHydratesBeforeOwnerAcknowledgment_IntervalStaysPendingWithoutHost()
    {
        var persistence = new StartupPersistence();
        persistence.Saved.Add(new SettingSnapshot { SettingKey = "NoticeText", SavedValue = "persisted text", SavedRevision = 4 });
        persistence.Saved.Add(new SettingSnapshot { SettingKey = "NoticeIntervalSeconds", SavedValue = "123", SavedRevision = 6 });
        using var module = new NoticeModule(); module.ConfigureControlPersistence(persistence); module.OnEnable();
        var text = module.Settings.Resolve("AUTO-011", "NoticeText")!; Assert.Equal("persisted text", text.EffectiveValue); Assert.Equal(4, text.EffectiveRevision);
        var interval = module.Settings.Resolve("AUTO-011", "NoticeIntervalSeconds")!; Assert.Equal("123", interval.SavedValue); Assert.Equal(6, interval.SavedRevision);
        Assert.False(interval.IsEffective); Assert.False(module.Scheduler.IsRunning);
    }
    [Fact]
    public void FailedHydrationCannotStartDefaultRuntime()
    {
        using var module = new NoticeModule(); module.ConfigureControlPersistence(new StartupPersistence { FailRead = true }); module.OnEnable();
        Assert.False(module.Scheduler.IsRunning); Assert.False(module.ControlHostAvailable);
        Assert.False(module.Settings.Resolve("AUTO-011", "NoticeText")!.HasRuntimeAcknowledgement);
    }
    [Fact]
    public async Task InstallationPersistenceIgnoresCallerSelectedScope()
    {
        var inner = new StartupPersistence(); var scope = new InstallationScope(1, Guid.NewGuid()); var persistence = new InstallationPersistence(scope, inner);
        await persistence.LoadSettingSnapshotsAsync("AUTO-011", "Global", "other-tenant", default);
        await persistence.SaveSettingSnapshotAsync(new SettingDescriptor { FeatureId = "AUTO-011", SettingKey = "K", ValueType = "string", DefaultValue = "x", ActivationMode = ActivationMode.IMMEDIATE, Owner = ComponentOwner.DuckSoupPlugin },
            new SettingSnapshot { SettingKey = "K" }, "Character", "other-user", default);
        Assert.All(inner.Scopes, x => { Assert.Equal("Server", x.Type); Assert.Equal(scope.InstallationId.ToString("N"), x.Id); });
    }
    [Fact]
    public async Task RealPluginLoaderSharesProductContractABI()
    {
        using var loader = PluginLoader.CreateFromAssemblyFile(typeof(NoticeModule).Assembly.Location,
            sharedTypes: [typeof(IPlugin), typeof(IControlFeatureModule)], configure: c => { c.PreferSharedTypes = true; c.IsUnloadable = true; });
        var type = loader.LoadDefaultAssembly().GetTypes().Single(t => t.Name == "NoticeModule");
        using var plugin = (IPlugin)Activator.CreateInstance(type)!;
        plugin.OnEnable(); var contract = Assert.IsAssignableFrom<IControlFeatureModule>(plugin);
        Assert.Contains(contract.InspectControlFeatures(), f => f.FeatureId == "AUTO-011");
        var rejected = await contract.SaveControlSettingAsync("AUTO-011", "NoticeText", "x", 1, default);
        Assert.Equal(ControlOperationState.Rejected, rejected.State); // no live host/persistence => no fake successful operation
    }
    [Fact]
    public void StoredReceiptRedactionAlwaysRemovesOneTimeSecrets()
    {
        var json = SqlControlStore.SerializeStoredReceipt(new OperationReceipt(Guid.NewGuid(), ControlOperationState.Succeeded, "committed", true, OneTimeLicenseKey: "secret-must-not-persist"));
        Assert.DoesNotContain("secret-must-not-persist", json);
    }
    private static string Root()
    { string root = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(root, "AGENT.md"))) root = Directory.GetParent(root)!.FullName; return root; }
    [Fact]
    public void NewControlMigrationIsAdditiveTenantQualified_AndRollbackPaired()
    {
        string root = Root(); var catalog = MigrationCatalog.LoadFromDirectory(Path.Combine(root, "platform/migrations"));
        Assert.Equal(new[] { 1, 2, 3, 4 }, catalog.Select(m => m.MigrationId)); Assert.All(catalog, m => Assert.NotNull(m.RollbackSql));
        string sql = catalog.Single(m => m.MigrationId == 3).ForwardSql;
        Assert.Contains("FOREIGN KEY(LicenseId,CustomerId)", sql); Assert.Contains("FOREIGN KEY(CustomerId,InstallationId)", sql);
        Assert.DoesNotContain("CREATE TABLE SRO_VT_", sql); Assert.DoesNotContain("UPDATE SRO_VT_", sql);
        Assert.Contains("PasswordSalt varbinary(32)", sql); Assert.Contains("TokenHash char(64)", sql);
        Assert.Contains("UQ_ControlOperation_Key", sql); Assert.Contains("ElevatedUntilUtc", sql);
    }
    [Fact]
    public void PermissionScriptSeparatesOwnerWrites_AndForbidsAuditDeletion()
    {
        string sql = File.ReadAllText(Path.Combine(Root(), "platform/installation/filter_db_permissions.sql"));
        Assert.Contains("DENY INSERT, UPDATE, DELETE ON filter.LicenseRef TO KitoFilterCmp", sql);
        Assert.Contains("DENY INSERT, UPDATE, DELETE ON filter.ActionRequest TO KitoFilterCap", sql);
        Assert.Contains("DENY DELETE ON control.Audit TO KitoFilterCmp", sql);
        Assert.Contains("DENY DELETE ON control.Audit TO KitoFilterCap", sql);
        Assert.DoesNotContain("CREATE LOGIN", sql); // never embeds or provisions credentials
    }
}
