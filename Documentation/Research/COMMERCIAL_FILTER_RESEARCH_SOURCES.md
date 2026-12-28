# COMMERCIAL_FILTER_RESEARCH_SOURCES.md

> Required by `AGENT.md` §15 (research deliverables) and §4.7 (commercial feature research audit).
> Purpose: register every research source, what exactly was obtained from it, retrieval date, and confidence.
> **Rules carried over from `AGENT.md`:** research sources are *not* development sources; the four foundation repositories (§2) are the only implementation base. Never copy proprietary code/assets. Confidence labels are mandatory; `UNKNOWN` where no evidence exists.

Maintained by: KitoFilter workspace audit (`/home/user/repo`; historical workspace paths retained as provenance).
Last updated: **2026-12-28 (UTC)**.

---

## 1. Evidence confidence taxonomy

| Label | Meaning |
|---|---|
| `SOURCE_EXTRACTED` | Data extracted from actual source code of the named repository by a documented tool/audit; verified against the checkout at the recorded commit. |
| `VENDOR_DOCUMENTED` | Listed in an official vendor feature page/product documentation (per AGENT.md §15.1). |
| `VENDOR_CLAIM` | Vendor statement in its own sales/announcement material; not independently demonstrated. |
| `COMMUNITY_LISTING` | Third-party marketplace/sale post claim; unverified. |
| `HISTORICAL` | Old or retired listing; feature discovery only, no current-availability proof. |
| `SECURITY_SERVICE` | External/hosted infrastructure capability, not a native gameplay feature. |
| `REFERENCE_DERIVED` | Derived from a *different* codebase (e.g. OpenVSRO) describing the same vSRO protocol/version; must be re-verified against our foundation repos and real target binaries before any `EXISTS` claim. |
| `PENDING_RECHECK` | Source listed by AGENT.md §15.18 but not yet re-opened/verified in this session (§15.15 gate). |
| `UNVERIFIED` | Insufficient evidence. |

---

## 2. Development foundation (not research sources — listed for separation)

Per `AGENT.md` §2 these four repositories are the implementation base. Their audit lives in
[`Documentation/Engineering/REPOSITORY_AUDIT.md`](../Engineering/REPOSITORY_AUDIT.md).

| Repo | Remote | Checkout (2026-12-27) |
|---|---|---|
| DuckSoup Core | https://github.com/ducksoup-sro/ducksoup.git | `main` @ `0919317d39cf3ebcd5fef087ed1338996a148e9d` |
| DuckSoup Plugins | https://github.com/ducksoup-sro/plugins.git | `main` @ `c4fd1421cec368813f552788732e4be1f2f7fe3f` |
| SRO_DevKit | https://gitlab.com/florian0/sro_devkit.git | `devel` @ `3766fcfb85a02b03c653964bf698bfd7a7cbc6be` |
| vSRO-ServerAddon | https://github.com/JellyBitz/vSRO-ServerAddon.git | `master` @ `5474aa69f0d9812633e73c2be49fb0a71ae7ca52` |

OpenVSRO is **not** in this list. Anything from OpenVSRO is research input only (§3.1).

---

## 3. Source register

### 3.1 OpenVSRO `docs/native-intelligence` reference archive — *registered 2026-12-27*

| Field | Value |
|---|---|
| Source URL | https://github.com/meyoten24-dotcom/OpenVSRO/tree/master/docs/native-intelligence |
| Retrieved commit | `47fe999f7e005a5ecfa2508ed51416668094a131` (branch `master`) |
| Retrieval date | 2026-12-27 (UTC) |
| Retrieval method | `git clone --depth 1 --filter=blob:none --sparse` + `git sparse-checkout set docs/native-intelligence` |
| Local copy | `/home/user/workspace/research/OpenVSRO-native-intelligence/` (57 files incl. `PROVENANCE.md`) |
| License status | **UNVERIFIED** — sparse checkout excluded repo-root `LICENSE`; treated as view-only reference until reviewed |
| Classification | `REFERENCE_ONLY` (AGENT.md §2: OpenVSRO must not be used as the product foundation) |
| Confidence of its content | `SOURCE_EXTRACTED` *for the OpenVSRO codebase itself*; `REFERENCE_DERIVED` when applied to our vSRO 1.188 target |

