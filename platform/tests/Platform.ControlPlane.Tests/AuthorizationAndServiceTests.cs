using Platform.Contracts;
using Platform.ControlPlane;
using Platform.Database;
using Xunit;

namespace Platform.ControlPlane.Tests;

public class AuthorizationTests
{
    private static readonly InstallationScope Scope = new(1, Guid.Parse("7eb90000-0000-4000-8000-000000000001"));
    private static ControlActor Actor(PanelAudience audience, params OperatorGrant[] grants) => new(Guid.NewGuid(), Guid.NewGuid(), "test", audience, grants);
    [Theory]
    [InlineData(PanelRole.CustomerViewer, ControlPermission.ReadRuntime, true)]
    [InlineData(PanelRole.CustomerViewer, ControlPermission.SaveSetting, false)]
    [InlineData(PanelRole.CustomerViewer, ControlPermission.SendNotice, false)]
    [InlineData(PanelRole.CustomerOperator, ControlPermission.SendNotice, true)]
    [InlineData(PanelRole.CustomerOperator, ControlPermission.SaveSetting, false)]
    [InlineData(PanelRole.CustomerAdmin, ControlPermission.SaveSetting, true)]
    [InlineData(PanelRole.CustomerAdmin, ControlPermission.IssueLicense, false)]
    [InlineData(PanelRole.CustomerAdmin, ControlPermission.CreateCustomer, false)]
    [InlineData(PanelRole.CentralOwner, ControlPermission.SaveSetting, false)]
    public void CustomerRoles_HaveOnlyOwnInstallationPermissions(PanelRole role, ControlPermission permission, bool allowed)
        => Assert.Equal(allowed, ControlAuthorization.Allows(Actor(PanelAudience.Customer, new OperatorGrant(role, Scope.CustomerId, Scope.InstallationId)), permission, Scope));
    [Theory]
    [InlineData(PanelRole.CentralViewer, ControlPermission.ReadCustomers, true)]
    [InlineData(PanelRole.CentralSupport, ControlPermission.ReadCustomers, true)]
    [InlineData(PanelRole.CentralSupport, ControlPermission.CreateCustomer, false)]
    [InlineData(PanelRole.LicenseManager, ControlPermission.IssueLicense, true)]
    [InlineData(PanelRole.LicenseManager, ControlPermission.CreateCustomer, false)]
    [InlineData(PanelRole.CentralOwner, ControlPermission.CreateCustomer, true)]
    [InlineData(PanelRole.CentralOwner, ControlPermission.RevokeLicense, true)]
    [InlineData(PanelRole.CentralOwner, ControlPermission.SendNotice, false)]
    [InlineData(PanelRole.CentralOwner, ControlPermission.SaveSetting, false)]
    [InlineData(PanelRole.CustomerAdmin, ControlPermission.CreateCustomer, false)]
    public void CentralRoles_NeverGainGameMutationPermissions(PanelRole role, ControlPermission permission, bool allowed)
        => Assert.Equal(allowed, ControlAuthorization.Allows(Actor(PanelAudience.Central, new OperatorGrant(role)), permission, null));
    [Fact]
    public void CrossTenantAndCrossInstallation_AreDenied()
    {
        var actor = Actor(PanelAudience.Customer, new OperatorGrant(PanelRole.CustomerAdmin, 2, Scope.InstallationId));
        Assert.False(ControlAuthorization.Allows(actor, ControlPermission.ReadRuntime, Scope));
        actor = Actor(PanelAudience.Customer, new OperatorGrant(PanelRole.CustomerAdmin, 1, Guid.NewGuid()));
        Assert.False(ControlAuthorization.Allows(actor, ControlPermission.SaveSetting, Scope));
    }
    [Fact]
    public void CentralGrantCannotBeSmuggledIntoCustomerAudience()
        => Assert.False(ControlAuthorization.Allows(Actor(PanelAudience.Customer, new OperatorGrant(PanelRole.CentralOwner)), ControlPermission.CreateCustomer, null));
    [Fact]
    public void ScopedCentralGrant_IsNotGlobalPrivilege()
        => Assert.False(ControlAuthorization.Allows(Actor(PanelAudience.Central, new OperatorGrant(PanelRole.CentralOwner, 1)), ControlPermission.CreateCustomer, null));
    [Fact]
    public void EmptyIdentity_IsDeniedEvenWithAdminRole()
        => Assert.False(ControlAuthorization.Allows(new ControlActor(Guid.Empty, Guid.NewGuid(), "", PanelAudience.Central, [new OperatorGrant(PanelRole.CentralOwner)]), ControlPermission.CreateCustomer, null));
}

