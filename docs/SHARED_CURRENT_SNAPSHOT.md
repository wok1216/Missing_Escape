# Shared Systems Current Snapshot — ROOM1 / ROOM4 / ROOM5

**Branch:** `integration/room1-5-shared`

**Snapshot point:** ROOM1 interaction updates following integration commit `1b48447`.

**Purpose:** preserve current behavior before playtest-driven fixes and later refactoring. This is a snapshot of the implementation as-is, not a target design.

**Verification:** Runtime/editor C# direct compilation and diff whitespace checks passed. Updated Play Mode smoke tests have not been run. Cross-room layout, capacity, drag/drop and input regression QA remain pending.

## Room snapshots

- [ROOM1 snapshot](ROOM1_CURRENT_SNAPSHOT.md)
- [ROOM4 snapshot](ROOM4_CURRENT_SNAPSHOT.md)
- [ROOM5 snapshot](ROOM5_CURRENT_SNAPSHOT.md)

## Shared systems used by these rooms

### Inventory

Primary files:

- `Assets/Scripts/InventoryManager.cs`
- `Assets/Scripts/InventoryItemPresentation.cs`
- `Assets/Scripts/IInventoryAccess.cs`
- `Assets/Scripts/Shared/InventoryCombinationPolicy.cs`
- `Assets/Scripts/Shared/InventoryDragTargetResolver.cs`

Current shape:

- Inventory has **4 columns × 5 rows (20 slots)** in a 420 × 600 reference-unit movable panel.
- Outside pointer-down closes inventory and consumes that input. ROOM1 image/prototype and ROOM4/5 views check the consumed frame; ROOM2/3 retain their existing gesture blocking.
- `InventoryManager` is a persistent shared runtime service created through `InventoryManager.GetOrCreate()`.
- It implements `IInventoryAccess` and `IInventoryCombinationPolicyRegistry`.
- It owns item storage, inventory window UI, card/detail UI, item preview UI, hover text, selected item state, item drag ghost, item release events, item replacement/removal, and registered combination policies.
- `ItemActivated` is compatibility-routed to `ItemUsed`; rooms subscribe to `ItemActivated` for item-use behavior.
- Current enum values include room-specific items from multiple rooms. `Film = 23` was added during the ROOM4 merge while preserving existing ROOM2/ROOM3 enum values.

Room use:

- ROOM1 image UI uses inventory for optional phone, required USB and photo fragment. Newspaper is field-read-only. Legacy torn/whole-newspaper paths remain outside the revised image interaction flow.
- ROOM4 uses inventory for `Film`; using/activating film attempts to place it on the map when the current view is the map.
- ROOM5 uses inventory for interview record, betrayal note, and student ID.

Known structural note:

- `InventoryManager` is intentionally over-broad right now because it is carrying shared UI, item state, card actions, drag behavior, and combination behavior. Do not split before full-room behavior is verified.

### Timer

Primary files:

- `Assets/Scripts/RoomCountdownTimer.cs`
- `Assets/Scripts/RoomTimerSettings.cs`
- `Assets/Resources/RoomTimerSettings.asset`

Current behavior:

- Timer uses static shared session state: `SharedTotalSeconds`, `SharedRemainingSeconds`, `HasSharedSession`.
- Default/current participating-room duration is one hour (`60f * 60f`).
- `Initialize(duration, onExpired, onRetry)` creates per-room timer UI but synchronizes against the shared static remaining time.
- `DeductSeconds(seconds)` deducts from shared remaining time and flashes timer text red.
- `StopTimer()` stops the room-local timer component from advancing; it does not reset shared time.
- Expiration closes inventory, shows a retry overlay, invokes the room expiration callback, and retry resets the shared session before reloading.

Room use:

- ROOM1 starts a one-hour shared timer and stops it on ROOM1 clear.
- ROOM4 starts/continues the one-hour shared timer and stops it on ROOM4 clear.
- ROOM5 starts/continues the one-hour shared timer, deducts one minute for wrong desk moves, and stops it when ending begins.

Known behavior/spec tension:

- `SHARED_TIMER_SPEC.md` and `SHARED_SYSTEM_INTEGRATION_SPEC.md` freeze an older per-room 12-minute baseline. This snapshot describes the later shared one-hour implementation for ROOM1/4/5; it does not silently approve a new cross-room timer policy. End-to-end timer behavior remains a separate integration check.

## Refactor boundary

Do not refactor yet. First verify this snapshot against actual play:

1. Compile with all merged scripts.
2. Confirm scene build order and scene names: `HorrorRoom` → `Room2` → `Room3` → `Room4` → `Room5`.
3. Play the critical path for ROOM1, ROOM4, and ROOM5.
4. Fix only behavior blockers discovered in playtest.
5. After behavior is confirmed, refactor ROOM1 toward the ROOM2/ROOM3 style by extracting flows from `Room1ImageNavigationUI` and keeping controller rules stable.
