using System.Text.Json;
using Platform.Contracts;
using Serilog;

namespace Platform.DuckSoup;

/// <summary>
/// In-memory ActionRequest state machine (contracts-v1 ActionRequestStatus) with
/// idempotency-key deduplication. When a persistence Sink is configured every transition
/// is written through to filter.ActionRequest (failures logged, never hidden); without one
/// records stay volatile — callers must report that honestly (blocker B-2 until staging).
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

    /// <summary>Write-through target. Null/unavailable = volatile records (logged by FeatureModuleBase).</summary>
    public IPersistence? Sink { get; set; }

    /// <summary>Identity recorded for persistence (who submitted — console, panel, module).</summary>
    public string PrincipalId { get; set; } = "filter-module";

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
            Notify(record);
            return record;
        }
    }

    public bool TryAuthorize(string requestId)
    {
        ActionRequestRecord? record = Find(requestId);
        if (record is null) return false;
        bool changed = record.Transition(ActionRequestStatus.Authorized);
        if (changed) Notify(record);
        return changed;
    }

    public bool TryReject(string requestId, string reason)
    {
        ActionRequestRecord? record = Find(requestId);
        if (record is null) return false;
        record.Reject(reason);
        Notify(record);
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
            Notify(record);
            return false;
        }

        if (Handler is null)
        {
            record.Fail("No handler configured.");
            Notify(record);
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
            Notify(record);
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
            Notify(record);
            return true;
        }

        if (!failureRecorded)
            record.Fail("Handler returned false.");
        Notify(record);
        return false;
    }

    public ActionRequestRecord? Find(string requestId)
    {
        return _requests.TryGetValue(requestId, out ActionRequestRecord? record) ? record : null;
    }

    public IReadOnlyCollection<ActionRequestRecord> All => _requests.Values;

    private readonly List<Task> _inFlightSaves = new();

    /// <summary>Awaits all in-flight write-through saves (test/tooling drain; runtime never blocks).</summary>
    internal Task WhenSavesCompleteAsync()
    {
        Task[] tasks;
        lock (_inFlightSaves)
        {
            tasks = _inFlightSaves.Where(t => !t.IsCompleted).ToArray();
        }

        return Task.WhenAll(tasks);
    }

    private void Notify(ActionRequestRecord record)
    {
        IPersistence? sink = Sink;
        if (sink is null || !sink.IsAvailable) return;

        ActionRequestSnapshot snapshot = record.ToSnapshot(PrincipalId);
        Task save = Task.Run(async () =>
        {
            try
            {
                PersistenceOutcome outcome = await sink.SaveActionRequestAsync(snapshot, CancellationToken.None);
                if (!outcome.Succeeded && !outcome.Skipped)
                    Log.Warning("[persistence] action {0} save failed: {1}", record.Id, outcome.Error);
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "[persistence] action {0} save threw", record.Id);
            }
        });

        lock (_inFlightSaves)
        {
            _inFlightSaves.Add(save);
            if (_inFlightSaves.Count > 256) _inFlightSaves.RemoveAll(t => t.IsCompleted);
        }
    }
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

    public ActionRequestSnapshot ToSnapshot(string principalId)
    {
        Guid requestId = Guid.TryParse(Id.Length > 4 ? Id[4..] : Id, out Guid parsed) ? parsed : Guid.NewGuid();
        return new ActionRequestSnapshot(
            requestId,
            IdempotencyKey,
            ActionId,
            principalId,
            Args,
            Status,
            Attempts,
            CreatedAtUtc,
            Status is ActionRequestStatus.Succeeded or ActionRequestStatus.Failed or ActionRequestStatus.DeadLettered ? UpdatedAtUtc : null,
            Status == ActionRequestStatus.DeadLettered ? Reason : null);
    }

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
