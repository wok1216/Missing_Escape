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
- Shared time uses realtime elapsed time, not only active room Update ticks, so scene loading and gaps between timer components count too. Reading remaining time synchronizes the clock.
- `StopTimer()` freezes the shared session without resetting it; ordinary room clears must not call it. ROOM5 ending still stops the session.
- Expiration closes inventory, shows a retry overlay, invokes the room expiration callback, and retry resets the shared session before reloading.

Room use:

- ROOM1 starts the one-hour session; its clear screen and ROOM2 transition do not pause it.
- ROOM3 exit requires the calendar-unlocked door AND current inventory ownership of `StudentInterviewNotice`. The next-room button rechecks ownership. Exiting does not consume the notice; the same inventory carries it into ROOM4. Missing carryover uses the indirect blocked-exit message, not a named-item hint.
- ROOM2/3 runtime bootstrap no longer auto-seeds missing carryover, even when inventory is empty or the scene is started directly. Only actually acquired, unconsumed items persist from previous rooms. Legacy seeding helpers are compiled only for explicit editor tests and are not called during normal play.
- ROOM2 bootstrap creates a timer UI using the existing session, without resetting remaining time. Expiration blocks room UI actions, drag-target use and transition. Retry resets the clock through the timer retry handler and returns to HorrorRoom with a new inventory.
- ROOM4 continues the shared timer through its clear screen and ROOM5 transition.
- ROOM4/5 are empty scene shells: their controllers now subscribe to `SceneManager.sceneLoaded` at runtime startup and initialize on each matching single-scene entry, not just the initial Play scene. The ROOM3→4 failure investigation found an actual ROOM4 load in Editor.log but no serialized controller in that scene. Existing duplicate-controller checks remain. The same entry fix applies to ROOM4→5; visual regression verification is pending.
- Understood as (user correction): ROOM1→2 is the transition UX reference for ROOM2→3, ROOM3→4 and ROOM4→5. Unlock alone is not scene loading: use the exit, see `N번 방 탈출 성공`, then click `N+1번 방으로`. ROOM2/3 immediate loads are removed. ROOM4 now separates door unlock from exit use. ROOM2/3/4 use `RoomExitOverlay` with ROOM1's colors, layout and explicit next-room button. No clear-screen timeout or automatic advance; room input is blocked behind it, inventory is preserved, and time keeps running. Unity transition QA remains pending.
- Scene-entry click-through guard: after a single-scene load, `SceneEntryInputGuard` blocks UI raycasts and manual room/inventory pointer polling for at least 0.2 realtime seconds AND until a neutral pointer frame (not held, pressed or released) occurs. No sleep or time-scale pause is used. This addresses the reported ROOM2→3 transition gesture reaching the destination, but that exact symptom still needs Play Mode reproduction/verification. QA: hold the next-room button through loading, release over a destination hotspot, confirm nothing opens, then click freshly and confirm normal interaction. Repeat ROOM1→2 and ROOM3→4→5.
- ROOM3 bootstrap now also displays the shared timer. On exit use it shows the ROOM1-style completion screen; only its next-room button loads ROOM4 once if the scene is available and time remains, without recreating inventory. Its timer expiration disables room raycast interaction; calendar/exit and view input reject expired sessions. End-to-end transition and expiration checks remain pending.
- ROOM5 starts/continues the one-hour shared timer, deducts one minute for wrong desk moves, and stops it when ending begins.

Known behavior/spec tension:

- `SHARED_TIMER_SPEC.md` and `SHARED_SYSTEM_INTEGRATION_SPEC.md` freeze an older per-room 12-minute baseline. The user subsequently confirmed a single one-hour budget for all rooms, continuing during room clears and transitions. This snapshot records that updated policy and the current partial integration; the older frozen timer docs are historical, not the current timer authority. End-to-end timer behavior remains untested.

## Deferred ROOM3 / ROOM4 presentation follow-up

- 사용자 요청: ROOM3도 ROOM1/2와 같이 퇴장 전 미충족 조건에서 구체적인 아이템·해법을 알려주지 않고, “아직 확인하지 않은 게 있는 것 같다.” 정도의 간접 문구를 사용한다. 상단 방/화면 제목도 숨기는 방향이다.
- 1차 코드 반영: ROOM3 상단 제목과 개발용 전환 완료 문구 제거, 닫힌 출구 안내를 간접 문구로 변경. ROOM4 상단 제목과 필름 적용 후 정답을 반복하는 안내 문구 제거.
- 실제 화면 QA는 아직 남아 있다. 이번 코드 반영을 ROOM4 플레이 완료로 간주하지 않는다.

## Refactor boundary

Do not refactor yet. First verify this snapshot against actual play:

1. Compile with all merged scripts.
2. Confirm scene build order and scene names: `HorrorRoom` → `Room2` → `Room3` → `Room4` → `Room5`.
3. Play the critical path for ROOM1, ROOM4, and ROOM5.
4. Fix only behavior blockers discovered in playtest.
5. After behavior is confirmed, refactor ROOM1 toward the ROOM2/ROOM3 style by extracting flows from `Room1ImageNavigationUI` and keeping controller rules stable.
