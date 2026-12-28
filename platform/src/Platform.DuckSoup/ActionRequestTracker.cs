using Platform.Contracts;
using Serilog;

namespace Platform.DuckSoup;

/// <summary>
/// Local action lifecycle, NOT an authentication/RBAC boundary or durable exactly-once game queue.
/// Trusted callers must authorize before TryAuthorize. One executor per record; payloads are
/// copied; retry bound is captured at submission; optional persistence writes are ordered.
/// </summary>
public sealed class ActionRequestTracker
{
    public const int DefaultMaxAttempts = 3;
    private readonly object _gate = new();
    private readonly Dictionary<string, string> _index = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ActionRequestRecord> _requests = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ActionContract> _contracts = new(StringComparer.Ordinal);
    private Task _saveTail = Task.CompletedTask;
    private int _maxAttempts = DefaultMaxAttempts;
    public Func<ActionRequestRecord, CancellationToken, Task<bool>>? Handler { get; set; }
    public IPersistence? Sink { get; set; }
    public string PrincipalId { get; set; } = "filter-module";
    public int MaxAttempts
    {
        get { lock (_gate) return _maxAttempts; }
        set { if (value is < 1 or > 10) throw new ArgumentOutOfRangeException(nameof(value)); lock (_gate) _maxAttempts = value; }
    }
    public int ContractCount { get { lock (_gate) return _contracts.Count; } }

    public bool TryRegisterContract(ActionContract contract)
    {
        if (contract is null || string.IsNullOrWhiteSpace(contract.ActionId) || !FeatureId.IsValid(contract.FeatureId)
            || contract.MinArgs < 0 || contract.MaxArgs < contract.MinArgs) return false;
        lock (_gate) return _contracts.TryAdd(contract.ActionId, contract);
    }
    public ActionContract? FindContract(string actionId)
    { lock (_gate) return _contracts.TryGetValue(actionId, out var contract) ? contract : null; }

    /// <summary>Legacy trusted-module key space; not suitable as a tenant authorization boundary.</summary>
    public ActionRequestRecord Submit(string idempotencyKey, string actionId, string[] args)
        => SubmitCore(idempotencyKey, idempotencyKey, actionId, args, PrincipalId);

    /// <summary>Tenant/principal-bound local key; conflicting re-use is rejected, never silently re-executed.</summary>
    public ActionRequestRecord SubmitScoped(string scope, string principal, string idempotencyKey, string actionId, string[] args)
    {
        if (string.IsNullOrWhiteSpace(scope) || string.IsNullOrWhiteSpace(principal)) throw new ArgumentException("Scope and trusted principal are required.");
        string indexKey = scope + "\0" + principal + "\0" + idempotencyKey;
        lock (_gate)
        {
            if (_index.TryGetValue(indexKey, out var id))
            {
                var old = _requests[id];
                if (old.ActionId != actionId || !old.Args.SequenceEqual(args, StringComparer.Ordinal))
                    throw new InvalidOperationException("Idempotency key conflicts with an earlier payload.");
                return old;
            }
            return SubmitCore(indexKey, "cmp-" + Guid.NewGuid().ToString("N"), actionId, args, principal);
        }
    }

    private ActionRequestRecord SubmitCore(string indexKey, string storedKey, string actionId, string[] args, string principal)
    {
        if (string.IsNullOrWhiteSpace(indexKey) || indexKey.Length > 512 || args is null) throw new ArgumentException("Invalid action input.");
        lock (_gate)
        {
            if (_index.TryGetValue(indexKey, out var existing)) return _requests[existing];
            var record = new ActionRequestRecord
            {
                Id = "act-" + Guid.NewGuid().ToString("N"), IdempotencyKey = storedKey, ActionId = actionId,
                Args = args, PrincipalId = principal, Contract = FindContract(actionId), MaxAttempts = _maxAttempts,
                CreatedAtUtc = DateTimeOffset.UtcNow, UpdatedAtUtc = DateTimeOffset.UtcNow,
            };
            if (record.Contract is null) record.Reject("Unknown action id.");
            _requests.Add(record.Id, record);
            _index.Add(indexKey, record.Id);
            Notify(record);
            return record;
        }
    }

    public bool TryAuthorize(string requestId)
    {
        var record = Find(requestId);
        if (record is null) return false;
        lock (record.Gate)
        {
            if (!record.Transition(ActionRequestStatus.Authorized)) return false;
            Notify(record);
            return true;
        }
    }
    public bool TryReject(string requestId, string reason)
    {
        var record = Find(requestId);
        if (record is null) return false;
        lock (record.Gate)
        {
            if (!record.Reject(reason)) return false;
            Notify(record);
            return true;
        }
    }

