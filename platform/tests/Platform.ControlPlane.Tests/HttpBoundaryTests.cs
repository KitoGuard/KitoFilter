// Real local HTTP/Kestrel/cookie/CSRF integration, with test-only store/runtime models.
// This does NOT prove live SQL Server, DuckSoup host, client packet rendering or native acceptance.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Platform.Contracts;
using Platform.ControlPlane.Web;
using Xunit;

namespace Platform.ControlPlane.Tests;

internal sealed class HttpFixture : IAsyncDisposable
{
    public required WebApplication App { get; init; }
    public required HttpClient Client { get; init; }
    public required CookieContainer Cookies { get; init; }
    public required TestControlStore Store { get; init; }
    public TestRuntime? Runtime { get; init; }
    public required PanelAudience Audience { get; init; }
    public static async Task<HttpFixture> Start(PanelAudience audience, bool ready = true)
    {
        var store = new TestControlStore { Ready = ready };
        TestRuntime? runtime = audience == PanelAudience.Customer ? new TestRuntime(new InstallationScope(1, Guid.NewGuid())) : null;
        store.Grants.Add(audience == PanelAudience.Customer ? new OperatorGrant(PanelRole.CustomerAdmin, 1, runtime!.Scope.InstallationId) : new OperatorGrant(PanelRole.CentralOwner));
        var app = ControlWebHost.Create(new ControlHostOptions(audience, "http://127.0.0.1:0", true), store, runtime);
        await app.StartAsync();
        string url = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        var cookies = new CookieContainer();
        var client = new HttpClient(new HttpClientHandler { CookieContainer = cookies, AllowAutoRedirect = false }) { BaseAddress = new Uri(url), Timeout = TimeSpan.FromSeconds(15) };
        return new HttpFixture { App = app, Client = client, Cookies = cookies, Store = store, Runtime = runtime, Audience = audience };
    }
    public async Task<HttpResponseMessage> Post(string path, object body, bool csrf = true, string? origin = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("Origin", origin ?? Client.BaseAddress!.GetLeftPart(UriPartial.Authority));
        if (csrf)
        {
            string name = Audience == PanelAudience.Customer ? "KF-CMP-CSRF" : "KF-CAP-CSRF";
            string token = Cookies.GetCookies(Client.BaseAddress!)[name]?.Value ?? "";
            request.Headers.Add("X-CSRF-Token", token);
        }
        request.Headers.Add("Idempotency-Key", "http-test-key");
        return await Client.SendAsync(request);
    }
    public Task<HttpResponseMessage> Login() => Post("/api/v1/session", new { login = "test-operator", password = TestControlStore.TestPassword });
    public async ValueTask DisposeAsync() { Client.Dispose(); await App.StopAsync(); await App.DisposeAsync(); }
}

