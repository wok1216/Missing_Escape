# ROOM5 Current Behavior and Structure Snapshot

**Branch:** `integration/room1-5-shared`

**Snapshot point:** ROOM5 interaction pass following integration checkpoint `56c2166`, including in-place cabinets, independent record interaction and explicit ending confirmation.

**Purpose:** preserve current behavior before playtest-driven fixes and later refactoring. This is a snapshot of the implementation as-is, not a target design.

**Verification:** Direct runtime/editor C# compilation passed. Updated Unity smoke tests have not been executed. The user accepted this interaction pass for a checkpoint; full-run and detailed visual QA remain pending.

Confirmed contract: [ROOM5 spec](ROOM5_SPEC.md). Shared behavior and refactor boundary: [Shared snapshot](SHARED_CURRENT_SNAPSHOT.md).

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
  - `DoyunLockerUnlocked` / `DoyunLockerOpened`
  - `BetrayalNoteCollected`
  - `MinjunLockerUnlocked` / `MinjunLockerOpened`
  - `StudentIdInspected` (field-only; not an inventory item)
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
4. Blackboard opens once and then displays the opened blackboard image; its completed hotspot is disabled.
   - Note and interview-record interactions now use inspect/acquire/cancel choices. Inspecting never acquires; inspection is a dismissible overlay rather than navigation to another room view.
   - Once desk 3 unlocks Minjun's cabinet, all desk-movement hotspots are disabled and the controller refuses further desk changes/penalties. The independent document target remains available until acquisition.
5. Interview record is a separate object using the supplied `5번방_책상_면담기록` cutout, placed on the lower-center (fourth) desk. It remains inspectable/acquirable after desk movement. Its hit rect follows its image; both disappear only on successful acquisition. Acquisition is optional, not an ending prerequisite. Field inspection and the acquired inventory card's confirmation both display `interviewRecordDetail`. Inventory reading is non-consuming; closing that overlay reopens inventory for repeat reading.
6. Doyun locker password is `3142`.
7. After Doyun locker opens, betrayal note can be collected and viewed.
8. Desk puzzle:
   - valid desk numbers are 1–5;
   - correct Minjun desk is desk `3`;
   - moving desk 3 unlocks Minjun locker;
   - moving any other untried desk deducts 60 seconds from the shared timer;
   - repeated movement of an already moved wrong desk does not deduct again.
9. Minjun locker can open only after desk 3 unlocks it.
10. Student ID offers inspect/cancel without acquisition. Inspection displays a dismissible overlay, sets `StudentIdInspected`, and does not automatically start the ending.
11. A separate `마지막 진실 확인` action in the inspection overlay starts the ending. Cancel/close permits returning to inspect again; no inventory item is created.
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
- Desks view still uses the last moved desk sprite after any desk move; otherwise it uses the paper-free background. The document is a separate layer, repositioned with the fourth desk when that moved pose is displayed. This does not yet replace the existing last-moved-only desk background system with independently persistent desk layers.
- Cabinet doors now open directly in the shared lockers view, matching ROOM1 drawer interaction. Cropped regions from supplied open-cabinet sprites overlay the unchanged wall background, allowing both cabinets to remain open. Item hotspots are separate from door hotspots; each open cabinet has its own close control. No cabinet-interior overlay or history entry is opened; only the numeric lock retains an inspection overlay. Doyun unlock and door-open state are separate. After note acquisition, that cabinet remains open with door/item/close interactions retired; Minjun's field-only student ID stays in place and its cabinet can close/reopen. Navigation preserves both door states. Crop seams and simultaneous-open visual alignment await QA.
- Minjun locker keeps its student-ID-present sprite: field inspection does not remove the ID.

### Regression points to verify before refactor

- Verify document inspection/acquisition before and after moving its desk and other desks, plus correct paper/hit-area disappearance on acquisition. Automated smoke coverage was updated but not executed.
- Doyun lock digit cycling and reset/submit operate correctly.
- Wrong Doyun password shows error feedback without opening locker.
- Wrong desk moves deduct exactly one minute once per desk.
- Correct desk 3 unlocks Minjun locker.
- Student ID inspection alone does not start ending; its explicit final-truth action does.
- Ending pages progress and final page restarts/reset behavior is intentional.