    public async Task<bool> TryExecuteAsync(string requestId, CancellationToken cancellationToken)
    {
        var record = Find(requestId);
        if (record is null) return false;
        Func<ActionRequestRecord, CancellationToken, Task<bool>>? handler;
        lock (record.Gate)
        {
            if (record.Contract is null || record.Status is not (ActionRequestStatus.Authorized or ActionRequestStatus.Failed)) return false;
            if (record.Args.Length < record.Contract.MinArgs || record.Args.Length > record.Contract.MaxArgs)
            { record.Reject("Argument count out of contract bounds."); Notify(record); return false; }
            cancellationToken.ThrowIfCancellationRequested();
            if (!record.Transition(ActionRequestStatus.Executing)) return false;
            handler = Handler;
            Notify(record); // Executing must be visible before the handler begins.
        }
        bool success = false;
        string failure = "Handler returned false.";
        try
        {
            if (handler is null) failure = "No handler configured.";
            else success = await handler(record, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            lock (record.Gate) { record.Fail("Cancelled."); Notify(record); }
            throw;
        }
        catch (Exception ex) { failure = ex.GetType().Name; }
        lock (record.Gate)
        {
            if (success) success = record.Transition(ActionRequestStatus.Succeeded);
            else record.Fail(failure);
            Notify(record);
            return success;
        }
    }
    public ActionRequestRecord? Find(string id)
    { lock (_gate) return _requests.TryGetValue(id, out var record) ? record : null; }
    public IReadOnlyCollection<ActionRequestRecord> All { get { lock (_gate) return _requests.Values.ToArray(); } }
    internal Task WhenSavesCompleteAsync() { lock (_gate) return _saveTail; }

    private void Notify(ActionRequestRecord record)
    {
        var sink = Sink;
        if (sink is null || !sink.IsAvailable) return;
        var snapshot = record.ToSnapshot(record.PrincipalId);
        lock (_gate)
        {
            Task previous = _saveTail;
            _saveTail = Task.Run(async () =>
            {
                await previous;
                try
                {
                    var outcome = await sink.SaveActionRequestAsync(snapshot, CancellationToken.None);
                    if (!outcome.Succeeded && !outcome.Skipped) Log.Warning("[persistence] action {0} save failed", record.Id);
                }
                catch (Exception ex) { Log.Warning("[persistence] action save failed ({0})", ex.GetType().Name); }
            });
        }
    }
}

public sealed class ActionRequestRecord
{
    internal object Gate { get; } = new();
    private string[] _args = [];
    private ActionRequestStatus _status = ActionRequestStatus.Pending;
    public required string Id { get; init; }
    public required string IdempotencyKey { get; init; }
    public required string ActionId { get; init; }
    public required string[] Args { get => (string[])_args.Clone(); init => _args = (string[])value.Clone(); }
    public string PrincipalId { get; init; } = "filter-module";
    public ActionContract? Contract { get; init; }
    public int MaxAttempts { get; init; } = ActionRequestTracker.DefaultMaxAttempts;
    public ActionRequestStatus Status { get { lock (Gate) return _status; } }
    public int Attempts { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset UpdatedAtUtc { get; internal set; }
    public string? Reason { get; private set; }
    public ActionRequestSnapshot ToSnapshot(string principalId)
    {
        lock (Gate)
        {
            Guid id = Guid.Parse(Id[4..]);
            return new ActionRequestSnapshot(id, IdempotencyKey, ActionId, principalId, Args, Status, Attempts,
                CreatedAtUtc, Status is ActionRequestStatus.Succeeded or ActionRequestStatus.Failed or ActionRequestStatus.DeadLettered ? UpdatedAtUtc : null,
                Status == ActionRequestStatus.DeadLettered ? Reason : null);
        }
    }
    internal bool Transition(ActionRequestStatus target)
    {
        bool allowed = (Status, target) switch
        {
            (ActionRequestStatus.Pending, ActionRequestStatus.Authorized) => true,
            (ActionRequestStatus.Authorized or ActionRequestStatus.Failed, ActionRequestStatus.Executing) => Attempts < MaxAttempts,
            (ActionRequestStatus.Executing, ActionRequestStatus.Succeeded or ActionRequestStatus.Failed) => true,
            (ActionRequestStatus.Failed, ActionRequestStatus.DeadLettered) => true,
            _ => false,
        };
        if (!allowed) return false;
        _status = target;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        if (target == ActionRequestStatus.Executing) Attempts++;
        return true;
    }
    internal void Fail(string reason)
    {
        Reason = reason;
        if (Transition(ActionRequestStatus.Failed) && Attempts >= MaxAttempts) Transition(ActionRequestStatus.DeadLettered);
    }
    internal bool Reject(string reason)
    {
        if (Status is ActionRequestStatus.Executing or ActionRequestStatus.Succeeded or ActionRequestStatus.Rejected or ActionRequestStatus.DeadLettered) return false;
        _status = ActionRequestStatus.Rejected;
        Reason = reason;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        return true;
    }
}
