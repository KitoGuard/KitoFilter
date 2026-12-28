using PacketLibrary.VSRO188.Gateway.Objects;
using PacketLibrary.VSRO188.Gateway.Server;
using Platform.Contracts;
using Platform.Modules.NoticeModule;
using SilkroadSecurityAPI.Message;
using Xunit;

namespace Platform.DuckSoup.Tests;

/// <summary>
/// AUTO-011 completion: scheduler (deferred interval broadcast) and gateway
/// login-screen notice injection. All logic is provider/pure-function based,
/// so tests need no host services and no sessions.
/// </summary>
public class NoticeSchedulerTests
{
    [Fact]
    public async Task RunOnce_BroadcastsEffectiveText_AndRecordsDelivered()
    {
        List<string> sent = new();
        var scheduler = new NoticeScheduler(
            () => "hello world",
            () => 300,
            text =>
            {
                sent.Add(text);
                return Task.FromResult(sent.Count);
            });

        await scheduler.RunOnceAsync();

        Assert.Single(sent);
        Assert.Equal("hello world", sent[0]);
        Assert.Equal(1, scheduler.DeliveredLastRun);
    }

    [Fact]
    public async Task RunOnce_SkipsSilently_WhenTextEmpty()
    {
        int calls = 0;
        var scheduler = new NoticeScheduler(() => "   ", () => 300, _ =>
        {
            calls++;
            return Task.FromResult(0);
        });

        await scheduler.RunOnceAsync();

        Assert.Equal(0, calls);
        Assert.Equal(0, scheduler.DeliveredLastRun);
    }

    [Fact]
    public void Start_RefusesNonPositiveInterval()
    {
        var scheduler = new NoticeScheduler(() => "x", () => 0, _ => Task.FromResult(0));

        scheduler.Start();

        Assert.False(scheduler.IsRunning); // honest: disabled, not "running with interval 0"
        Assert.Equal(0, scheduler.IntervalSeconds);
    }

    [Fact]
    public async Task StartStop_LifecycleCleansUp()
    {
        var scheduler = new NoticeScheduler(() => "x", () => 1, _ => Task.FromResult(0));

        scheduler.Start();
        Assert.True(scheduler.IsRunning);
        Assert.Equal(1, scheduler.IntervalSeconds);

        await scheduler.StopAsync();
        Assert.False(scheduler.IsRunning);
        Assert.Equal(0, scheduler.IntervalSeconds);

        await scheduler.StopAsync(); // idempotent
    }

    [Fact]
    public async Task Module_Scheduler_DeliversEffectiveNoticeText()
    {
        var module = new NoticeModule();
        module.OnEnable(); // degraded mode: host services absent, contract still initialized

        List<string> sent = new();
        module.BroadcastImplementation = text =>
        {
            sent.Add(text);
            return Task.FromResult(sent.Count);
        };

        Assert.True(module.Settings.TrySetValue("AUTO-011", "NoticeText", "scheduled text"));
        await module.Scheduler.RunOnceAsync();

        Assert.Single(sent);
        Assert.Equal("scheduled text", sent[0]);
    }
}

public class GatewayNoticeTests
{
    [Fact]
    public void InjectGatewayNotice_AppendsAndRecounts()
    {
        var response = new SERVER_GATEWAY_NOTICE_RESPONSE
        {
            Count = 1,
            Notices = new List<Notice> { new("Orig", "body", new DateTime(2026, 1, 2, 3, 4, 5)) },
        };

        Packet result = NoticeModule.InjectGatewayNotice(response, "login-screen text");

        Assert.Same(response, result);
        Assert.Equal(2, response.Count);
        Assert.Equal(2, response.Notices.Count);
        Assert.Equal("KitoFilter", response.Notices[1].Subject);
        Assert.Equal("login-screen text", response.Notices[1].Article);
    }

    [Fact]
    public void InjectGatewayNotice_LeavesResponseUntouched_WhenNoText()
    {
        var response = new SERVER_GATEWAY_NOTICE_RESPONSE
        {
            Count = 1,
            Notices = new List<Notice> { new("Orig", "body", DateTime.UtcNow) },
        };

        Packet result = NoticeModule.InjectGatewayNotice(response, "  ");

        Assert.Same(response, result); // same instance = untouched pipeline passthrough
        Assert.Equal(1, response.Count);
    }
}