public class AuthenticationTests
{
    private static TestControlStore Store(PanelAudience audience)
    { var s = new TestControlStore(); s.Grants.Add(audience == PanelAudience.Central ? new OperatorGrant(PanelRole.CentralOwner) : new OperatorGrant(PanelRole.CustomerAdmin, 1)); return s; }
    [Fact]
    public async Task RealPasswordHashAndOpaqueSession_AuthenticateOnlyTheirAudience()
    {
        var store = Store(PanelAudience.Customer); var auth = new ControlAuthentication(store);
        var token = await auth.LoginAsync("test-operator", TestControlStore.TestPassword, PanelAudience.Customer, "127.0.0.1", default);
        Assert.Equal(43, token.Token.Length); Assert.DoesNotContain(token.Token, string.Join(',', store.Sessions.Keys));
        Assert.NotNull(await auth.AuthenticateAsync(token.Token, PanelAudience.Customer, default));
        await Assert.ThrowsAsync<ControlException>(() => auth.AuthenticateAsync(token.Token, PanelAudience.Central, default));
        Assert.DoesNotContain(TestControlStore.TestPassword, System.Text.Json.JsonSerializer.Serialize(store.Audits));
    }
    [Fact]
    public async Task SessionExpiry_IsEnforced()
    {
        var clock = new ManualClock(); var auth = new ControlAuthentication(Store(PanelAudience.Customer), clock);
        var token = await auth.LoginAsync("test-operator", TestControlStore.TestPassword, PanelAudience.Customer, "127.0.0.1", default);
        clock.Now = clock.Now.AddMinutes(31);
        await Assert.ThrowsAsync<ControlException>(() => auth.AuthenticateAsync(token.Token, PanelAudience.Customer, default));
    }
    [Fact]
    public async Task RevocationAndSecurityVersionChange_InvalidateSession()
    {
        var store = Store(PanelAudience.Customer); var auth = new ControlAuthentication(store);
        var token = await auth.LoginAsync("test-operator", TestControlStore.TestPassword, PanelAudience.Customer, "127.0.0.1", default);
        store.Credential = store.Credential with { SecurityVersion = 2 };
        await Assert.ThrowsAsync<ControlException>(() => auth.AuthenticateAsync(token.Token, PanelAudience.Customer, default));
        store.Credential = store.Credential with { SecurityVersion = 1 };
        var actor = await auth.AuthenticateAsync(token.Token, PanelAudience.Customer, default); await store.RevokeSessionAsync(actor.SessionId, default);
        await Assert.ThrowsAsync<ControlException>(() => auth.AuthenticateAsync(token.Token, PanelAudience.Customer, default));
    }
    [Fact]
    public async Task WrongPasswordAndUnknownUser_AreIndistinguishableFailures()
    {
        var auth = new ControlAuthentication(Store(PanelAudience.Customer));
        var a = await Assert.ThrowsAsync<ControlException>(() => auth.LoginAsync("test-operator", "wrong-password", PanelAudience.Customer, "ip", default));
        var b = await Assert.ThrowsAsync<ControlException>(() => auth.LoginAsync("missing", "wrong-password", PanelAudience.Customer, "ip", default));
        Assert.Equal(401, a.StatusCode); Assert.Equal(a.Code, b.Code);
    }
    [Fact]
    public async Task WrongPanelMembership_DoesNotLeaveValidSession()
    {
        var store = Store(PanelAudience.Customer); var auth = new ControlAuthentication(store);
        var ex = await Assert.ThrowsAsync<ControlException>(() => auth.LoginAsync("test-operator", TestControlStore.TestPassword, PanelAudience.Central, "ip", default));
        Assert.Equal(403, ex.StatusCode); Assert.Empty(store.Sessions);
    }
    [Fact]
    public async Task GrantsAreReRead_NotCachedInBrowserToken()
    {
        var store = Store(PanelAudience.Customer); var auth = new ControlAuthentication(store);
        var token = await auth.LoginAsync("test-operator", TestControlStore.TestPassword, PanelAudience.Customer, "ip", default);
        store.Grants.Clear(); Assert.Empty((await auth.AuthenticateAsync(token.Token, PanelAudience.Customer, default)).Grants);
    }
    [Fact]
    public async Task SensitiveApproval_RequiresPasswordAndExpires()
    {
        var clock = new ManualClock(); var store = Store(PanelAudience.Central); var auth = new ControlAuthentication(store, clock);
        var token = await auth.LoginAsync("test-operator", TestControlStore.TestPassword, PanelAudience.Central, "ip", default);
        var actor = await auth.AuthenticateAsync(token.Token, PanelAudience.Central, default);
        await Assert.ThrowsAsync<ControlException>(() => auth.ApproveSensitiveAsync(actor, "wrong-password", default));
        await auth.ApproveSensitiveAsync(actor, TestControlStore.TestPassword, default);
        actor = await auth.AuthenticateAsync(token.Token, PanelAudience.Central, default);
        Assert.Equal(clock.Now.AddMinutes(5), actor.SensitiveApprovalUntilUtc);
    }
    [Fact]
    public void Budget_IsBoundedAndFailsClosedOnSaturation()
    {
        var clock = new ManualClock(); var budget = new RequestBudget(clock, 2);
        Assert.True(budget.TryConsume("a", 1, TimeSpan.FromMinutes(1))); Assert.False(budget.TryConsume("a", 1, TimeSpan.FromMinutes(1)));
        Assert.True(budget.TryConsume("b", 1, TimeSpan.FromMinutes(1))); Assert.False(budget.TryConsume("c", 1, TimeSpan.FromMinutes(1)));
        clock.Now = clock.Now.AddMinutes(2); Assert.True(budget.TryConsume("c", 1, TimeSpan.FromMinutes(1)));
    }
}

