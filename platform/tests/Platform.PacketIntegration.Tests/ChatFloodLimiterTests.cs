using System.Diagnostics;
using Platform.Modules.ChatFloodModule;
using Xunit;
using Xunit.Abstractions;

namespace Platform.PacketIntegration.Tests;

public class ChatFloodLimiterTests(ITestOutputHelper output)
{
    [Fact]
    public void TotalAndGlobalShareTheSameSessionWindow()
    {
        var clock = new ManualClock(); var limiter = new ChatFloodLimiter(clock); Guid id = Guid.NewGuid();
        Assert.True(limiter.Evaluate(id, true).Allowed); Assert.True(limiter.Evaluate(id, true).Allowed);
        Assert.Equal(ChatFloodDecision.BlockGlobal, limiter.Evaluate(id, true).Decision);
        for (int i = 0; i < 5; i++) Assert.True(limiter.Evaluate(id, false).Allowed);
        Assert.Equal(ChatFloodDecision.BlockTotal, limiter.Evaluate(id, false).Decision); // failed Global also consumed total credit
        Assert.True(limiter.Evaluate(Guid.NewGuid(), false).Allowed); // explicit session scope, NOT an IP/account-wide ban
    }
    [Fact]
    public void ExactWindowBoundaryResetsCredits_NotCumulativeViolations()
    {
        var clock = new ManualClock(); var limiter = new ChatFloodLimiter(clock);
        limiter.ApplyPolicy(ChatFloodPolicy.Default with { MaxMessages = 1, DisconnectAfterViolations = 2 }); Guid id = Guid.NewGuid();
        Assert.True(limiter.Evaluate(id, false).Allowed); Assert.Equal(ChatFloodDecision.BlockTotal, limiter.Evaluate(id, false).Decision);
        clock.Advance(9.999); Assert.False(limiter.Evaluate(id, false).Allowed);
        clock.Advance(.001); Assert.True(limiter.Evaluate(id, false).Allowed);
        Assert.Equal(ChatFloodDecision.DisconnectTotal, limiter.Evaluate(id, false).Decision);
    }
    [Fact]
    public void AuditIsBoundedToFirstDenialInAWindow_AndFirstDisconnect()
    {
        var limiter = new ChatFloodLimiter(new ManualClock()); limiter.ApplyPolicy(ChatFloodPolicy.Default with { MaxMessages = 1, DisconnectAfterViolations = 3 }); Guid id = Guid.NewGuid();
        limiter.Evaluate(id, false);
        Assert.True(limiter.Evaluate(id, false).EmitAudit); Assert.False(limiter.Evaluate(id, false).EmitAudit);
        Assert.True(limiter.Evaluate(id, false).EmitAudit); Assert.False(limiter.Evaluate(id, false).EmitAudit);
    }
    [Fact]
    public void FullStateDoesNotEvictAnActiveSessionOrResetQuota()
    {
        var clock = new ManualClock(); var limiter = new ChatFloodLimiter(clock, 1, 61); Guid id = Guid.NewGuid();
        limiter.ApplyPolicy(ChatFloodPolicy.Default with { MaxMessages = 1 }); limiter.Evaluate(id, false);
        Assert.Equal(ChatFloodDecision.CapacityExceeded, limiter.Evaluate(Guid.NewGuid(), false).Decision);
        Assert.Equal(ChatFloodDecision.BlockTotal, limiter.Evaluate(id, false).Decision);
        Assert.Equal(1, limiter.Inspect().TrackedSessions);
    }
    [Fact]
    public void BlockedSpamDoesNotExtendIdleRetention()
    {
        var clock = new ManualClock(); var limiter = new ChatFloodLimiter(clock, 1, 61); Guid id = Guid.NewGuid();
        limiter.ApplyPolicy(ChatFloodPolicy.Default with { WindowSeconds = 60, MaxMessages = 1 }); limiter.Evaluate(id, false);
        clock.Advance(50); Assert.False(limiter.Evaluate(id, false).Allowed);
        clock.Advance(12); Assert.True(limiter.Evaluate(Guid.NewGuid(), false).Allowed);
        Assert.Equal(1, limiter.Inspect().TrackedSessions);
    }
    [Fact]
    public void ReconfigurationDoesNotResetTheActiveWindowOrCounters()
    {
        var clock = new ManualClock(); var limiter = new ChatFloodLimiter(clock); Guid id = Guid.NewGuid();
        limiter.ApplyPolicy(ChatFloodPolicy.Default with { MaxMessages = 1, WindowSeconds = 60 }); limiter.Evaluate(id, false);
        clock.Advance(5); limiter.ApplyPolicy(ChatFloodPolicy.Default with { MaxMessages = 1, WindowSeconds = 1 });
        Assert.False(limiter.Evaluate(id, false).Allowed); clock.Advance(54); Assert.False(limiter.Evaluate(id, false).Allowed);
        clock.Advance(1); Assert.True(limiter.Evaluate(id, false).Allowed); clock.Advance(1); Assert.True(limiter.Evaluate(id, false).Allowed);
    }
    [Fact]
    public void DisabledPolicyDoesNotErasePreviousQuota()
    {
        var limiter = new ChatFloodLimiter(new ManualClock()); var p = ChatFloodPolicy.Default with { MaxMessages = 1 }; Guid id = Guid.NewGuid();
        limiter.ApplyPolicy(p); limiter.Evaluate(id, false); limiter.ApplyPolicy(p with { Enabled = false });
        Assert.True(limiter.Evaluate(id, false).Allowed); limiter.ApplyPolicy(p); Assert.False(limiter.Evaluate(id, false).Allowed);
    }
    [Fact]
    public void TimeRegressionCannotGrantANewWindow()
    {
        var clock = new ManualClock(); var limiter = new ChatFloodLimiter(clock); limiter.ApplyPolicy(ChatFloodPolicy.Default with { MaxMessages = 1 }); Guid id = Guid.NewGuid();
        clock.Advance(5); limiter.Evaluate(id, false); clock.Regress(4); Assert.False(limiter.Evaluate(id, false).Allowed);
        clock.Advance(14); Assert.True(limiter.Evaluate(id, false).Allowed);
    }
    [Fact]
    public async Task ConcurrentAttemptsCannotExceedCredits()
    {
        var limiter = new ChatFloodLimiter(new ManualClock()); Guid id = Guid.NewGuid();
        var decisions = await Task.WhenAll(Enumerable.Range(0, 500).Select(_ => Task.Run(() => limiter.Evaluate(id, false))));
        Assert.Equal(8, decisions.Count(x => x.Allowed)); Assert.Equal(492, limiter.Inspect().Blocked);
    }
    [Theory]
    [InlineData(0,8,2,512,20)] [InlineData(61,8,2,512,20)] [InlineData(10,0,2,512,20)]
    [InlineData(10,8,-1,512,20)] [InlineData(10,8,2,513,20)] [InlineData(10,8,2,512,0)]
    public void RejectsOutOfContractPolicy(int window, int total, int global, int characters, int violations)
        => Assert.Throws<ArgumentException>(() => new ChatFloodLimiter().ApplyPolicy(new(true,window,total,global,characters,violations)));
    [Fact]
    public void ZeroGlobalBudgetDoesNotBlockOtherChannels()
    {
        var limiter = new ChatFloodLimiter(new ManualClock()); limiter.ApplyPolicy(ChatFloodPolicy.Default with { MaxGlobalMessages = 0 }); Guid id = Guid.NewGuid();
        Assert.Equal(ChatFloodDecision.BlockGlobal, limiter.Evaluate(id, true).Decision); Assert.True(limiter.Evaluate(id, false).Allowed);
    }
    [Fact]
    public void RejectsInvalidSessionEvenIfPolicyIsDisabled()
    {
        var limiter = new ChatFloodLimiter(); limiter.ApplyPolicy(ChatFloodPolicy.Default with { Enabled = false });
        Assert.Equal(ChatFloodDecision.InvalidSession, limiter.Evaluate(Guid.Empty, false).Decision);
    }
    [Theory] [InlineData(0,300)] [InlineData(32769,300)] [InlineData(1,60)] [InlineData(1,3601)]
    public void RejectsUnboundedDeploymentSafeguards(int capacity, int idle)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new ChatFloodLimiter(null,capacity,idle));
    [Fact]
    public void MeasuredBoundedSyntheticLoad_IsNotAProductionSLO()
    {
        var limiter = new ChatFloodLimiter(new ManualClock()); limiter.ApplyPolicy(ChatFloodPolicy.Default with { MaxMessages = 100 });
        Guid[] sessions = Enumerable.Range(0,1000).Select(_=>Guid.NewGuid()).ToArray(); var watch=Stopwatch.StartNew();
        for (int i=0;i<200000;i++) limiter.Evaluate(sessions[i%1000],false);
        watch.Stop(); var counters=limiter.Inspect(); Assert.Equal(100000,counters.Allowed); Assert.Equal(100000,counters.Blocked); Assert.Equal(1000,counters.TrackedSessions);
        output.WriteLine("TEST-ONLY synthetic 200000 attempts / 1000 sessions: {0} ms; no network, SQL or client",watch.Elapsed.TotalMilliseconds);
    }
}
