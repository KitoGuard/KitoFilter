# COMMERCIAL_FILTER_FEATURE_COMPARISON.md

Status: **RESEARCH baseline** (research date 2026-12-22; vendor re-check continued 2026-12-28 with explicit direct-fetch/search-extract/blocked distinctions — see `COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.2 for per-source status).
Evidence rules: AGENT.md §15.1. Required artifact: AGENT.md §15.

## 1. Method

- Normalized features are maintained in `Documentation/Features/FEATURE_CATALOG.md` (196 IDs, 13 domain prefixes). Product references and confidence labels travel with each catalog row (AGENT.md §6/§15.1).
- This document compares **products** (what each vendor publicly claims, with confidence labels), not implementations. A marketing page, sale post, screenshot or video is evidence of a public claim only — never implementation proof (AGENT.md §15.1).
- Source register with exact URLs, retrieval dates and re-check status: `Documentation/Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.2.
- Vendor SQL object/procedure names are **behavior examples only**; they are never copied into the original game databases (AGENT.md §15.3, binding note in RESEARCH_SOURCES §3.2).

## 2. Product register summary (from AGENT.md §15.2 — normative)

| Product | Class | Confidence | Latest evidence / limitations |
|---|---|---|---|
| MaxiGuard | Integrated filter/platform | `VENDOR_DOCUMENTED` | re-checked live (62 features, 300+ settings, 35+ pages, 60+ SQL triggers — vendor-published totals) |
| VSROPlus / VSROPlus Guard | Integrated filter/platform | `VENDOR_DOCUMENTED` + historical listing | re-checked live (guards, instant commands, events, live view, web panel) |
| vSroMax / VSROMAX | Integrated filter/platform | `VENDOR_CLAIM` | re-checked live (thread 2026-09-15; vSRO 1.188 rental, protection + Manager + events) |
| X9 Filter Guard | Integrated filter/platform | `VENDOR_DOCUMENTED` (claims, not runtime proof) | full panel page + trial announcement fetched 2026-12-28; exact revision/tier/update unverified |
| Umbrella Guard | Integrated filter/platform | `COMMUNITY_LISTING` (title only re-corroborated) | primary HTTP 403; index title/2026-09-20 metadata recovered; 30-event list remains BLOCKED_RECHECK |
| wFilter v3 | Integrated filter, legacy | `HISTORICAL` / `COMMUNITY_LISTING` | 2026-12-28 original-thread search extract: first post 2024-08-10 (date discrepancy recorded), unmaintained/no rental; direct fetch 403 |
| Venom7x vSRO GUI & Filter & GS Addon | Integrated filter, legacy | `HISTORICAL` / `COMMUNITY_LISTING` | 2026-12-28 original-thread search extract (2021-07-15); incomplete Unique Rank explicitly stated; direct fetch 403 |
| 2025 vSRO full-source bundle | Source bundle, identity unclear | `COMMUNITY_LISTING` | 2026-12-28 original-thread search extract (2025-08-05); resale permission merely claimed; provenance/license unresolved; direct fetch 403 |
| SROFort | Hosted security service | `SECURITY_SERVICE` | landing page fetched 2026-12-28; hosted filter/customer SQL boundary explicit; not a product dependency |
| ProjectHax / Hyperfilter | Hosted/remote network filtering | `SECURITY_SERVICE` / `HISTORICAL` | known reference, not re-pulled |
| SROProt | Packet-filter reference | `HISTORICAL` / indirect community attribution | primary HTTP 403; third-party historical comparison only; original date/current support unverified |

Class 4 (unverified/cracked/unclear-origin packages) is excluded from comparison by rule (AGENT.md §15.1); entries above explain why a claim was excluded, never used as a source.

## 3. Capability family comparison (family level, confidence-labeled)

Legend: ✔ advertised in the **research baseline**, not necessarily re-corroborated; — no public evidence found in registered sources. Cells cite the AGENT.md inventory section that lists the underlying named features. The retrieval ledger in RESEARCH_SOURCES §3.2.1 takes precedence for current confidence: Umbrella/SROProt details remain blocked/indirect, and historical claims never establish working software.

| Capability family | MaxiGuard | VSROPlus | vSroMax | X9 | Umbrella | wFilter v3 | Venom7x | Security services (SROFort/Hyperfilter/SROProt) |
|---|---|---|---|---|---|---|---|---|
| Packet proxy / protection primitives | ✔ `VENDOR_DOCUMENTED` (§15.3) | ✔ `VENDOR_DOCUMENTED` (§15.4 A) | ✔ `VENDOR_CLAIM` (§15.5 A) | ✔ `VENDOR_CLAIM` (§15.6 A) | ✔ `COMMUNITY_LISTING` | ✔ `HISTORICAL` | ✔ `HISTORICAL` | ✔ core offering `SECURITY_SERVICE` |
| IP/HWID/bot controls | ✔ (§15.3 E) | ✔ (§15.4 I) | ✔ (§15.5 B) | ✔ (§15.6) | ✔ | ✔ | ✔ (PC/IP limits) | ✔ (connection limits) |
| Automated events / schedules | ✔ (§15.3 A) | ✔ (§15.4 K) | ✔ (§15.5 I) | ✔ (§15.6) | ✔ (30 event types claimed) | ✔ | ✔ (automatic events) | — |
| Player UI / client presentation | ✔ (§15.3 B; claims "without client edits" — unverified) | ✔ (§15.4 C) | ✔ (§15.5 L) | ✔ | ✔ | ✔ | ✔ (GUI) | — |
| Rankings / statistics | ✔ (§15.3 C) | ✔ (§15.4 G/H) | ✔ (§15.5 J) | ✔ | — | — | — | — |
| Items / economy operations | ✔ (§15.3 F) | ✔ (§15.4 E) | ✔ (§15.5 E/K) | ✔ (shops) | ✔ | — | — | — |
| Chat / community | ✔ (§15.3 G) | ✔ (§15.4 G) | ✔ (§15.5 K) | ✔ | — | — | — | — |
| Job system rules | — | ✔ (§15.4 F) | ✔ (§15.5 G) | — | — | — | — | — |
| PK / PvP / combat | — | ✔ (§15.4 A) | ✔ (§15.5 H) | ✔ | — | — | — | — |
| Guild / union / Fortress War | ✔ (§15.3 A) | ✔ (§15.4 H) | ✔ (§15.5 F) | — | — | — | — | — |
| Web / management panel | ✔ (P layer) | ✔ (§15.4 L) | ✔ (Manager) | ✔ (desktop panel) | ✔ | ✔ | ✔ (GUI) | monitoring only |
| SQL integration depth | ✔ (60+ triggers, 2 command queues — vendor totals) | ✔ (vPLUS.* naming observed) | ✔ (DB config pages) | ✔ | — | — | ✔ | — |
| Macro/bot & auto-login | — | — | ✔ (§15.5 M, `VENDOR_CLAIM`) | — | ✔ | — | — | — |

Rows with `—` mean "not found in currently registered public sources" — absence of evidence, not evidence of absence; the re-check queue (§2) may change cells. Macro/bot & auto-login families are **excluded from default product scope** (`CONDITIONAL` per AGENT.md §15.17 decision gate; also recorded in `FEATURE_COVERAGE_GAP_ANALYSIS.md` §2).

## 4. Comparison → product mapping

- Catalog domain coverage today (196 IDs): SEC 20, RULE 20, ITEM 20, PLAYER 18, EVT 18, CLIENT 16, ADMIN 16, NET 14, SOC 12, JOB 12, AUTO 12, DATA 10, DIAG 8 (`Documentation/Features/FEATURE_CATALOG.md`).
- `FEATURE_COVERAGE_GAP_ANALYSIS.md` §3 records what the four repositories structurally lack regardless of vendor claims (typed S2C notification packets, declarative rule/cooldown/ban surface, panel frontends, tenant isolation, licensing).
- Security-only hosted services (SROFort, Hyperfilter, SROProt) are compared for feature discovery only: the product's implementation target is native and must not depend on an external filter service (AGENT.md §15.1 class 3, §16).

## 5. Standing rules for updates

1. One normalized feature per capability; multiple product references attach to it; vendor-specific variants become subfeatures only when behavior differs materially (AGENT.md §15.1).
2. Every new public source enters `COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3 first (URL, date, retrieval date, confidence), then the catalog.
3. Remaining queue: Umbrella/SROProt primary listings (`BLOCKED_RECHECK`), exact revisions/tiers/releases for secondary vendors, full MaxiGuard settings enumeration, and SilkroadDoc/pushedx protocol references (§3.3). Do not repeat fetch attempts indefinitely or bypass access controls; search evidence has its own confidence.

## 6. Update log

- 2026-12-27: created from AGENT.md §15.2–15.9 + live re-check results recorded in RESEARCH_SOURCES §3.2; no new claims invented.

- 2026-12-28: synchronized seven-reference retrieval dispositions with RESEARCH_SOURCES §3.2.1; family matrix remains a labeled baseline, not newly verified vendor runtime behavior.
