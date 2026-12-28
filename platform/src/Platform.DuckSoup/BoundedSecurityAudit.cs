using System.Threading.Channels;
using Platform.Contracts;
using Serilog;

namespace Platform.DuckSoup;

public sealed record SecurityAuditCounters(long Offered, long Persisted, long Failed, long Dropped);

/// <summary>
/// Best-effort bounded runtime-security audit delivery. Administrative operation audit remains transactional in SqlControlStore.
/// TryEnqueue never waits for SQL. Full/unconfigured/failed deliveries are explicitly counted, not presented as durable.
/// </summary>
public sealed class BoundedSecurityAudit : IAsyncDisposable
{
    private readonly Channel<SecurityAuditEvent> _channel;
    private readonly ISecurityAuditPersistence? _sink;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _worker;
    private long _offered, _persisted, _failed, _dropped;
    private int _stopped;

    public BoundedSecurityAudit(IPersistence persistence, int capacity = 128)
    {
        if (capacity is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(capacity));
        _sink = persistence.IsAvailable ? persistence as ISecurityAuditPersistence : null;
        _channel = Channel.CreateBounded<SecurityAuditEvent>(new BoundedChannelOptions(capacity)
            { SingleReader = true, SingleWriter = false, FullMode = BoundedChannelFullMode.Wait, AllowSynchronousContinuations = false });
        _worker = _sink is null ? Task.CompletedTask : Task.Run(ConsumeAsync);
    }
    public bool TryEnqueue(SecurityAuditEvent audit)
    {
        Interlocked.Increment(ref _offered);
        if (_sink is null || Volatile.Read(ref _stopped) != 0 || !_channel.Writer.TryWrite(audit))
        { Interlocked.Increment(ref _dropped); return false; }
        return true;
    }
    private async Task ConsumeAsync()
    {
        try
        {
            await foreach (var audit in _channel.Reader.ReadAllAsync(_stop.Token))
            {
                try
                {
                    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
                    deadline.CancelAfter(TimeSpan.FromSeconds(5));
                    var result = await _sink!.SaveSecurityAuditAsync(audit, 0, Guid.Empty, deadline.Token).WaitAsync(deadline.Token);
                    if (result.Succeeded) Interlocked.Increment(ref _persisted); else Interlocked.Increment(ref _failed);
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    Interlocked.Increment(ref _failed);
                    Log.Warning("[security-audit] delivery failed ({0}); no durable audit claimed", ex.GetType().Name);
                }
            }
        }
        catch (OperationCanceledException) { }
        finally { while (_channel.Reader.TryRead(out _)) Interlocked.Increment(ref _dropped); }
    }
    public SecurityAuditCounters Inspect() => new(Interlocked.Read(ref _offered), Interlocked.Read(ref _persisted), Interlocked.Read(ref _failed), Interlocked.Read(ref _dropped));
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _stopped, 1) != 0) { await _worker; return; }
        _channel.Writer.TryComplete();
        _stop.CancelAfter(TimeSpan.FromSeconds(2));
        await _worker;
        _stop.Dispose();
    }
}
