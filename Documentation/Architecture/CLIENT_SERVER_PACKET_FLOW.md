# CLIENT_SERVER_PACKET_FLOW.md

> Required by `AGENT.md` §15 (architecture deliverables). Covers the §4.5 packet/protocol audit.
> Status: **DRAFT v1 (2026-12-27)** — runtime-path descriptions below are verified from the DuckSoup checkout; payload-level protocol verification and extension-opcode design are pending.

---

## 1. Filter runtime packet path (verified in DuckSoup `main` @ `0919317`)

DuckSoup is a **fake/proxy server** implementation: the client connects to DuckSoup listeners, which proxy to the real backend services and can inspect, modify, or block every packet.

| Aspect | Evidence |
|---|---|
| Service model (Gateway/Agent/Download) | `ducksoup/API/Database/DuckSoup/Service.cs` (Name, RemotePort, BindPort, ByteLimitation, AutoStart, Local/Remote/Spoof machine FKs); `ServerManager` wires fake servers from the `Service` table — `ducksoup/DuckSoup/Library/Server/ServerManager.cs` |
| Transport | `NetCoreServer`-based async sessions (`SilkroadSecurityAPI.csproj` PackageReference `NetCoreServer 8.0.7`); crypto per `SilkroadSecurityAPI/Blowfish.cs` |
| Session lifecycle | `ducksoup/DuckSoup/Library/Session/DuckSession.cs`, `FakeSession.cs`, `FakeClient.cs` (warnings observed in build log confirm these files are on the hot path) |
| Typed packet pipeline | Packet classes under `ducksoup/PacketLibrary/VSRO188/{Gateway,Download,Agent}` and `ISRO_R/`; each declares opcode in its constructor, e.g. `SERVER_GATEWAY_LOGIN_RESPONSE() : base(0xA102)` with `FromDirection/ToDirection` and typed `Read()`/payload fields |
| Plugin packet hooks | `IServerManager.RegisterModuleHandler<T>(ServerType, handler)` / `UnregisterClientHandler<T>` — verified by `plugins/IPLimit/IPLimit.cs` (`SERVER_GATEWAY_LOGIN_RESPONSE` handler returning `data.Status = 100; data.ResultType = PacketResultType.Disconnect`) |
| Packet results | `PacketResultType` (observed: `Disconnect`) — filter-side decisions are expressed as modified packet results |
| Session tracking | `ISharedObjects.AgentSessions` collection used for IP counting in IPLimit — cross-service shared state exists |
| Events | `EventManager`/`EventFactory.Publish(name, params)` used by sessions (warnings in build log); plugins implement event modules (`plugins/ExampleEvent/`) |
| Command loop | `CommandManager.StartCommandLoop()` in `ducksoup/DuckSoup/Program.cs`; plugins register commands via `IPlugin.RegisterCommands()` → `InternalPluginCommand` grouping (`DuckSoup/Library/Plugins/PluginManager.cs`) |
| Plugin loading | `McMaster.NETCore.Plugins` loader in `PluginManager.cs`; plugin folder contract `plugin.json` (`MainLibrary`, `AutoStart`) documented in `plugins/Web/WebAPI/README.md` |
| DB access on packet path | `DatabaseHelper.GetSettingOrDefault` does synchronous EF query + `SaveChanges` on first miss (`API/Database/DatabaseHelper.cs`) — **hot-path risk to track** (AGENT.md §15.3 forbids repeated DB lookups per packet) |

Threading notes: `Program.cs` sets `ThreadPool.SetMinThreads(500, 500)`; per-packet handlers are `async Task<Packet>` delegates. Queue/backpressure behavior inside `DuckSession`/`FakeSession` still needs dedicated profiling before any throughput claim (AGENT.md §11.3).

## 2. Opcode inventory and cross-check (evidence: 2026-12-27)

Method (reproducible): `/home/user/workspace/audit/tools/opcode_crosscheck.py` — extracts every `: base(0x…)` opcode declaration from `ducksoup/PacketLibrary/**.cs` and cross-references the OpenVSRO `docs/native-intelligence` catalog (`inventory/opcodes_gm_smc.json`, 461 source-extracted opcodes, retrieved at commit `47fe999f`, classification `REFERENCE_DERIVED` — see [`Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md`](../Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md) §3.1).

| Metric | Value |
|---|---|
| DuckSoup-declared opcodes (PacketLibrary) | **423** |
| OpenVSRO catalog opcodes | **461** |
| Overlap (both sides) | **177** |
| DuckSoup-only declarations | 246 (many are generic placeholders `SERVER_OnXXXX`/`CLIENT_UNKNOWN`) |
| Catalog-only (not declared in DuckSoup) | 284 |

Full machine-readable result: `/home/user/workspace/audit/opcode_crosscheck_2026-12-27.json`.

**Semantic spot-checks (naming alignment, from the matched set):**

