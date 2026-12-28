using Serilog;

namespace Platform.Modules.NoticeModule;

/// <summary>
/// Deferred-mode periodic broadcast for AUTO-011 (NoticeIntervalSeconds, FILTER_RESTART).
/// Text and interval are re-read through providers on every use, so runtime changes are
/// honored without restarts where the setting's activation mode allows it. A single
/// RunOnceAsync is also the delivery path used by NOTICE-SEND and the operator command —
/// scheduler, action pipeline and console all share one broadcast implementation.
/// </summary>
public sealed class NoticeScheduler
{
    private readonly Func<string?> _textProvider;
    private readonly Func<int> _intervalProvider;
    private readonly Func<string, Task<int>> _broadcast;
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public NoticeScheduler(Func<string?> textProvider, Func<int> intervalProvider, Func<string, Task<int>> broadcast)
    {
        _textProvider = textProvider;
        _intervalProvider = intervalProvider;
        _broadcast = broadcast;
    }

    /// <summary>True between Start and Stop; false when never started (e.g. interval &lt;= 0).</summary>
    public bool IsRunning => _cts is not null;

    /// <summary>Interval the loop was last started with (seconds); 0 when not running.</summary>
    public int IntervalSeconds { get; private set; }

    /// <summary>Sessions the most recent RunOnceAsync delivered to (0 when nothing was sent).</summary>
    public int DeliveredLastRun { get; private set; }

    /// <summary>Starts the periodic loop; refuses when interval &lt;= 0 and logs that fact.</summary>
    public void Start()
    {
        if (IsRunning) return;

        StartWithInterval(_intervalProvider());
    }

    /// <summary>Runtime-owner startup boundary. Deferred saves do not restart a running loop.</summary>
    public void StartWithInterval(int interval)
    {
        if (IsRunning) return;
        if (interval <= 0)
        {
            Log.Information("[NOTICE-011] scheduler disabled: NoticeIntervalSeconds={0} (<=0 means no periodic broadcast)", interval);
            return;
        }

        IntervalSeconds = interval;
        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => RunLoopAsync(_cts.Token));
        Log.Information("[NOTICE-011] scheduler started: broadcast every {0}s", interval);
    }

    /// <summary>
    /// One broadcast cycle: reads the effective text, broadcasts, records the delivered count.
    /// Empty/unset text is a silent skip — nothing is sent and nothing is pretended.
    /// </summary>
    public async Task RunOnceAsync(CancellationToken cancellationToken = default)
    {
        DeliveredLastRun = 0;

        string? text = _textProvider();
        if (string.IsNullOrWhiteSpace(text)) return;

        DeliveredLastRun = await _broadcast(text);
    }

    private async Task RunLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            using PeriodicTimer timer = new(TimeSpan.FromSeconds(IntervalSeconds));
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    await RunOnceAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "[NOTICE-011] periodic broadcast tick failed — loop continues");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // normal shutdown path
        }
    }

    /// <summary>Stops the loop and waits for the in-flight tick to finish. Safe when never started.</summary>
    public async Task StopAsync()
    {
        if (_cts is null) return;

        _cts.Cancel();
        if (_loop is not null)
        {
            try
            {
                await _loop;
            }
            catch
            {
                // the loop's own handlers cover exceptions; a second cancellation is benign
            }
        }

        _cts.Dispose();
        _cts = null;
        _loop = null;
        IntervalSeconds = 0;
    }
}
