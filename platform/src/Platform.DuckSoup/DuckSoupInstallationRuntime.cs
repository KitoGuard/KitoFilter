using API.Plugin;
using Platform.Contracts;

namespace Platform.DuckSoup;

/// <summary>In-process CMP adapter; no arbitrary packet send, SQL, opcode or GS mutation endpoint.</summary>
public sealed class DuckSoupInstallationRuntime(InstallationScope scope, IPluginManager pluginManager, IPersistence persistence) : IInstallationRuntime
{
    public InstallationScope Scope { get; } = scope;
    private IControlFeatureModule[] Modules()
    {
        var modules = pluginManager.Loaders.Values.OfType<IControlFeatureModule>().ToArray();
        foreach (var module in modules) module.ConfigureControlPersistence(persistence);
        return modules;
    }
    public Task<IReadOnlyList<RuntimeFeature>> InspectAsync(CancellationToken ct)
    { ct.ThrowIfCancellationRequested(); return Task.FromResult<IReadOnlyList<RuntimeFeature>>(Modules().SelectMany(m => m.InspectControlFeatures()).ToArray()); }
    private IControlFeatureModule? Owner(string featureId)
    {
        var owners = Modules().Where(m => m.InspectControlFeatures().Any(f => f.FeatureId == featureId)).ToArray();
        return owners.Length == 1 ? owners[0] : null; // duplicate ownership fails closed
    }
    public Task<RuntimeResult> SaveSettingAsync(string featureId, string key, string? value, long expectedRevision, CancellationToken ct)
        => Owner(featureId)?.SaveControlSettingAsync(featureId, key, value, expectedRevision, ct)
            ?? Task.FromResult(new RuntimeResult(ControlOperationState.Rejected, "unknown-or-ambiguous-feature"));
    public Task<RuntimeResult> SendNoticeAsync(string text, string key, string principal, CancellationToken ct)
        => Owner("AUTO-011")?.SendControlNoticeAsync(text, $"{Scope.CustomerId}:{Scope.InstallationId:N}", key, principal, ct)
            ?? Task.FromResult(new RuntimeResult(ControlOperationState.Rejected, "notice-module-unavailable"));
}