| Opcode | DuckSoup class | Catalog symbol | Verdict |
|---|---|---|---|
| `0x7034` | `CLIENT_INVENTORY_OPERATION` | `OPCODE_ITEM_OPERATION` | aligned |
| `0x70B1` | `CLIENT_STALL_CREATE` | `OPCODE_STALL_OPEN` | aligned |
| `0x7081` | `CLIENT_EXCHANGE_START_REQUEST` | `OPCODE_EXCHANGE_REQUEST` | aligned |
| `0x7150` | `CLIENT_ALCHEMY_REINFORCE` | `OPCODE_REINFORCE` | aligned |
| `0x705A` | `CLIENT_TELEPORT_USE_REQUEST` | `OPCODE_TELEPORT` | aligned |
| `0x7060` | `CLIENT_PARTY_CREATE_REQUEST` | `OPCODE_PARTY_CREATE` | aligned |
| `0x7074` | `CLIENT_CHARACTER_ACTION_REQUEST` | `OPCODE_ITEM_ACTION` | aligned |
| `0x70EA` | `CLIENT_GUIDE` | `OPCODE_GUIDE_SHOWN_MASK` | aligned |
| `0x7010` | `CLIENT_OPERATOR_COMMAND` | `SC_OP_CHANGE_SHARD_DATA_REQ` | aligned (GM/operator surface) |
| `0x2322` | `SERVER_GATEWAY_LOGIN_IBUV_CHALLENGE` | `GATEWAY_MSG_CONFIRM_CODE / IBUV_MSG_IMAGE_TO_USER` | aligned (CAPTCHA path — relevant to `ReplaceCaptcha` plugin) |

**Interpretation (with confidence labels):**

- `REFERENCE_DERIVED` (strong): DuckSoup's declared opcode set is consistent with the vSRO protocol family extracted from OpenVSRO source. This **does not** prove payload compatibility — byte-level structure checks against `SilkroadDoc` and real client/server captures remain outstanding.
- `UNKNOWN`: the 284 catalog-only opcodes are mostly S2C notification flows (e.g. `0x0Cxx GAME_NOTIFY_*` family). DuckSoup as a proxy forwards undeclared opcodes by default; they are **extension surface** (custom notifications, unique-appear/kill events, Web-Interface-style flows), not automatically defects. Any product feature reusing them must add typed packet classes + tests.
- `UNKNOWN`: the 246 DuckSoup-only declarations include generic `SERVER_OnXXXX` placeholder classes that must eventually be either typed (real structure) or documented as pass-through.

## 2.4 Client-side opcode composition (added: SRO_DevKit §21 deepening pass, 2026-12-27)

`SRO_DevKit`/`ClientLib/src/SRO_MSG_DEF.h` composes client message IDs as `id | direction-mask` (`SAFE_DEFINE_MSGID`): `REQMSG = 0x7000`, `ACKMSG = 0xB000`, `DUMMYMASK = 0x3000`. Verified defines vs DuckSoup PacketLibrary (from `audit/opcode_crosscheck_2026-12-27.json`):

| DevKit define | Composition | DuckSoup class (matched) | OpenVSRO catalog name |
|---|---|---|---|
| `SR_SPECIAL_COMMAND_REQ` | `0x0010 \| 0x7000` = `0x7010` | `CLIENT_OPERATOR_COMMAND` | `SC_OP_CHANGE_SHARD_DATA_REQ` |
| `SR_SPECIAL_COMMAND_ACK` | `0x0010 \| 0xB000` = `0xB010` | `SERVER_OnB010` | `SC_OP_CHANGE_SHARD_DATA_ACK` |
| `SR_CHAT_REQ` | `0x0025 \| 0x7000` = `0x7025` | `CLIENT_CHAT_REQUEST` | — |
| `SR_CHAT_ACK` | `0x0025 \| 0xB000` = `0xB025` | `SERVER_CHAT_RESPONSE` | — |

Semantic alignment confirms the client uses the same C→S `0x7000`/S→C `0xB000` ID structure DuckSoup already models. Client-side dispatch: `CNetProcessIn/Second/Third::RegisterPacketHandlers` (patched in via `0x0084c9bf`/`0x00898656`/`0x008a4876`) bind per-opcode `On*` handlers; `NEWMSG/SENDMSG` + `IsOpcodeSupported` is the client→server send path. **Rule for new product action packets**: assign the id+mask composition (`0x7xxx` client request), run the collision check, add the DuckSoup typed class + handler, and register it in the `CNetProcessIn`-style interception on the client side.

## 3. Extension constraints for future feature packets (from AGENT.md §8/§12/§16)

1. Custom authenticated actions (menu/SQL-action buttons) must be new opcodes/identifiers **checked for collisions** against both inventories above (423 DuckSoup + 461 catalog) before assignment.
2. Client never executes SQL; client sends action id + validated args; backend resolves allowlisted op, authorizes, executes parameterized SQL or GameServer action, and audits (AGENT.md §8).
3. All new packets: typed classes in PacketLibrary (following existing `Read()`/field conventions), direction properties set, length/payload validation, session-state checks, and unit tests with serialized fixtures.
4. vSRO-ServerAddon action queue (`SRO_VT_SHARD.dbo._ExeGameServer`) is the existing authoritative-execution path (see `DATABASE_AUDIT.md`); AGENT.md §2.1 requires auditing its concurrency/transaction semantics before extending rather than assuming SQL polling is the final architecture.

## 4. Outstanding verification (tracked)

- [ ] Byte-level payload verification of the 177 matched opcodes against DuckSoup typed classes.
- [ ] SilkroadDoc cross-check for the 284 catalog-only opcodes relevant to planned features.
- [ ] Classify all 246 DuckSoup-only declarations (typed vs pass-through placeholder).
- [ ] Capture real client↔server traffic on a staging environment to confirm direction/state machines (requires Windows game environment — currently blocked; see `REPOSITORY_AUDIT.md` §7).
- [ ] Opcode-collision check sign-off before any new product opcode is assigned.