public class HttpBoundaryTests
{
    [Fact]
    public async Task PageAndAssets_AreSelfContainedAndHaveSecurityHeaders()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer);
        var page = await f.Client.GetAsync("/"); Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        string html = await page.Content.ReadAsStringAsync(); Assert.Contains("Management Panel", html); Assert.DoesNotContain("%%", html);
        Assert.DoesNotContain("https://cdn", html); Assert.Contains("default-src 'none'", page.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", page.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(HttpStatusCode.OK, (await f.Client.GetAsync("/ui/panel.js")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await f.Client.GetAsync("/ui/panel.css")).StatusCode);
    }
    [Fact]
    public async Task UnavailableDatabase_ReadinessIs503_NotAHealthyMock()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Central, false);
        var response = await f.Client.GetAsync("/api/v1/health"); Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); Assert.False(body.RootElement.GetProperty("databaseReady").GetBoolean());
    }
    [Fact]
    public async Task LoginUsesHttpOnlyScopedCookies_AndDoesNotReturnBearerSecret()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer);
        var response = await f.Login(); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var headers = response.Headers.GetValues("Set-Cookie").ToArray();
        Assert.Contains(headers, h => h.StartsWith("KF-CMP-Session=") && h.Contains("httponly", StringComparison.OrdinalIgnoreCase) && h.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));
        string body = await response.Content.ReadAsStringAsync(); Assert.DoesNotContain("token", body, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain(TestControlStore.TestPassword, body);
        Assert.Equal(HttpStatusCode.OK, (await f.Client.GetAsync("/api/v1/runtime")).StatusCode);
    }
    [Fact]
    public async Task MissingAuthentication_Is401()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Client.GetAsync("/api/v1/runtime")).StatusCode);
    }
    [Fact]
    public async Task CrossOriginLogin_IsDenied()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Central);
        var response = await f.Post("/api/v1/session", new { login = "test-operator", password = TestControlStore.TestPassword }, origin: "https://evil.invalid");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Empty(f.Store.Sessions);
    }
    [Fact]
    public async Task MissingCsrfAndCrossOriginMutation_HaveNoEffects()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer); await f.Login();
        var body = new { kind = "SendNotice", value = "hello" };
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Post("/api/v1/operations", body, false)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Post("/api/v1/operations", body, origin: "https://evil.invalid")).StatusCode);
        Assert.Equal(0, f.Runtime!.NoticeCalls);
    }
    [Fact]
    public async Task UnknownOperationPropertiesAndNumericEnums_AreRejected()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer); await f.Login();
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Post("/api/v1/operations", new { kind = "SendNotice", value = "hello", sql = "DROP TABLE x" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Post("/api/v1/operations", new { kind = 1, value = "hello" })).StatusCode);
        Assert.Equal(0, f.Runtime!.NoticeCalls);
    }
    [Fact]
    public async Task CustomerCannotReachOwnerMutation_OrCustomerDirectory()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer); await f.Login();
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Post("/api/v1/operations", new { kind = "CreateCustomer", displayName = "forbidden" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await f.Client.GetAsync("/api/v1/customers")).StatusCode); Assert.Empty(f.Store.Customers);
    }
    [Fact]
    public async Task CentralHostHasNoRuntimeRoute_AndCannotSendNotice()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Central); await f.Login();
        Assert.Equal(HttpStatusCode.NotFound, (await f.Client.GetAsync("/api/v1/runtime")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Post("/api/v1/operations", new { kind = "SendNotice", value = "forbidden" })).StatusCode);
    }
    [Fact]
    public async Task NoticeRoundtrip_UsesRealHttpAuthorizationAndIdempotency()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer); await f.Login();
        var body = new { kind = "SendNotice", value = "hello" };
        var a = await f.Post("/api/v1/operations", body); var b = await f.Post("/api/v1/operations", body);
        Assert.Equal(HttpStatusCode.OK, a.StatusCode); Assert.Equal(HttpStatusCode.OK, b.StatusCode); Assert.Equal(1, f.Runtime!.NoticeCalls);
        using var receipt = JsonDocument.Parse(await a.Content.ReadAsStringAsync()); Assert.Equal("Succeeded", receipt.RootElement.GetProperty("state").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await f.Post("/api/v1/operations", new { kind = "SendNotice", value = "changed" })).StatusCode);
    }
    [Fact]
    public async Task DeferredSettings_Return202AndNeverClaimEffective()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer); await f.Login();
        var response = await f.Post("/api/v1/operations", new { kind = "SaveSetting", featureId = "AUTO-011", settingKey = "NoticeIntervalSeconds", value = "123", expectedRevision = 1 });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync()); Assert.False(body.RootElement.GetProperty("setting").GetProperty("isEffective").GetBoolean());
    }
    [Fact]
    public async Task LicenseIssuance_RequiresStepUpAndReturnsSecretOnce()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Central); await f.Login();
        var op = new { kind = "IssueLicense", customerId = 1, installationId = Guid.NewGuid(), expiresAtUtc = DateTimeOffset.UtcNow.AddDays(30), entitlements = new[] { "AUTO-011" } };
        Assert.Equal(HttpStatusCode.Forbidden, (await f.Post("/api/v1/operations", op)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await f.Post("/api/v1/session/step-up", new { password = TestControlStore.TestPassword })).StatusCode);
        var a = await f.Post("/api/v1/operations", op); var b = await f.Post("/api/v1/operations", op);
        Assert.Equal(HttpStatusCode.OK, a.StatusCode); Assert.Equal(HttpStatusCode.OK, b.StatusCode);
        using var first = JsonDocument.Parse(await a.Content.ReadAsStringAsync()); using var second = JsonDocument.Parse(await b.Content.ReadAsStringAsync());
        Assert.NotNull(first.RootElement.GetProperty("oneTimeLicenseKey").GetString()); Assert.Equal(JsonValueKind.Null, second.RootElement.GetProperty("oneTimeLicenseKey").ValueKind);
    }
    [Fact]
    public async Task LogoutInvalidatesServerSession()
    {
        await using var f = await HttpFixture.Start(PanelAudience.Customer); await f.Login();
        Assert.Equal(HttpStatusCode.OK, (await f.Post("/api/v1/logout", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Client.GetAsync("/api/v1/runtime")).StatusCode); Assert.Empty(f.Store.Sessions);
    }
    [Fact]
    public void CAPCannotBeConstructedWithARuntime()
        => Assert.Throws<ArgumentException>(() => ControlWebHost.Create(new ControlHostOptions(PanelAudience.Central, "http://localhost:0", true), new TestControlStore(), new TestRuntime(new InstallationScope(1, Guid.NewGuid()))));
}
