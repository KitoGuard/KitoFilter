# Authoritative ServerAddon execution gate — keep unsafe grant queue unexposed

Status: **BLOCKED B-1/B-2/B-3**, source audit updated 2026-12-28. Foundation `vSRO-ServerAddon @ 5474aa6`, vSRO 1.188 x86; native ABI/game-thread/data preservation remains binding. No remote player-mutation endpoint or replacement runtime is introduced.

## Executed source facts

`vSRO-GameServer/AppManager.cpp` polling/action dispatch reads `_ExeGameServer` fields and executes actions 1 (item), 2 (gold), 3 (Hwan) against game objects, then separately writes `Action_Result` by row ID (`AppManager.cpp:984..989`; it does NOT delete the row). Existing GameServer/ShardManager hooks/addresses and compiler conventions are preserved. The current code does **not establish** a transactional claim/dedup ledger, atomic outcome record, checked game-thread handoff or a safe crash/retry protocol. A successful game effect followed by a crash/failed result update (the update return is not checked) can cause duplicate delivery on replay. A separately staged item grant cannot be made safe merely by putting an HTTP idempotency key in front of the existing raw queue.

Required staging evidence: exact executable hashes/build/addresses and calling conventions, preserved ownership/lifetime of `CGObjPC`/game objects, verified dispatch thread, SQL migration/claim concurrency, durable unique operation identity, result recovery and expiry, crash before/after effect/result-update, offline character behavior, capacity/backpressure, rollback and original-user-data preservation. Existing ABI patches must not be modernized or replaced by a Linux emulator.

## Current product boundary

`SqlControlStore` accepts only product-owned customer/installation/license mutations on CAP; CMP runtime operations are setting saves and typed notices. `ChatFloodModule` changes only packet-edge forwarding decisions. **None enqueues `_ExeGameServer` or directly mutates live game inventory/currency.** Durable `Pending`/`InDoubt` on runtime operations is explicitly not automatically replayed. This preserves the native/DB gate rather than claiming an incomplete source queue safe.

## Next ordered execution once external inputs exist

1. Build the pinned native solution with required Windows/MSVC toolchain; record output (B-1).
2. Verify exact vSRO 1.188 GameServer/ShardManager binaries/ABI and game-thread dispatch (B-3).
3. Exercise isolated SQL queue/migration/claim/dedup/rollback against supplied DB shape (B-2).
4. Only after the above, add an allowlisted versioned server-authoritative action envelope/result path, with real concurrency/crash/disconnect tests and scoped audit; then native request/response UI/resources and CMP controls.

No grant, reward or in-game menu feature is promoted to IMPLEMENTED/TESTED from this gate report. The current independent managed control/chat and offline resource work does not waive §13 steps 5/6.
