# COMMERCIAL_FILTER_FEATURE_COMPARISON.md

Status: **RESEARCH baseline** (research date 2026-12-22; vendor re-check partially completed 2026-12-27 — see `COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.2 for per-source status).
Evidence rules: AGENT.md §15.1. Required artifact: AGENT.md §15.

## 1. Method

- Normalized features are maintained in `Documentation/Features/FEATURE_CATALOG.md` (196 IDs, 13 domain prefixes). Product references and confidence labels travel with each catalog row (AGENT.md §6/§15.1).
- This document compares **products** (what each vendor publicly claims, with confidence labels), not implementations. A marketing page, sale post, screenshot or video is evidence of a public claim only — never implementation proof (AGENT.md §15.1).
- Source register with exact URLs, retrieval dates and re-check status: `Documentation/Research/COMMERCIAL_FILTER_RESEARCH_SOURCES.md` §3.2.
- Vendor SQL object/procedure names are **behavior examples only**; they are never copied into the original game databases (AGENT.md §15.3, binding note in RESEARCH_SOURCES §3.2).

## 2. Product register summary (from AGENT.md §15.2 — normative)

| Product | Class | Confidence | Status 2026-12-27 |
|---|---|---|---|
| MaxiGuard | Integrated filter/platform | `VENDOR_DOCUMENTED` | re-checked live (62 features, 300+ settings, 35+ pages, 60+ SQL triggers — vendor-published totals) |
| VSROPlus / VSROPlus Guard | Integrated filter/platform | `VENDOR_DOCUMENTED` + historical listing | re-checked live (guards, instant commands, events, live view, web panel) |
| vSroMax / VSROMAX | Integrated filter/platform | `VENDOR_CLAIM` | re-checked live (thread 2026-09-15; vSRO 1.188 rental, protection + Manager + events) |
| X9 Filter Guard | Integrated filter/platform | `VENDOR_CLAIM` / `COMMUNITY_LISTING` | `PENDING_RECHECK` |
| Umbrella Guard | Integrated filter/platform | `COMMUNITY_LISTING` | `PENDING_RECHECK` |
| wFilter v3 | Integrated filter, legacy | `HISTORICAL` / `COMMUNITY_LISTING` | `PENDING_RECHECK` (Oct 2024 sale post, seller states unmaintained) |
| Venom7x vSRO GUI & Filter & GS Addon | Integrated filter, legacy | `HISTORICAL` / `COMMUNITY_LISTING` | `PENDING_RECHECK` (Jul 2021 post) |
| 2025 vSRO full-source bundle | Source bundle, identity unclear | `COMMUNITY_LISTING` | `PENDING_RECHECK` — provenance must be verified before any use |
| SROFort | Hosted security service | `SECURITY_SERVICE` | `PENDING_RECHECK` |
| ProjectHax / Hyperfilter | Hosted/remote network filtering | `SECURITY_SERVICE` / `HISTORICAL` | known reference, not re-pulled |
| SROProt | Packet-filter reference | `HISTORICAL` | `PENDING_RECHECK` |

Class 4 (unverified/cracked/unclear-origin packages) is excluded from comparison by rule (AGENT.md §15.1); entries above explain why a claim was excluded, never used as a source.

## 3. Capability family comparison (family level, confidence-labeled)

Legend: ✔ advertised with confidence label; — no public evidence found in registered sources. Cells cite the AGENT.md inventory section that lists the underlying named features.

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
3. `PENDING_RECHECK` rows (X9, SROFort, Umbrella, wFilter, Venom7x, 2025 bundle, SROProt + SilkroadDoc/pushedx protocol references in §3.3) are the open work queue for this document.

## 6. Update log

- 2026-12-27: created from AGENT.md §15.2–15.9 + live re-check results recorded in RESEARCH_SOURCES §3.2; no new claims invented.