**What was obtained (exact inventory):**

1. **`13-PACKET-CATALOG.md` + `inventory/opcodes_gm_smc.json`** — 461 named opcodes extracted from OpenVSRO client/server source, each with symbol name(s), source file(s), and semantics notes. Includes gameplay-relevant symbols used in our cross-check (e.g. `0x7034 OPCODE_ITEM_OPERATION`, `0x70B1 OPCODE_STALL_OPEN`, `0x7081 OPCODE_EXCHANGE_REQUEST`, `0x7150 OPCODE_REINFORCE`, `0x705A OPCODE_TELEPORT`, `0x7060 OPCODE_PARTY_CREATE`, `0x70EA OPCODE_GUIDE_SHOWN_MASK`, `0x7074 OPCODE_ITEM_ACTION`).
2. **`09-DATABASE-OBJECT-CATALOG.md`** — source-verified DB object totals for the vSRO server family: 9 certification tables (`Module`, `Content`, `Division`, `Farm`, `FarmContent`, `Shard`, `ServerMachine`, `ServerBody`, `ServerCord`), 114 shard reference tables (`_Ref*` extracted via `RefRecords.cpp`), 59 instance tables, 122 stored procedures, 59 direct-queried tables.
3. **`11-SOURCE-DB-MAPPING.md`** — C++ ODBC call-sites → DB objects mapping; `database/SQL-SCRIPTS-AUDIT.md` — audit of the repo's own SQL fix scripts.
4. **`25-FEATURE-CATALOG.md`** — 46-row verified feature catalog (`CORE-*`, `SERVER-*`, `CHAR-*`, `ITEM-*`, `COMBAT-*`, `AI-*`, `NPC-*`, `QUEST-*`, `EVENT-*`, `SOCIAL-*`, `ECON-*`, `GM-*`, `CLIENT-*`, `SMC-*`) with per-row source files, DB objects, and packets.
5. **`inventory/server_handlers.json`** — handler inventory per server component (CertificationServer, GlobalManager, GatewayServer, DownloadServer, FarmManager, MachineManager, AgentServer, SR_ShardManager, SR_GameServer, ServerFramework).
6. **`18-GM-CONSOLE-AND-COMMANDS.md`** + `inventory/smc_gm_audit.json` — 35 in-game GM command handlers; GM/SMC permission objects (`_SecurityDescriptionGroupAssign`, `_PrivilegedIP`).
7. **`15-CLIENT-UI-ARCHITECTURE.md`** / **`16-CLIENT-RESOURCE-SYSTEM.md`** — 423 `CIF*`/`NIF*` client UI classes, `CGWndBase` framework, PK2 VFS + 53 `Data/` binary/text readers, `resinfo/if*.txt` interface definitions.
8. **`19–23 SMC docs` + `flows/05-SMC-SERVER-CONTROL-AND-SHARD-RELAY.md`** — native SMC architecture/protocol/plugin model. Relevant to AGENT.md §3.5 (inspect SMC for compatibility only — never fork/embed).
9. **`flows/01-LOGIN-AND-WORLD-ENTRY.md`, `flows/02-NPC-SHOP-BUY-AND-ITEM-PERSISTENCE.md`** — end-to-end login/world-entry and NPC-shop persistence flows with packet-level steps.
10. **`05/06/08/12/14/17/26/27/29/30/31/32/33` docs** — server/client/DB/network architecture notes, gameplay systems, AI/NPC, dependency matrix, native extension points, future blueprints, live-configuration capabilities, incomplete/legacy systems, unknowns, implementation guidelines.

**Immediate usage (already applied):**

