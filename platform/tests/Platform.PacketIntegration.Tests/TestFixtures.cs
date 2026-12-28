using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using API.Database.DuckSoup;
using API.Server;
using PacketLibrary.Handler;
using Platform.Contracts;
using SilkroadSecurityAPI;
using SilkroadSecurityAPI.Message;

namespace Platform.PacketIntegration.Tests;

// All models in this file are TEST ONLY. No production/test listener or fallback is deployed.
internal sealed class ManualClock : TimeProvider
{
    private long _ticks;
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() => Interlocked.Read(ref _ticks);
    public override DateTimeOffset GetUtcNow() => new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero).AddTicks(GetTimestamp());
    public void Advance(double seconds) => Interlocked.Add(ref _ticks, (long)(seconds * TimeSpan.TicksPerSecond));
    public void Regress(double seconds) => Advance(-seconds);
}
internal sealed class TestSession : ISession
{
    public Guid Guid { get; } = Guid.NewGuid();
    public IPEndPoint? RemoteEndPoint => null;
    private readonly ConcurrentDictionary<string, object> _data = new();
    public int ClientPackets, ServerPackets, Disconnects;
    public Task SendToClient(Packet packet) { ClientPackets++; return Task.CompletedTask; }
    public Task SendToServer(Packet packet) { ServerPackets++; return Task.CompletedTask; }
    public Task QueueToClient(Packet packet) => throw new NotSupportedException();
    public Task QueueToServer(Packet packet) => throw new NotSupportedException();
    public ISecurity GetServerSecurity() => throw new NotSupportedException();
    public ISecurity GetClientSecurity() => throw new NotSupportedException();
    public Task TransferToClient() => Task.CompletedTask;
    public Task TransferToServer() => Task.CompletedTask;
    public Task Disconnect() { Disconnects++; return Task.CompletedTask; }
    public Task Disconnect(string reason) => Disconnect();
    public ISession GetData<T>(string key, out T value, T defaultValue) { value = _data.TryGetValue(key, out object? x) ? (T)x : defaultValue; return this; }
    public ISession SetData<T>(string key, T value) { _data[key] = value!; return this; }
    public ISession HasData(string key, out bool value) { value = _data.ContainsKey(key); return this; }
    public ISession RemoveData(string key) { _data.TryRemove(key, out _); return this; }
    public ConcurrentDictionary<string, object> GetRawSessionData() => _data;
}
internal sealed class TestAgentServer : IAsyncServer
{
    public Service Service { get; init; } = new() { ServiceId = 1, Name = "TEST-ONLY-Agent", ServerType = API.ServerType.AgentServer };
    public bool Exit { get; set; }
    public bool Started => true; // test fixture, not a listener/binary-runtime claim
    public TcpListener _tcpServer { get; set; } = new(IPAddress.Loopback, 0);
    public IPacketHandler PacketHandler { get; set; } = new PacketHandler([], []);
    public IPEndPoint RemoteEndPoint { get; set; } = new(IPAddress.Loopback, 0);
    public void AddSession(ISession session) { }
    public void RemoveSession(ISession session) { }
    public Task Start() => throw new NotSupportedException("Test fixture never starts a game listener.");
    public Task OnAccept(Task<TcpClient> task) => throw new NotSupportedException();
    public void Dispose() => _tcpServer.Stop();
}
internal sealed class TestPersistence : IPersistence, ISettingPersistenceReader, ISecurityAuditPersistence
{
    public bool IsAvailable => true;
    public bool ReadFails, SettingFails, AuditFails, BlockAudit;
    public readonly TaskCompletionSource AuditEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public readonly TaskCompletionSource AuditRelease = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public List<SettingSnapshot> Saved { get; } = new();
    public ConcurrentBag<(SecurityAuditEvent Audit, int Customer, Guid Installation)> Audits { get; } = new();
    public Task<IReadOnlyList<SettingSnapshot>> LoadSettingSnapshotsAsync(string feature, string scopeType, string scopeId, CancellationToken ct)
        => ReadFails ? throw new InvalidOperationException("test-only hydration failure") : Task.FromResult<IReadOnlyList<SettingSnapshot>>(Saved.ToArray());
    public Task<PersistenceOutcome> SaveSettingSnapshotAsync(SettingDescriptor d, SettingSnapshot s, string type, string id, CancellationToken ct)
        => Task.FromResult(SettingFails ? PersistenceOutcome.Fail("test-only failed save") : PersistenceOutcome.Ok());
    public Task<PersistenceOutcome> SaveActionRequestAsync(ActionRequestSnapshot request, CancellationToken ct) => Task.FromResult(PersistenceOutcome.Ok());
    public async Task<PersistenceOutcome> SaveSecurityAuditAsync(SecurityAuditEvent audit, int customerId, Guid installationId, CancellationToken ct)
    {
        AuditEntered.TrySetResult();
        if (BlockAudit) await AuditRelease.Task.WaitAsync(ct);
        if (AuditFails) throw new InvalidOperationException("test-only audit failure");
        Audits.Add((audit, customerId, installationId)); return PersistenceOutcome.Ok();
    }
}
