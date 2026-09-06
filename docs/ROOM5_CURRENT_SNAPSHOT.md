# ROOM5 Current Behavior and Structure Snapshot

**Branch:** `integration/room1-5-shared`

**Snapshot point:** after merging `origin/inventory-implementation` commit `8c3ce07` (`4번방 완료`) into the integration branch.

**Purpose:** preserve current behavior before playtest-driven fixes and later refactoring. This is a snapshot of the implementation as-is, not a target design.

**Verification:** Code-reading snapshot only. Unity compilation and actual play have not been verified for this snapshot.

Shared behavior and refactor boundary: [Shared snapshot](SHARED_CURRENT_SNAPSHOT.md).

Primary files:

- `Assets/Scripts/Room5GameController.cs`
- `Assets/Scripts/Room5ImageNavigationUI.cs`
- `Assets/Scripts/Room5ImageLibrary.cs`
- `Assets/Resources/Room5ImageLibrary.asset`
- Scene: `Assets/Scenes/Room5.unity`
- Art: `Assets/5번방/`

### Runtime structure

- `Room5GameController` owns state and rules:
  - `BlackboardOpened`
  - `InterviewRecordCollected`
  - `DoyunLockerOpened`
  - `BetrayalNoteCollected`
  - `MinjunLockerUnlocked`
  - `StudentIdCollected`
  - `EndingStarted`
  - `TimeExpired`
  - `LastMovedDesk`
- `Room5ImageNavigationUI` owns image views, hotspots, Doyun lock overlay, message UI, ending overlay, and ending page progression.

### Current player flow

1. ROOM5 auto-creates `Room5GameController` when active scene name is `Room5`.
2. Controller ensures a camera exists, gets/creates shared inventory, loads `Room5ImageLibrary`, creates UI, and starts/continues the one-hour shared timer.
3. Player can inspect:
   - overview classroom
   - right wall / blackboard
   - lockers
   - Doyun lock
   - Doyun locker
   - betrayal note
   - desks
   - interview record
   - Minjun locker
   - student ID
4. Blackboard opens once and then displays the opened blackboard image.
5. Interview record can be collected from the desks view only while no desk has been moved (`LastMovedDesk == 0`). It is added to inventory and can be viewed.
6. Doyun locker password is `3142`.
7. After Doyun locker opens, betrayal note can be collected and viewed.
8. Desk puzzle:
   - valid desk numbers are 1–5;
   - correct Minjun desk is desk `3`;
   - moving desk 3 unlocks Minjun locker;
   - moving any other untried desk deducts 60 seconds from the shared timer;
   - repeated movement of an already moved wrong desk does not deduct again.
9. Minjun locker can open only after desk 3 unlocks it.
10. Student ID collection adds `StudentId` to inventory and shows student ID detail.
11. Pressing the student ID detail starts ending if student ID was collected.
12. Ending:
    - stops timer
    - closes inventory
    - shows three-page ending overlay
    - final button calls `RestartRoom()` and resets shared session if ending had started.

### Current image/state behavior

- Overview uses `overviewWithoutPaper` after interview record collection.
- Right wall uses opened/closed blackboard sprites depending on `BlackboardOpened`.
- Doyun lock can show wrong-lock sprite briefly after failed submission.
- Doyun locker uses note-present vs empty sprite depending on `BetrayalNoteCollected`.
- Desks view uses the last moved desk sprite after any desk move; otherwise it switches paper/no-paper based on interview record collection.
- Minjun locker switches student-ID-present vs empty sprite based on `StudentIdCollected`.

### Regression points to verify before refactor

- Interview record is still reachable before any desk move; if player moves a desk first, current code hides that collection hotspot.
- Doyun lock digit cycling and reset/submit operate correctly.
- Wrong Doyun password shows error feedback without opening locker.
- Wrong desk moves deduct exactly one minute once per desk.
- Correct desk 3 unlocks Minjun locker.
- Student ID detail starts ending.
- Ending pages progress and final page restarts/reset behavior is intentional.
