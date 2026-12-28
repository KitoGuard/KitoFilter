using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Platform.Contracts;
using Platform.ControlPlane;

namespace Platform.ControlPlane.Web;

public sealed record ControlHostOptions(PanelAudience Audience, string Url, bool AllowDevelopmentHttp = false);
public sealed record LoginRequest(string Login, string Password);
public sealed record StepUpRequest(string Password);

/// <summary>Separate fixed-audience hosts; HttpOnly sessions, same-origin+CSRF writes, no CDN assets or fake data.</summary>
public static class ControlWebHost
{
    public static WebApplication Create(ControlHostOptions options, IControlStore store, IInstallationRuntime? runtime = null)
    {
        if (options.Audience == PanelAudience.Central && runtime is not null) throw new ArgumentException("CAP must not attach a game runtime.");
        string sessionCookie = options.Audience == PanelAudience.Customer ? "KF-CMP-Session" : "KF-CAP-Session";
        string csrfCookie = options.Audience == PanelAudience.Customer ? "KF-CMP-CSRF" : "KF-CAP-CSRF";
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [], ApplicationName = typeof(ControlWebHost).Assembly.GetName().Name });
        builder.WebHost.UseUrls(options.Url);
        builder.WebHost.ConfigureKestrel(k => { k.AddServerHeader = false; k.Limits.MaxRequestBodySize = 8192; });
        builder.Logging.ClearProviders(); // Do not expose credentials, SQL errors or license keys via request/error logs.
        builder.Services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            o.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
            o.SerializerOptions.MaxDepth = 16;
        });
        var app = builder.Build();
        var authentication = new ControlAuthentication(store);
        var service = new ControlService(store, options.Audience, runtime);
        app.Use(async (ctx, next) =>
        {
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
            ctx.Response.Headers["Cache-Control"] = "no-store";
            ctx.Response.Headers["Content-Security-Policy"] = "default-src 'none'; script-src 'self'; style-src 'self'; connect-src 'self'; img-src 'self' data:; base-uri 'none'; form-action 'self'"
                + (options.AllowDevelopmentHttp ? "" : "; frame-ancestors 'self'");
            try
            {
                if (!options.AllowDevelopmentHttp && !ctx.Request.IsHttps) throw new ControlException(400, "https-required");
                if (HttpMethods.IsPost(ctx.Request.Method))
                {
                    // A browser may not post from another site, even if it has a stolen/subdomain cookie.
                    string? origin = ctx.Request.Headers.Origin.FirstOrDefault();
                    string expectedOrigin = $"{ctx.Request.Scheme}://{ctx.Request.Host}";
                    if (!string.Equals(origin, expectedOrigin, StringComparison.OrdinalIgnoreCase)) throw new ControlException(403, "same-origin-required");
                    if (ctx.Request.Path != "/api/v1/session")
                    {
                        string? token = ctx.Request.Cookies[sessionCookie];
                        string? supplied = ctx.Request.Headers["X-CSRF-Token"].FirstOrDefault();
                        string expected = ControlSecrets.ValidToken(token) ? ControlSecrets.HashToken(token!) : "";
                        if (supplied is null || expected.Length == 0 || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(supplied), Encoding.ASCII.GetBytes(expected)))
                            throw new ControlException(403, "csrf-required");
                    }
                }
                await next(ctx);
            }
            catch (ControlException ex) { ctx.Response.StatusCode = ex.StatusCode; await ctx.Response.WriteAsJsonAsync(new { error = ex.Code }); }
            catch (BadHttpRequestException) { ctx.Response.StatusCode = 400; await ctx.Response.WriteAsJsonAsync(new { error = "invalid-request" }); }
            catch (UnauthorizedAccessException) { ctx.Response.StatusCode = 403; await ctx.Response.WriteAsJsonAsync(new { error = "authorization-changed" }); }
            catch (InvalidOperationException ex) when (ex.Message == "idempotency-conflict")
            { ctx.Response.StatusCode = 409; await ctx.Response.WriteAsJsonAsync(new { error = "idempotency-conflict" }); }
            catch (Exception) { ctx.Response.StatusCode = 503; await ctx.Response.WriteAsJsonAsync(new { error = "backend-unavailable-or-reconciliation-required" }); }
        });
        CookieOptions Cookie(bool httpOnly) => new() { HttpOnly = httpOnly, Secure = !options.AllowDevelopmentHttp, SameSite = SameSiteMode.Strict,
            Path = "/", IsEssential = true, MaxAge = TimeSpan.FromMinutes(30) };
        Task<ControlActor> Actor(HttpContext ctx) => authentication.AuthenticateAsync(ctx.Request.Cookies[sessionCookie], options.Audience, ctx.RequestAborted);
        app.MapGet("/", () => Results.Content(Asset("panel.html").Replace("%%TITLE%%", options.Audience == PanelAudience.Customer ? "Management Panel" : "Central Admin Panel")
            .Replace("%%AUDIENCE%%", options.Audience.ToString()), "text/html"));
        app.MapGet("/ui/panel.css", () => Results.Content(Asset("panel.css"), "text/css"));
        app.MapGet("/ui/panel.js", () => Results.Content(Asset("panel.js"), "text/javascript"));
        app.MapGet("/api/v1/health", async (HttpContext ctx) =>
        {
            bool databaseReady = await store.IsReadyAsync(ctx.RequestAborted);
            return Results.Json(new { audience = options.Audience.ToString(), databaseReady, runtimeAttached = runtime is not null,
                status = databaseReady ? "control-store-ready" : "blocked-filter-db-unavailable", compatibility = "vSRO 1.188", contract = "control-v1.1" },
                statusCode: databaseReady ? 200 : 503);
        });
        app.MapPost("/api/v1/session", async (LoginRequest input, HttpContext ctx) =>
        {
            if (input.Login is null || input.Password is null) throw new ControlException(400, "invalid-login-request");
            var session = await authentication.LoginAsync(input.Login, input.Password, options.Audience, ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown", ctx.RequestAborted);
            ctx.Response.Cookies.Append(sessionCookie, session.Token, Cookie(true));
            ctx.Response.Cookies.Append(csrfCookie, ControlSecrets.HashToken(session.Token), Cookie(false));
            return Results.Ok(new { session.Login, session.ExpiresAtUtc, audience = options.Audience.ToString() });
        });
        app.MapGet("/api/v1/session", async (HttpContext ctx) =>
        { var actor = await Actor(ctx); return Results.Ok(new { actor.Login, actor.Audience, actor.Grants, actor.SensitiveApprovalUntilUtc }); });
        app.MapPost("/api/v1/session/step-up", async (StepUpRequest input, HttpContext ctx) =>
        { var actor = await Actor(ctx); await authentication.ApproveSensitiveAsync(actor, input.Password, ctx.RequestAborted); return Results.Ok(new { status = "sensitive-actions-approved-for-five-minutes" }); });
        app.MapPost("/api/v1/logout", async (HttpContext ctx) =>
        {
            var actor = await Actor(ctx); await store.RevokeSessionAsync(actor.SessionId, ctx.RequestAborted);
            await store.AppendAuditAsync(new ControlAudit(Guid.NewGuid(), actor.PrincipalId, options.Audience, service.Scope?.CustomerId,
                service.Scope?.InstallationId, "logout", "revoked", null, DateTimeOffset.UtcNow), ctx.RequestAborted);
            ctx.Response.Cookies.Delete(sessionCookie); ctx.Response.Cookies.Delete(csrfCookie); return Results.Ok(new { status = "revoked" });
        });
        app.MapGet("/api/v1/audit", async (HttpContext ctx) => Results.Ok(await service.AuditAsync(await Actor(ctx), ctx.RequestAborted)));
        if (options.Audience == PanelAudience.Customer)
            app.MapGet("/api/v1/runtime", async (HttpContext ctx) => Results.Ok(new { scope = service.Scope, features = await service.InspectAsync(await Actor(ctx), ctx.RequestAborted) }));
        else
        {
            app.MapGet("/api/v1/customers", async (HttpContext ctx) => Results.Ok(await service.CustomersAsync(await Actor(ctx), ctx.RequestAborted)));
            app.MapGet("/api/v1/customers/{id:int}/installations", async (int id, HttpContext ctx) => Results.Ok(await service.InstallationsAsync(await Actor(ctx), id, ctx.RequestAborted)));
            app.MapGet("/api/v1/customers/{id:int}/licenses", async (int id, HttpContext ctx) => Results.Ok(await service.LicensesAsync(await Actor(ctx), id, ctx.RequestAborted)));
        }
        app.MapPost("/api/v1/operations", async (ControlOperation input, HttpContext ctx) =>
        {
            var actor = await Actor(ctx);
            var result = await service.ExecuteAsync(actor, ctx.Request.Headers["Idempotency-Key"].FirstOrDefault() ?? "", input, ctx.RequestAborted);
            return Results.Json(result, statusCode: result.State switch
            { ControlOperationState.Succeeded => 200, ControlOperationState.SavedPending or ControlOperationState.Pending => 202,
                ControlOperationState.InDoubt => 503, ControlOperationState.Failed => 409, _ => 400 });
        });
        return app;
    }
    private static string Asset(string name)
    {
        var assembly = typeof(ControlWebHost).Assembly;
        string resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith(".ui." + name, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!); return reader.ReadToEnd();
    }
}
