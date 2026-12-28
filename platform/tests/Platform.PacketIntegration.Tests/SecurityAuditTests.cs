using Platform.Contracts;
using Platform.Database;
using Platform.DuckSoup;
using Xunit;

namespace Platform.PacketIntegration.Tests;

public class SecurityAuditTests
{
    private static SecurityAuditEvent Event(string code="chat-flood") => new(Guid.NewGuid(),"SEC-019",code,"BlockTotal",DateTimeOffset.UtcNow);
    [Fact]
    public async Task FullAuditQueueNeverWaitsOnPacketPath_AndHonestCountersDistinguishDelivery()
    {
        var sink=new TestPersistence{BlockAudit=true};var queue=new BoundedSecurityAudit(sink,1);
        Assert.True(queue.TryEnqueue(Event()));await sink.AuditEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(queue.TryEnqueue(Event()));Assert.False(queue.TryEnqueue(Event()));Assert.Equal(0,queue.Inspect().Persisted);
        sink.AuditRelease.TrySetResult();await queue.DisposeAsync();
        Assert.Equal(new SecurityAuditCounters(3,2,0,1),queue.Inspect());Assert.False(queue.TryEnqueue(Event()));await queue.DisposeAsync();
    }
    [Fact]
    public async Task UnconfiguredAuditIsExplicitlyDropped_NotPersisted()
    {
        await using var queue=new BoundedSecurityAudit(NullPersistence.Instance);
        Assert.False(queue.TryEnqueue(Event()));Assert.Equal(new SecurityAuditCounters(1,0,0,1),queue.Inspect());
    }
    [Fact]
    public async Task FailedAuditIsNotRetriedOrPresentedAsDurable()
    {
        var sink=new TestPersistence{AuditFails=true};var queue=new BoundedSecurityAudit(sink);Assert.True(queue.TryEnqueue(Event()));await queue.DisposeAsync();
        Assert.Equal(new SecurityAuditCounters(1,0,1,0),queue.Inspect());Assert.Empty(sink.Audits);
    }
    [Fact]
    public async Task AuditScopeIsAlwaysFixedByInstallationWrapper()
    {
        var sink=new TestPersistence();var scope=new InstallationScope(1,Guid.NewGuid());var wrapper=new InstallationPersistence(scope,sink);
        await wrapper.SaveSecurityAuditAsync(Event(),99,Guid.NewGuid(),default);
        var saved=Assert.Single(sink.Audits);Assert.Equal(scope.CustomerId,saved.Customer);Assert.Equal(scope.InstallationId,saved.Installation);
    }
    [Fact]
    public void AuditBuilderKeepsEvenInjectionSentinelsOutOfSqlText()
    {
        string sentinel="x');DROP TABLE filter.Customer;--";var audit=Event(sentinel);
        var parameters=FilterDbPersistence.BuildSecurityAuditParameters(audit,1,Guid.NewGuid());
        Assert.DoesNotContain(sentinel,FilterDbPersistence.SecurityAuditInsertSql);Assert.Contains(parameters,p=>p.Name=="@Action"&&Equals(p.Value,"SEC-019/"+sentinel));
        Assert.Contains("NULL,'Customer'",FilterDbPersistence.SecurityAuditInsertSql);
    }
    [Theory] [InlineData("")] [InlineData("bad\ncode")]
    public void AuditBuilderRejectsUnboundedOrInvalidSignal(string code)
        => Assert.Throws<ArgumentException>(()=>FilterDbPersistence.BuildSecurityAuditParameters(Event(code),1,Guid.NewGuid()));
    [Fact]
    public void RawPersistenceCannotAcceptUnboundTenantAudit()
        => Assert.Throws<ArgumentException>(()=>FilterDbPersistence.BuildSecurityAuditParameters(Event(),0,Guid.Empty));
}