public class ControlServiceTests
{
    private static readonly InstallationScope Scope = new(1, Guid.Parse("7eb90000-0000-4000-8000-000000000001"));
    private static ControlActor Customer(PanelRole role = PanelRole.CustomerAdmin, int customer = 1) => new(Guid.NewGuid(), Guid.NewGuid(), "test", PanelAudience.Customer, [new OperatorGrant(role, customer, Scope.InstallationId)]);
    private static ControlActor Central(bool elevated = true) => new(Guid.NewGuid(), Guid.NewGuid(), "owner", PanelAudience.Central, [new OperatorGrant(PanelRole.CentralOwner)], elevated ? DateTimeOffset.UtcNow.AddMinutes(5) : null);
    [Fact]
    public async Task ViewerCannotSendNotice_AndDenialIsAuditedBeforeRuntime()
    {
        var store = new TestControlStore(); var runtime = new TestRuntime(Scope); var service = new ControlService(store, PanelAudience.Customer, runtime);
        var ex = await Assert.ThrowsAsync<ControlException>(() => service.ExecuteAsync(Customer(PanelRole.CustomerViewer), "key", new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello" }, default));
        Assert.Equal(403, ex.StatusCode); Assert.Equal(0, runtime.NoticeCalls); Assert.Contains(store.Audits, a => a.Outcome == "denied");
    }
    [Fact]
    public async Task CustomerCannotCreateCustomerOrIssueLicense()
    {
        var store = new TestControlStore(); var service = new ControlService(store, PanelAudience.Customer, new TestRuntime(Scope));
        foreach (var kind in new[] { ControlOperationKind.CreateCustomer, ControlOperationKind.IssueLicense })
            await Assert.ThrowsAsync<ControlException>(() => service.ExecuteAsync(Customer(), "key", new ControlOperation { Kind = kind }, default));
        Assert.Equal(0, store.OwnerCalls);
    }
    [Fact]
    public async Task CentralOwnerCannotSendNoticeEvenIfRuntimeWasInjected()
    {
        var store = new TestControlStore(); var runtime = new TestRuntime(Scope); var service = new ControlService(store, PanelAudience.Central, runtime);
        await Assert.ThrowsAsync<ControlException>(() => service.ExecuteAsync(Central(), "key", new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello" }, default));
        Assert.Equal(0, runtime.NoticeCalls);
    }
    [Fact]
    public async Task CrossTenantAndForgedRequestTarget_NeverCallRuntime()
    {
        var store = new TestControlStore(); var runtime = new TestRuntime(Scope); var service = new ControlService(store, PanelAudience.Customer, runtime);
        await Assert.ThrowsAsync<ControlException>(() => service.ExecuteAsync(Customer(customer: 2), "key", new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello" }, default));
        await Assert.ThrowsAsync<ControlException>(() => service.ExecuteAsync(Customer(), "key", new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello", CustomerId = 2 }, default));
        Assert.Equal(0, runtime.NoticeCalls);
    }
    [Fact]
    public async Task MissingEntitlement_BlocksEffects()
    {
        var store = new TestControlStore { Entitled = false }; var runtime = new TestRuntime(Scope); var service = new ControlService(store, PanelAudience.Customer, runtime);
        var ex = await Assert.ThrowsAsync<ControlException>(() => service.ExecuteAsync(Customer(), "key", new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello" }, default));
        Assert.Equal("feature-not-entitled", ex.Code); Assert.Equal(0, runtime.NoticeCalls);
    }
    [Fact]
    public async Task DatabaseReservationFailure_BlocksEffects()
    {
        var store = new TestControlStore { FailBegin = true }; var runtime = new TestRuntime(Scope); var service = new ControlService(store, PanelAudience.Customer, runtime);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ExecuteAsync(Customer(), "key", new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello" }, default));
        Assert.Equal(0, runtime.NoticeCalls);
    }
    [Fact]
    public async Task DuplicateOperation_ReturnsPriorReceiptWithoutEffects()
    {
        var store = new TestControlStore(); var runtime = new TestRuntime(Scope); var service = new ControlService(store, PanelAudience.Customer, runtime);
        var actor = Customer(); var op = new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello" };
        var first = await service.ExecuteAsync(actor, "key", op, default); var second = await service.ExecuteAsync(actor, "key", op, default);
        Assert.Equal(first.OperationId, second.OperationId); Assert.Equal(1, runtime.NoticeCalls);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ExecuteAsync(actor, "key", op with { Value = "changed" }, default));
    }
    [Fact]
    public async Task ConcurrentDuplicate_ReturnsPending_NotSecondExecution()
    {
        var store = new TestControlStore(); var runtime = new TestRuntime(Scope) { Release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) };
        var service = new ControlService(store, PanelAudience.Customer, runtime); var actor = Customer(); var op = new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello" };
        var first = service.ExecuteAsync(actor, "key", op, default); await runtime.Entered.Task;
        var second = await service.ExecuteAsync(actor, "key", op, default); Assert.Equal(ControlOperationState.Pending, second.State);
        runtime.Release.SetResult(); await first; Assert.Equal(1, runtime.NoticeCalls);
    }
    [Fact]
    public async Task CompletionFailure_IsInDoubtAndNeverAutomaticallyReplays()
    {
        var store = new TestControlStore { FailComplete = true }; var runtime = new TestRuntime(Scope); var service = new ControlService(store, PanelAudience.Customer, runtime);
        var actor = Customer(); var op = new ControlOperation { Kind = ControlOperationKind.SendNotice, Value = "hello" };
        var result = await service.ExecuteAsync(actor, "key", op, default); Assert.Equal(ControlOperationState.InDoubt, result.State); Assert.False(result.Durable);
        var retry = await service.ExecuteAsync(actor, "key", op, default); Assert.Equal(ControlOperationState.Pending, retry.State); Assert.Equal(1, runtime.NoticeCalls);
    }
    [Fact]
    public async Task DeferredSettingSave_RemainsSavedPending_NotSuccess()
    {
        var store = new TestControlStore(); var runtime = new TestRuntime(Scope); var service = new ControlService(store, PanelAudience.Customer, runtime);
        var r = await service.ExecuteAsync(Customer(), "key", new ControlOperation { Kind = ControlOperationKind.SaveSetting, FeatureId = "AUTO-011", SettingKey = "NoticeIntervalSeconds", Value = "123", ExpectedRevision = 1 }, default);
        Assert.Equal(ControlOperationState.SavedPending, r.State); Assert.False(r.Setting!.IsEffective);
    }
    [Fact]
    public async Task LicenseIssueRequiresRecentApproval_AndSecretIsNotPersistedOrReplayed()
    {
        var store = new TestControlStore(); var service = new ControlService(store, PanelAudience.Central);
        var op = new ControlOperation { Kind = ControlOperationKind.IssueLicense, CustomerId = 1, InstallationId = Scope.InstallationId, ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(30), Entitlements = ["AUTO-011"] };
        var denied = await Assert.ThrowsAsync<ControlException>(() => service.ExecuteAsync(Central(false), "key", op, default)); Assert.Equal("sensitive-step-up-required", denied.Code);
        var actor = Central(); var first = await service.ExecuteAsync(actor, "key", op, default); var second = await service.ExecuteAsync(actor, "key", op, default);
        Assert.NotNull(first.OneTimeLicenseKey); Assert.Null(second.OneTimeLicenseKey); Assert.Equal(1, store.OwnerCalls);
        Assert.DoesNotContain(first.OneTimeLicenseKey!, store.StoredReceipts); Assert.Equal(ControlSecrets.HashToken(first.OneTimeLicenseKey!), store.StoredLicenseHash);
    }
    [Theory]
    [InlineData("")] [InlineData("key with space")] [InlineData("'; DROP TABLE control.Operator;--")]
    public async Task InvalidIdempotencyKey_IsRejectedBeforeDatabase(string key)
    {
        var store = new TestControlStore(); var service = new ControlService(store, PanelAudience.Central);
        await Assert.ThrowsAsync<ControlException>(() => service.ExecuteAsync(Central(), key, new ControlOperation { Kind = ControlOperationKind.CreateCustomer, DisplayName = "name" }, default)); Assert.Equal(0, store.OwnerCalls);
    }
    [Theory]
    [InlineData("Server=localhost;Database=SRO_VT_SHARD;Integrated Security=true")]
    [InlineData("Server=localhost;Database=master;Integrated Security=true")]
    [InlineData("Server=localhost;Integrated Security=true")]
    public void GameAndSystemDatabaseMisconfiguration_IsRejected(string connection)
        => Assert.Throws<ArgumentException>(() => FilterDatabaseConnection.Validate(connection));
}
