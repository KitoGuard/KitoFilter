using Platform.Contracts;

namespace Platform.DuckSoup;

/// <summary>
/// In-memory ActionRequest state machine (contracts-v1 ActionRequestStatus) with
/// idempotency-key deduplication. Persistence into filter.ActionRequest is blocked (B-2)
/// and NOT simulated — every transition is logged so no result is silently claimed.
/// The handler delegate is provided by the owning feature module; authorization is
/// external (operator/panel) and must happen before execution.
/// </summary>
public sealed class ActionRequestTracker
{
    public const int DefaultMaxAttempts = 3;

    private readonly Dictionary<string, string> _idempotencyIndex = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ActionRequestRecord> _requests = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ActionContract> _contracts = new(StringComparer.Ordinal);

    /// <summary>Executes authorized requests. Returns true only on real success.</summary>
    public Func<ActionRequestRecord, CancellationToken, Task<bool>>? Handler { get; set; }

    public int MaxAttempts { get; set; } = DefaultMaxAttempts;

    public int ContractCount => _contracts.Count;

    public bool TryRegisterContract(ActionContract contract)
    {
        if (contract is null) return false;
        if (string.IsNullOrWhiteSpace(contract.ActionId)) return false;
        if (!FeatureId.IsValid(contract.FeatureId)) return false;
        if (contract.MinArgs < 0 || contract.MaxArgs < contract.MinArgs) return false;
        if (_contracts.ContainsKey(contract.ActionId)) return false;

        _contracts[contract.ActionId] = contract;
        return true;
    }

    public ActionContract? FindContract(string actionId)
    {
        return _contracts.TryGetValue(actionId, out ActionContract? contract) ? contract : null;
    }

    /// <summary>Creates a Pending request. Repeated idempotency keys return the existing record without re-execution.</summary>
    public ActionRequestRecord Submit(string idempotencyKey, string actionId, string[] args)
    {
        lock (_idempotencyIndex)
        {
            if (_idempotencyIndex.TryGetValue(idempotencyKey, out string? existingId))
                return _requests[existingId];

            ActionContract? contract = FindContract(actionId);
            var record = new ActionRequestRecord
            {
                Id = "act-" + Guid.NewGuid().ToString("N"),
                IdempotencyKey = idempotencyKey,
                ActionId = actionId,
                Args = args,
                Contract = contract,
                Status = ActionRequestStatus.Pending,
                CreatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedAtUtc = DateTimeOffset.UtcNow,
            };

            if (contract is null)
                record.Reject("Unknown action id.");

            _requests[record.Id] = record;
            _idempotencyIndex[idempotencyKey] = record.Id;
            return record;
        }
    }

    public bool TryAuthorize(string requestId)
    {
        ActionRequestRecord? record = Find(requestId);
        if (record is null) return false;
        return record.Transition(ActionRequestStatus.Authorized);
    }

    public bool TryReject(string requestId, string reason)
    {
        ActionRequestRecord? record = Find(requestId);
        if (record is null) return false;
        record.Reject(reason);
        return true;
    }

    /// <summary>
    /// Executes an Authorized request: Authorized → Executing → Succeeded | Failed → (retry from Failed) → DeadLettered.
    /// </summary>
    public async Task<bool> TryExecuteAsync(string requestId, CancellationToken cancellationToken)
    {
        ActionRequestRecord? record = Find(requestId);
        if (record is null || record.Contract is null) return false;
        if (record.Status is not (ActionRequestStatus.Authorized or ActionRequestStatus.Failed)) return false;
        if (record.Args.Length < record.Contract.MinArgs || record.Args.Length > record.Contract.MaxArgs)
        {
            record.Reject("Argument count out of contract bounds.");
            return false;
        }

        if (Handler is null)
        {
            record.Fail("No handler configured.");
            return false;
        }

        record.Transition(ActionRequestStatus.Executing);
        bool success;
        bool failureRecorded = false;
        try
        {
            success = await Handler(record, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            record.Fail("Cancelled.");
            throw;
        }
        catch (Exception ex)
        {
            record.Fail(ex.Message);
            failureRecorded = true;
            success = false;
        }

        if (success)
        {
            record.Transition(ActionRequestStatus.Succeeded);
            return true;
        }

        if (!failureRecorded)
            record.Fail("Handler returned false.");
        return false;
    }

    public ActionRequestRecord? Find(string requestId)
    {
        return _requests.TryGetValue(requestId, out ActionRequestRecord? record) ? record : null;
    }

    public IReadOnlyCollection<ActionRequestRecord> All => _requests.Values;
}

public sealed class ActionRequestRecord
{
    public required string Id { get; init; }
    public required string IdempotencyKey { get; init; }
    public required string ActionId { get; init; }
    public required string[] Args { get; init; }
    public ActionContract? Contract { get; init; }

    public ActionRequestStatus Status { get; internal set; } = ActionRequestStatus.Pending;
    public int Attempts { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset UpdatedAtUtc { get; internal set; }
    public string? Reason { get; private set; }

    internal bool Transition(ActionRequestStatus target)
    {
        bool allowed = (Status, target) switch
        {
            (ActionRequestStatus.Pending, ActionRequestStatus.Authorized) => true,
            (ActionRequestStatus.Authorized, ActionRequestStatus.Executing) => true,
            (ActionRequestStatus.Executing, ActionRequestStatus.Succeeded) => true,
            (ActionRequestStatus.Executing, ActionRequestStatus.Failed) => true,
            (ActionRequestStatus.Failed, ActionRequestStatus.Executing) => true,   // retry
            (ActionRequestStatus.Failed, ActionRequestStatus.DeadLettered) => true, // attempts exhausted
            _ => false,
        };

        if (!allowed) return false;

        Status = target;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        if (target == ActionRequestStatus.Executing) Attempts++;
        return true;
    }

    internal void Fail(string reason)
    {
        Reason = reason;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        if (!Transition(ActionRequestStatus.Failed)) return;
        if (Attempts >= ActionRequestTracker.DefaultMaxAttempts)
            Transition(ActionRequestStatus.DeadLettered);
    }

    internal void Reject(string reason)
    {
        if (Status is ActionRequestStatus.Succeeded or ActionRequestStatus.DeadLettered) return;
        Status = ActionRequestStatus.Rejected;
        Reason = reason;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