- Opcode cross-check vs DuckSoup PacketLibrary → **177/423 DuckSoup-declared opcodes match the catalog**, with semantic naming aligned on key gameplay spot-checks; 284 catalog opcodes not declared in DuckSoup (forwarded by default — extension surface, not necessarily defects). Method and data: `/home/user/workspace/audit/tools/opcode_crosscheck.py`, results `/home/user/workspace/audit/opcode_crosscheck_2026-12-27.json`, discussion in [`Documentation/Architecture/CLIENT_SERVER_PACKET_FLOW.md`](../Architecture/CLIENT_SERVER_PACKET_FLOW.md).
- Reference DB schema baseline for [`Documentation/Database/DATABASE_AUDIT.md`](../Database/DATABASE_AUDIT.md) (labeled `REFERENCE_DERIVED`, **unverified against a live customer DB**).
- Reference feature/dependency baseline for [`Documentation/Research/FEATURE_COVERAGE_GAP_ANALYSIS.md`](FEATURE_COVERAGE_GAP_ANALYSIS.md).

**Mandatory caveats when citing this archive:**

1. The archive audits the **OpenVSRO fork** (its own status page references audited commit `26961b4d`; our fetch is `47fe999f`). It is evidence about the vSRO protocol/schema family, **not** evidence about DuckSoup/DevKit/ServerAddon behavior. Any `EXISTS`/`PARTIAL` claim in the Feature Catalog must cite *our* foundation repos; archive citations may only support `REFERENCE_DERIVED` expectations.
2. The archive's own audit marks Windows MSVC build + live SQL Server verification as `BLOCKED` — consistent with our toolchain blockers in `REPOSITORY_AUDIT.md`.
3. No code, asset, or SQL object may be copied from the archive into product deliverables without the upstream license review (currently `UNVERIFIED`).
4. Vendor procedure names (e.g. from any commercial doc) must never be planted into the original game DB (AGENT.md §15.3 closing rule) — same policy applied to this archive.

### 3.2 Commercial vendor references — re-check status

AGENT.md §15.15 re-check **continued 2026-12-28**. The primary-vendor evidence below remains dated 2026-12-27. All seven secondary/historical references were attempted on 2026-12-28: two pages fetched, three original listings recovered through search extracts, and two only partially corroborated. **HTTP 403 is not successful page access.** Full settings enumeration (§15.3 I), exact tiers/versions, and unresolved primary listings remain open; see §3.2.1.

