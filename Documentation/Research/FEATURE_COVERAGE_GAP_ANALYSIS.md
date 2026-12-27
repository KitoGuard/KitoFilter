# FEATURE_COVERAGE_GAP_ANALYSIS.md

> Required by `AGENT.md` §15 (research deliverables) / §11 (gap analysis content).
> Status: **DRAFT v1 (2026-12-27)** — first evidence-based pass. The full Feature Catalog (`AGENT.md` §6, 150–250+ normalized rows) and the vendor comparison are **not yet produced**; this file records what can already be said with evidence and labels the rest honestly.

---

## 1. Method

- **Internal capability baseline**: what the four foundation repos actually implement (verified by source/build audit — `Documentation/Engineering/REPOSITORY_AUDIT.md`).
- **Protocol coverage baseline**: DuckSoup's declared opcode surface vs the OpenVSRO `docs/native-intelligence` catalog (`REFERENCE_DERIVED`, see `Documentation/Architecture/CLIENT_SERVER_PACKET_FLOW.md` §2): **423 declared / 177 overlapping / 284 catalog-only**.
- **Platform-capability baseline**: OpenVSRO's `25-FEATURE-CATALOG.md` (46 verified rows: CORE/SERVER/CHAR/ITEM/COMBAT/AI/NPC/QUEST/EVENT/SOCIAL/ECON/GM/CLIENT/SMC) used as a reference map of what stock vSRO 1.188 servers already do natively — i.e. where a filter must *integrate*, not reimplement.
- **Commercial baseline**: MaxiGuard / VSROPlus / vSroMax / X9 / Umbrella / wFilter / Venom7x inventories carried in `AGENT.md` §15 — **`PENDING_RECHECK`** (§15.15 re-verification not yet performed), so no vendor row in this file claims `documented` status yet.

## 2. Coverage snapshot (evidence-based)

| Domain | Existing support (verified) | Gap class |
|---|---|---|
| Packet proxy runtime (Gateway/Agent/Download) | DuckSoup service model + typed packets + plugin hooks (`E`) | S2C coverage: 284 catalog opcodes undeclared (forwarded by default) — typed classes needed per feature |
| Security primitives | IPLimit (IP count + disconnect) `E`; ReplaceCaptcha present (depth unverified `?`); DuckSoup JWT auth for panels `E` | opcode deny/cooldown rules, packet-rate limits, HWID/PC limits, clientless policy, bans → `MISSING` |
| Web/panel backend | WebApiPlugin: services CRUD, sessions, packets send, machines, audit, roles, rate limit, metrics, events `E` (per its README + routes) | Customer Management Panel & Central Admin Panel frontends + tenant isolation + licensing → `MISSING` |
| Product Filter DB | 5 core tables (Event/GlobalSetting/Machine/Service/User) + plugin AuditEntry/CorsOrigin `E` | feature registry/state, activation modes, tenants/licensing, idempotent action queue → `MISSING` |
| Authoritative server actions | `_ExeGameServer` action queue + memory patches + unique hooks `E` | concurrency/idempotency hardening + auth layering `P` |
| Scheduling/automation | Quartz in core `E`; ExampleEvent lifecycle `E` | generic schedule/task engine exposure + persistence `P` |
| Native client UI | SRO_DevKit framework + 2 worked examples (IFflorian0, NIFKyuubi09) + imgui debug tooling `E` (buildability blocked here) | product menu/side icons/windows/assets pipeline → `MISSING` (deep §21 audit pending) |
| In-game systems (titles, chest, attendance, rankings, events, job rules, region rules, alchemy rates…) | `MISSING` in all four repos — commercial-market scope (AGENT.md §15) | future feature work, gated by catalog |
| Macro/bot & auto-login families | present in market claims only | **excluded from default scope** per AGENT.md §15.17 decision gate (`CONDITIONAL`, requires explicit review) |

## 3. Known capability gaps requiring engine-level work (from the cross-check)

1. **Typed S2C packets for event/notification families** (e.g. `0x0Cxx GAME_NOTIFY_*` from the catalog) — required before any feature can *filter or augment* those flows rather than just forwarding them.
2. **246 DuckSoup-only declarations** include generic `SERVER_OnXXXX` placeholders — must be typed or explicitly documented as pass-through to make the filter's contract auditable.
3. **Plugin-facing rule surface**: DuckSoup exposes handler registration but no declarative rule/cooldown/ban API yet — needed by most SEC/NET/RULE features.
4. **No local flow from core API changes to plugins** (NuGet version drift, B-4) — plugin development against local core must be fixed (local feed or ProjectReference strategy) before plugin-heavy implementation.
5. **Windows-only native components** (DevKit, ServerAddon) are unbuilt here (B-1) — all client-facing and GameServer-authoritative features are structurally blocked from *runtime* verification in this environment.

## 4. Features already reusable (do not duplicate)

- IP limit pattern (IPLimit), CAPTCHA replacement slot (ReplaceCaptcha), clientless login stack, web API + auth + rate limiting + audit logging (WebApiPlugin), event lifecycle (ExampleEvent), Quartz scheduling, EF migration pipeline, service topology model, `_ExeGameServer` live-action channel, DevKit UI examples + window-position persistence (recent devel commits).

## 5. Next steps

1. Complete vendor source re-check (§15.15) → then build the full **Feature Catalog** (§6) with per-side statuses.
2. Produce the 8 dependency matrices (§7) from the catalog.
3. Only then begin feature coding per the §13 roadmap (shared contracts + Filter DB schema first).

## 6. Update log

| Date | Change |
|---|---|
| 2026-12-27 | First evidence-based draft: capability/protocol baselines, coverage snapshot, engine-level gap list, reuse list. Vendor statuses remain `PENDING_RECHECK`. |