| Vendor | Primary URL | Class | Status / retrieval date | Exact information obtained on re-check |
|---|---|---|---|---|
| MaxiGuard | https://www.maxiguard.org/docs-site/?lang=en | Integrated filter/platform | **`VENDOR_DOCUMENTED`** (retrieved live 2026-12-27) | Site confirms: vSRO 1.188; "300+ panel settings", "35+ dedicated setting pages", "60+ SQL triggers", "See all 62 features"; EN/TR docs. Layer model: **C**lient (windows/HUD/QoL without client edits), **G**ameServer-side rules via SQL (caps/limits/alchemy/events/live commands), **F**ilter (events/notices/SQL-trigger calls), **P**anel (live updates, settings import/export). Named showcase systems: CTF (level limits, rewards, live match timer), Fortress War tools (kill counter, heart DPS, tax limits, hidden names), Event Register window, Title Manager & custom titles, Achievements (SQL-driven), Combat HUD extras (mob HP %, unique target, AFK bubbles, item comparison), Global chat (colored, item links, clickable URLs, level limits), Conditionals (if-this-then-that, live), SQL triggers & commands (60+ triggers, **two command queues**). Panel claims "without client edits" — needs client-side verification against our native-integration architecture. |
| VSROPlus | https://www.vsroplus.com/ | Integrated filter/platform | **`VENDOR_DOCUMENTED`** (retrieved live 2026-12-27) | Home page confirms: guards in front of the server (DDoS, packet floods, known exploits; firewall allow-listing only Vsroplus IPs), **Instant commands** (give items/gold/silk, teleport, revive, spawn/remove monster, change titles and name colors — live while online), **Events** (event timers, timed uniques, linked schedules, timed notices), **Live view** (online players, logs, from desk or phone), web panel + Discord support. Supplementary historical: elitepvpers Guard v3 listing (2021-08-19) documents changelog culture (v3.2.4: revive procedure, dynamic suits system by teams, monsters PvP teaming, per-character stall-name colors, IP-limit proxy hardening, unique race restrictions) and vendor SQL object naming (`vPLUS.*` procedures, `SRO_VT_SYSTEM._UniqueMatchingAreas`, `_UniqueMatches`, `_RefEventRegister`, `_RefGame_World`, `_RefInstance_World_Region`) — **behavior-hook examples only; never copy vendor procedure names into the original game DB** (AGENT.md §15.3). |
| vSroMax | https://sroway.com/threads/vsromax-filter-protection-management-events-and-custom-systems-vsro-1-188.1334/ | Integrated filter/platform | **`VENDOR_CLAIM`** (retrieved live 2026-12-27, thread dated 2026-09-15) | Listing confirms: vSRO 1.188 only, monthly rental, self-install or vendor install, Discord support. Protection scope: protected public listeners for Gateway/Download/Agent, proxy redirection replacing service addresses, packet validation (malformed/unexpected/disallowed), opcode blocking + limits on sensitive requests, exploit-pattern protection. Manager scope: DB configuration pages (items/rewards/worlds/restrictions), events & schedules (availability/rules/times/regions/registration/rewards), world & region settings. Events: automatic competitive/survival/defense/activity events with participation rules, event world/arena assignment, teleport + safe return handling, rewards/notices, DB-schedule driven activation. |
| X9 Filter Guard | https://www.x9filter.online/2026/06/vsro-control-panel-x9filter.html | Integrated filter/platform | `VENDOR_DOCUMENTED` (page fetched 2026-12-28; vendor claims only) | Desktop Avalonia panel; 30+ tabs; security/ban, events, shop/ranking, connection/limits, teleport, Discord RPC and logger sections; JSON editing, bulk table editing and auto-save. The page claims immediate configuration updates without restart; **not verified for our runtime or every vendor setting**. Exact vSRO revision, tier, and last update are not exposed in fetched text. Supplementary trial announcement below. |
| SROFort | https://srofort.com/ | `SECURITY_SERVICE` | `SECURITY_SERVICE` (page fetched 2026-12-28; vendor claims only) | Hosted Gateway/Agent/Download filters; opcode allow/deny and per-opcode cooldowns; per-address connections and per-session packet-rate limits; account/address/device bans, optional PIN/device lock, operator review of suspicious-device claims. The filter runs on vendor machines and connects to customer SQL. **Reference only, never a product dependency or reason to send credentials.** Exact vSRO revision/tier inclusion and publication date not exposed. |
| Umbrella Guard | https://www.elitepvpers.com/forum/silkroad-online-trading/5378454-umbrella-guard-vsro-188-advanced-filter-lifetime-license-30-auto-events.html | `COMMUNITY_LISTING` | **PARTIAL / primary fetch BLOCKED (403)**, 2026-12-28 | Forum-index search extract corroborates the sale-thread title (vSRO 188, lifetime license, 30+ auto events) and indexed start 2026-09-20. Original listing/event list and shipped-versus-planned status were **not recovered**; the 30 named events in AGENT.md §15.7 remain baseline claims, not re-verified facts. [1](https://www.elitepvpers.com/forum/silkroad-online-trading/index2.html) |
| wFilter v3 | https://www.elitepvpers.com/forum/silkroad-online-trading/5245250-wfilter-v3-full-source-code-vsro-188-version.html | `HISTORICAL` | **SEARCH_EXTRACTED / direct fetch BLOCKED (403)**, 2026-12-28 | Original-thread search extract shows first post 08/10/2024 (2024-08-10, not the October date in the research baseline), vSRO 188; seller states no longer maintained/rented, existing lifetime users only. Advertises C#/.NET 8 filter + C++ client/GS libraries, login/delay/region/job/PC/IP controls, GUI and live delivery. No current support or source rights independently established. [1](https://www.elitepvpers.com/forum/silkroad-online-trading/5245250-wfilter-v3-full-source-code-vsro-188-version.html) |
| Venom7x | https://www.elitepvpers.com/forum/silkroad-online-trading/4928566-vsro-gui-filter-gs-addon-selling.html | `HISTORICAL` | **SEARCH_EXTRACTED / direct fetch BLOCKED (403)**, 2026-12-28 | Original-thread search extract dated 2021-07-15: Grant Name/title manager, 4-digit character lock, unique history, event/changelog UI, name/title colors, kill/DPS counters, SR_Proxy filter and GS live actions. Seller explicitly says Unique Rank procedures were not written and the live unique list had errors/workaround; do not repeat the bugs-free sales language as proof. Exact supported vSRO revision/tier not exposed. [1](https://www.elitepvpers.com/forum/silkroad-online-trading/4928566-vsro-gui-filter-gs-addon-selling.html) |
| 2025 vSRO source bundle | https://www.elitepvpers.com/forum/silkroad-online-trading/5312563-vsro-full-sources.html | `COMMUNITY_LISTING` | **SEARCH_EXTRACTED / direct fetch BLOCKED (403)**, 2026-12-28 | Original-thread search extract dated 2025-08-05 advertises vSRO 188, macro/pet filter/auto alchemy/login, live actions, player UI, four-page inventory, second slot, chest, guild logs and old TriJob. Seller claims resale permission; **ownership/license not verified**, no downloads or incorporation. Macro/random-reward gates remain unchanged. [1](https://www.elitepvpers.com/forum/silkroad-online-trading/5312563-vsro-full-sources.html) |
| SROProt | https://www.elitepvpers.com/forum/silkroad-online-trading/3806202-sroprot-advanced-silkroad-packet-filter.html | `HISTORICAL` | **PARTIAL / primary fetch BLOCKED (403)**, 2026-12-28 | Original post was not recovered. A historical third-party comparison in a different sales thread lists additional password encryption, bot detection, text encoding/logging, multiple endpoints and exchange/logout controls as SROProt claims. This is **indirect attribution**, not vendor documentation or evidence of present support; original publication date remains unknown. [2](https://www.elitepvpers.com/forum/silkroad-online-trading/4014189-dollar-guard-exploit-protection-advanced-packet-filter.html) |
| VSROPlus Guard v3 listing | elitepvpers 4938357 | supplementary historical | **retrieved 2026-12-27** (via search) | changelog + SQL naming facts recorded above |

> Note: AGENT.md §15.15(9) names `COMMERCIAL_FILTER_EVIDENCE.md` while §15 names `COMMERCIAL_FILTER_RESEARCH_SOURCES.md`. This file is the single research-source register (per the §15 required-artifact list) to avoid duplicate trees; the §15.15(9) evidence items (exact URL, source date, retrieval date, confidence) are recorded here per source.

### 3.2.1 Retrieval ledger and remaining research limits (2026-12-28)

Machine-readable ledger: `audit/vendor_recheck_2026-12-28.json` (seven original URLs, retrieval method/outcome, source dates, confidence and unresolved items). **Search extraction** means indexed content supplied by search, not a successful direct page fetch. Index freshness and seller identity are not independently verified. No software, source packages, or assets were downloaded.

| Reference | Source/publication date recovered | Additional source / evidence | Unresolved |
|---|---|---|---|
| X9 panel | URL path says June 2026; exact article publication/update date not exposed | Primary page fetched in full. Trial 1.0 / up to 20 online players announcement fetched; search dates it **2026-06-22**, author says vSRO, asks others to test iSRO (not iSRO compatibility proof). [1](https://forum.ragezone.com/threads/release-x9filter-guard-trial-version-1-0-20-player.1267324/) | Exact vSRO revision, premium tiers, current release notes, per-setting activation proof; do not import the trial. |
| SROFort | Not exposed | Primary landing page fetched in full; states hosted filter/customer SQL separation. | Exact revision, tier feature matrix, release date/support status; no longer repeat an early-access claim without current evidence. |
| Umbrella | 2026-09-20 in forum-index extract only | Indexed title/metadata [1](https://www.elitepvpers.com/forum/silkroad-online-trading/index2.html); original fetch HTTP 403. | **Primary listing and 30-event enumeration remain BLOCKED_RECHECK**, including release/changelog and shipped-versus-planned evidence. |
| wFilter | **2024-08-10** in original-thread search extract | Date is provisional indexed evidence (the same extract has a 09/16/2024 reply, establishing month/day format). This corrects the baseline's October description **in reports only; AGENT.md is preserved**. [1](https://www.elitepvpers.com/forum/silkroad-online-trading/5245250-wfilter-v3-full-source-code-vsro-188-version.html) | Direct access, current maintenance, rights/tier evidence. Keep HISTORICAL regardless. |
| Venom7x | 2021-07-15 in original-thread search extract | Explicit incomplete Unique Rank and unique-list workaround. [1](https://www.elitepvpers.com/forum/silkroad-online-trading/4928566-vsro-gui-filter-gs-addon-selling.html) | Direct access, exact revision, current support/license. |
| Bundle | 2025-08-05 in original-thread search extract | Seller's permission assertion is recorded only as a claim. [1](https://www.elitepvpers.com/forum/silkroad-online-trading/5312563-vsro-full-sources.html) | Direct access, ownership/provenance, license, exact composition/current support. |
| SROProt | Original date **not recovered** | Indirect historical comparison only [2](https://www.elitepvpers.com/forum/silkroad-online-trading/4014189-dollar-guard-exploit-protection-advanced-packet-filter.html); original fetch HTTP 403. | **Primary listing remains BLOCKED_RECHECK**. Do not relabel third-party quotation as original vendor evidence. |

**Impact on scope:** no new feature IDs, no implementation-status promotions, no vendor SQL copied. The catalog still has 196 normalized IDs. ADMIN-009/ADMIN-016 contract work is independently required by AGENT.md §3/§12 and does not depend on inaccessible sales claims. The satisfied engineering stop gate stays satisfied; restricted research rows remain explicitly restricted.

### 3.3 Protocol documentation references — known, not yet pulled

| Source | Role | Status |
|---|---|---|
| SilkroadDoc — https://github.com/DummkopfOfHachtenduden/SilkroadDoc/ | Public packet structure documentation; referenced by DuckSoup source comments (e.g. `SERVER_GATEWAY_LOGIN_RESPONSE.cs` header links) | `PENDING_RECHECK` (cite with DuckSoup source comments meanwhile) |
| pushedx SilkroadSecurityAPI (elitepvpers release) | Origin of `SilkroadSecurityAPI` project inside ducksoup repo | historical credit (see ducksoup README) |

---

## 4. Source-usage policy (binding for all agents)

1. Foundation repos only for implementation (AGENT.md §2/§16); research sources never compiled/linked into product deliverables.
2. Every cross-source claim must carry its confidence label and retrieval date.
3. `REFERENCE_DERIVED` data is a hypothesis until verified against the checkout (source path + symbol) or the live target (binary/DB/client).
4. License review precedes any copy/redistribution; unresolved → escalate, do not assume (AGENT.md §12, §21.7).
5. Excluded: cracked/redistributed packages, proprietary internals, gambling-style reward mechanics without design review (AGENT.md §15.17).

## 5. Update log

| Date | Change |
|---|---|
| 2026-12-27 | File created. OpenVSRO `docs/native-intelligence` archive registered (commit `47fe999f`, 57 files) with full provenance and usage rules; vendor register carried from AGENT.md §15.18 as `PENDING_RECHECK`; protocol doc references registered. |
| 2026-12-27 | §15.15 re-check (partial): MaxiGuard, VSROPlus, vSroMax verified live with dated facts (VENDOR_DOCUMENTED / VENDOR_CLAIM); VSROPlus Guard v3 historical listing retrieved; X9/SROFort/Umbrella/wFilter/Venom7x/source-bundle/SROProt remain `PENDING_RECHECK`. |

| 2026-12-28 | Seven secondary/historical URLs attempted: two full fetches, three original-listing search extracts, two partial/blocked primary listings; source dates/confidence/403 outcomes retained (§3.2.1 + JSON ledger). Date discrepancy for wFilter recorded; no downloads, new IDs or implementation claims. |
