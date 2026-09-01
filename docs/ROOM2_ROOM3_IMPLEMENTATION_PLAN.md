# ROOM2–ROOM3 Placeholder Implementation Plan

**Status:** Ready for staged execution on `room2-minju`; re-check shared files before the eventual main merge.

**Understood as:** implement only the confirmed ROOM2/ROOM3 puzzle flow and state transitions on top of the repository's existing ROOM1 inventory/input style; leave unresolved interaction, transition, timer, persistence, and final-asset decisions behind explicit seams/placeholders rather than guessing them.

## 1. Bound inputs

Implementation must follow:

- [`ROOM2_SPEC.md`](ROOM2_SPEC.md)
- [`ROOM3_SPEC.md`](ROOM3_SPEC.md)
- imported ROOM1 baseline `2e39382` (`inventory-implementation`), merged into `room2-minju` at `f9bb031`
- any later ROOM1/shared-system changes fetched before a shared-file edit or final merge

If a plan step conflicts with the final ROOM1 code, preserve the Specs' observable behavior and revise this Plan before coding. Do not silently fork the shared system.

## 2. First implementation target

Deliver a playable placeholder flow for ROOM2 and ROOM3 with:

- confirmed item acquisition and use conditions;
- confirmed puzzle answers and refusal behavior;
- clue reopening/reinspection;
- one-time progress and duplicate prevention;
- ROOM1→ROOM2→ROOM3 item continuity;
- ROOM2 and ROOM3 completion states;
- automated rule tests and Unity smoke coverage;
- replaceable placeholder UI and content slots.

The first pass does **not** need final backgrounds, object art, animations, sound, effects, polished hotspots, rewarded-ad integration, save/load, or ROOM4 implementation. ROOM2's playable item-on-target UX does require drag/drop after the shared interaction extraction checkpoint; selected-item callbacks remain acceptable only for rule/controller tests and temporary developer verification.

## 3. Current repository baseline

The imported ROOM1 branch establishes these usable conventions:

- `Room1GameController` owns ROOM1 progress and coordinates UI/inventory.
- `IRoom1View` allows `Room1PrototypeUI` and `Room1ImageNavigationUI` to satisfy the same ROOM1 View interface.
- `Room1ImageLibrary` stores replaceable ROOM1 sprites in a `ScriptableObject`.
- `InventoryManager` persists with `DontDestroyOnLoad`, provides `AddItem`, `HasItem`, `ItemCount`, and item events, and builds its own runtime uGUI.
- `InventoryItemType` now includes `Phone`, `USB`, `Newspaper`, and `PhotoFragment` in addition to the original newspaper-combination items.
- selecting an inventory slot and activating the same slot emits `ItemUsed`; the selected item is still private and there is no general item-on-room-target interface.
- ROOM1's newspaper combination remains hardcoded inside `InventoryManager`.
- `Room1BatchSmokeTest` covers phone, USB, newspaper, door unlock, and room clear.

Known gaps to address or preserve explicitly:

- `Room1ImageNavigationUI.InspectPhotoFragment` currently shows text but does not add `PhotoFragment` to inventory.
- ROOM1 exit checks phone, USB, and newspaper, but not the required left old-photo piece.
- inventory persists, but no actual ROOM1→ROOM2 or ROOM2→ROOM3 scene transition exists.
- no shared timer, target-use, item-removal, save/load, or room-progress persistence contract exists.
- the current build settings still do not establish ROOM2/ROOM3 scenes.

Run the existing ROOM1 smoke test before modifying shared code and record the result.

## 4. Collaboration and merge guardrails

ROOM1 remains another contributor's work surface. Preserve it by default:

- prefer new ROOM2/ROOM3 files over edits to ROOM1 files;
- keep `InventoryManager` edits additive and limited to the shared interface ROOM2/ROOM3 actually require;
- do not restructure `Room1ImageNavigationUI`, `Room1PrototypeUI`, or ROOM1 assets;
- fix the ROOM1 photo-fragment acquisition/exit gap in a separate commit from inventory changes;
- before each shared-file commit, fetch the contributor branch and review overlap;
- retain existing ROOM1 public behavior and smoke coverage;
- resolve future merge conflicts by preserving both the contributor's latest ROOM1 behavior and the Specs' cross-room item contract, not by taking an entire side wholesale.

## 5. Design direction

Use three modules per room:

```text
RoomNRules          pure puzzle state and transition results
RoomNGameController Unity/shared-system coordination
RoomNPrototypeUI    placeholder presentation and input forwarding
```

### Rules module interface

The Rules module must hide puzzle state transitions behind a small interface. It must not know about:

- `MonoBehaviour`, scenes, GameObjects, Sprite, Canvas, or input devices;
- inventory UI or item dragging;
- animations, audio, or final images;
- persistence implementation.

Tests call the same Rules interface used by the controller.

### Controller module interface

The controller:

- translates shared inventory/room interactions into Rules requests;
- applies successful results to inventory and View state;
- converts refusal results into player feedback;
- owns no visual layout;
- does not reimplement puzzle rules already held by Rules.

### View module interface

The View:

- displays current room state and confirmed clue text;
- forwards clicks, text/keypad input, and placeholder item-target actions;
- does not decide whether a puzzle succeeds;
- keeps images and hotspot/layout data replaceable.

Do not copy `Room1PrototypeUI` or `Room1ImageNavigationUI` into two monolithic files and then modify them independently. After ROOM1 item/inventory UX passes its integration test, execute Step 6.1 in [`ROOM1_ITEM_INVENTORY_UX_PLAN.md`](ROOM1_ITEM_INVENTORY_UX_PLAN.md): extract only interaction mechanisms with real ROOM2 consumers, then reuse those modules from ROOM2. Keep room puzzle meaning in room-specific Rules/Controllers and avoid a universal room-object base class.

## 6. Ambiguity policy

Implement confirmed behavior; reserve a named integration point for unresolved behavior.

| Unresolved area | First-pass treatment |
|---|---|
| Drag/drop and selected-item use | ROOM2 playable UX uses inventory-item drag/drop onto room targets. Keep target callbacks independent of pointer mechanics so rule/controller tests can invoke the same item-target request directly. Selected-item-then-click may remain a developer fallback but is not the intended ROOM2 player path. |
| Item consumption after use | Preserve the item's identity and mark room progress separately unless the final shared contract explicitly requires consumption. Do not silently remove items. |
| Transition gate vs prior-room backtracking | Implement a transition-eligibility check and missing-item result. Do not build backtracking or commit to irreversible transition until the owner chooses the policy. Never fabricate missing items. |
| Timer | Display/use the shared timer only if ROOM1 provides a stable contract. Do not create a second timer. |
| Save/load and persistence lifetime | Keep Rules state in plain C# values without Unity object references, but do not implement save/load or choose a serialization format without the shared contract. |
| Rewarded-ad hints | No ad SDK or reward flow. Reserve location-only hint text data; never grant an item or complete progress. |
| Final images and hotspots | Use labeled placeholder panels/buttons and replaceable image references. Do not tune final coordinates. |
| ROOM3 mirror requirement for the later ending | Record `mirror evidence seen` independently. Keep ROOM3 exit behavior aligned with the current ROOM3 Spec; expose a future transition gate without silently making the mirror mandatory now. |

A placeholder must not report false gameplay success. Developer-only controls may drive Rules or controller smoke tests, but they do not count as the playable user path and must be hidden from normal play. If the final shared item-selection contract is still unavailable, finish Rules/controller verification and stop that UI integration step rather than pretending an item was used.

## 7. Planned file shape

Exact folders may be adjusted to match the final ROOM1 convention, but keep ownership local. Scene files are intentionally absent from this list until Step 0 confirms whether the project uses separate scenes or runtime-created room surfaces:

```text
Assets/Scripts/Room2/Room2Rules.cs
Assets/Scripts/Room2/Room2GameController.cs
Assets/Scripts/Room2/Room2PrototypeUI.cs

Assets/Scripts/Room3/Room3Rules.cs
Assets/Scripts/Room3/Room3GameController.cs
Assets/Scripts/Room3/Room3PrototypeUI.cs

Assets/Tests/EditMode/Room2RulesTests.cs
Assets/Tests/EditMode/Room3RulesTests.cs
Assets/Editor/Room2BatchSmokeTest.cs
Assets/Editor/Room3BatchSmokeTest.cs
```

Potential shared edits must be minimal and additive:

```text
Assets/Scripts/IInventoryAccess.cs       small interface used by controllers and test fakes
Assets/Scripts/InventoryManager.cs       implement selected-item query/clear and add-once behavior
InventoryItemType declaration            add required ROOM2/ROOM3 item identities
Assets/Scripts/Room1GameController.cs    collect/check the left photo piece only
Assets/Scripts/Room1ImageNavigationUI.cs route photo interaction to the controller only
ProjectSettings/EditorBuildSettings.asset only after scene names and transitions are confirmed
```

The inventory seam to confirm through the first red/green slice is intentionally small:

```text
HasItem(type)
AddItemOnce(type, sprite)
TryGetSelectedItem(out type)
ClearSelection()
```

Do not add target names, room rules, USB/computer knowledge, or sink/photo knowledge to this interface. Do not add item removal until an approved consumption rule needs it.

Do not place ROOM2/ROOM3 puzzle rules inside `InventoryManager`.

## 8. Required item identities

Bind final names to the shared item registration convention after ROOM1 inspection. Required domain identities are:

### Carried into ROOM2

- USB
- old-photo left piece

### Acquired in ROOM2

- old metal hook
- sink photo X
- sink photo Y
- sink photo Z
- sink photo W
- old-photo right piece

### Acquired in ROOM3

- letter L
- letter B
- letter U
- letter M
- clean tissue

The ROOM2 sink photos and the old-photo pieces are separate item families. ROOM3's album must reject sink photos.

## 9. ROOM2 Rules slice

### Progress facts

Represent at least:

- USB successfully used / computer memo available;
- hook acquired;
- sink drained;
- four sink photos made available, then acquired together through one sink collection interaction as four distinct item identities;
- reveal/inspection status for X, Y, Z, W;
- right old-photo piece acquired;
- exit keypad unlocked;
- onward-transition eligibility result.

### Confirmed transitions

1. USB unavailable → computer memo remains unavailable.
2. USB used → memo becomes available and remains reopenable.
3. Hook collected once → duplicate collection refused.
4. Sink by hand → refusal; sink unchanged.
5. Hook used on sink → sink drains once.
6. Photos before drain → unavailable.
7. After drain, one sink collection interaction adds the four distinct X/Y/Z/W photo items exactly once.
8. Each X/Y/Z/W photo is applicable to the enlarger; unrelated items are refused without consumption. Inspecting an applicable photo makes its corresponding mapping reinspectable:
   - X=1
   - Y=2
   - Z=3
   - W=4
9. The right old-photo piece is available from an ordinary ROOM2 drawer with no additional puzzle prerequisite; it is collected once and remains separate and blurry.
10. Wrong keypad code → locked, retry allowed.
11. `3412` → keypad unlocks permanently.
12. Onward progression request checks recoverable access to both old-photo pieces and returns eligible or a specific missing-item result without fabricating anything. Whether that result blocks transition or enables backtracking remains unresolved.

### ROOM2 placeholder View

Build it from stateful room objects rather than full-screen images that encode puzzle state. Reuse the shared field-item presentation, inventory metadata, and item-target drag contracts extracted after ROOM1 integration; do not duplicate ROOM1 modal code.

Provide labeled surfaces for:

- computer and reopenable memo;
- hook pickup;
- sink and drain state;
- four photo pickups;
- enlarger with individual X/Y/Z/W inspection choices;
- right-photo drawer and blurry-photo inspection;
- exit keypad;
- message/refusal area.

Developer tests may invoke Rules/controller item-target requests directly, but the normal ROOM2 placeholder player path must expose inventory drag/drop. Both paths call the same controller request.

## 10. ROOM3 Rules slice

### Progress facts

Represent at least:

- L/B/U/M acquisition and fitted status;
- ALBUM completion and cabinet unlock;
- activity-album inspection availability;
- left/right old-photo placement;
- completed clear five-person photo;
- gaze clue availability;
- directional drawer unlock;
- interview notice availability/reinspection;
- tissue acquisition;
- mirror cleaned;
- face-match/neck-mark evidence seen;
- current calendar year/month/day;
- exit open and ROOM3 completion.

### Confirmed transitions

1. A starts fixed in the ALBUM lock; L/B/U/M may be acquired from their specified locations in any order, once each.
2. Each acquired letter has its corresponding target position. Missing/wrong placement → cabinet remains locked and correction remains possible.
3. ALBUM complete → cabinet remains unlocked.
4. Cabinet exposes only the activity album in this slice.
5. The album exposes distinct left/right placement areas. Either actual piece may be placed first, but each must use its matching area; one placed piece remains incomplete.
6. Both actual old-photo pieces correctly placed → clear five-person photo.
7. Sink photo or unrelated item offered → refused without consumption.
8. Completed photo inspection → gaze sequence available: right, down, left, up.
9. Wrong direction sequence → drawer locked, retry allowed.
10. right/down/left/up → drawer unlocks permanently.
11. Notice exposes both 2019-05-17 and actual interview date 2019-05-20 and remains reopenable.
12. The clean tissue is collected from the coffee table. Mirror use without tissue → refusal.
13. Tissue used → mirror remains clean. Inspecting the clean mirror records that the face/neck evidence was seen; cleaning alone and evidence inspection remain distinguishable facts.
14. Calendar set to 2019-05-17 or another date → exit remains closed.
15. Calendar set to 2019-05-20 → exit opens automatically; ROOM3 completion occurs when the player uses the open exit.
16. Repeated completion interactions do not duplicate items or roll state backward.

### ROOM3 placeholder View

Provide labeled surfaces for:

- L under the sofa cushion, B under the coffee-table magazine, U behind the picture frame, and M at/in the TV cabinet;
- ALBUM cabinet lock with A already fixed and explicit L/B/U/M target positions;
- the sole activity album and two photo-placement slots;
- completed photo and gaze inspection;
- directional input drawer;
- interview notice;
- tissue pickup and dirty/clean mirror;
- adjustable year/month/day calendar;
- exit and message/refusal area.

Do not create final handwriting, mirror, group-photo, calendar, or living-room art.

## 11. Shared-system integration order

### Step 0 — verify the imported ROOM1 baseline

1. Confirm `f9bb031` includes imported ROOM1 commit `2e39382` and record any newer contributor commits.
2. Run ROOM1 smoke coverage.
3. Confirm `IRoom1View`, `Room1ImageLibrary`, persistent inventory, and current item events behave as described in §3.
4. Record the absence of target-use, timer, and scene-transition contracts rather than designing them implicitly.
5. Use the established runtime-created UI/controller convention for placeholder rooms; defer final scene-transition wiring until its policy is approved.

### Step 1 — fix the cross-room ROOM1 item contract

1. Add a controller action that acquires `PhotoFragment` exactly once.
2. Route the image-UI photo hotspot through that action.
3. Require the actual left photo piece, in addition to existing ROOM1 requirements, before ROOM1 clear/progression.
4. Extend ROOM1 smoke coverage for acquisition, duplicate prevention, and missing-piece refusal.
5. Do not add actual scene loading in this step.

### Step 2 — implement the inventory seam test-first

Confirmed test seams:

- `IInventoryAccess` for controller/fake interaction;
- existing ROOM1 public controller behavior for regression;
- no tests against inventory private lists, slot widgets, or pointer internals.

For each method, write one failing behavior test, implement only enough to pass, then continue. Preserve existing `ItemUsed` and newspaper-combination behavior.

### Step 3 — implement pure Rules test-first

1. Add one ROOM2 Rules behavior test and minimal implementation per vertical slice.
2. Add one ROOM3 Rules behavior test and minimal implementation per vertical slice.
3. Verify every confirmed transition and refusal without loading Unity scenes.
4. Keep item IDs as domain inputs/results rather than reaching into inventory globals.

### Step 4 — bind Rules to the shared inventory seam

1. Add the required item identities using the final ROOM1 convention.
2. Prefer additive methods/events over changing existing ROOM1 behavior.
3. Provide only what controllers need now: availability, selected-item query/clear, and add-once behavior. Do not add remove/transform behavior until its policy is approved.
4. Keep newspaper combination behavior passing unchanged.
5. Run ROOM1 smoke tests immediately after this step.

### Step 4.5 — extract shared interaction primitives with the first ROOM2 consumers

1. Complete ROOM1 item/inventory integration and its manual smoke path first.
2. Follow Step 6.1 of [`ROOM1_ITEM_INVENTORY_UX_PLAN.md`](ROOM1_ITEM_INVENTORY_UX_PLAN.md).
3. Reuse the proven field-item choice/presentation and inventory metadata mechanisms for ROOM2 hook/photos/right-piece objects instead of copying ROOM1 View code.
4. Add an item-target contract shared by direct controller tests and ROOM2 drag/drop targets.
5. Keep ROOM1 and ROOM2 puzzle-specific state/results in their own controllers and Rules.
6. Verify ROOM1 behavior before and after extraction.

### Step 5 — implement ROOM2 placeholder flow

1. Create controller and placeholder View from stateful room objects and the extracted interaction primitives.
2. Bind inventory acquisition/use through the shared seam.
3. Implement memo, sink, photos, enlarger, old-photo drawer, keypad, and transition-eligibility behavior.
4. Add ROOM2 batch smoke coverage.
5. Verify ROOM1 still passes.

### Step 6 — implement ROOM3 placeholder flow

1. Create controller and placeholder View.
2. Bind letters, album slots, tissue, and prior-room old-photo items.
3. Implement gaze, direction lock, notice, mirror state, calendar, and exit.
4. Add ROOM3 batch smoke coverage.
5. Verify ROOM1 and ROOM2 still pass.

### Step 7 — verify room continuity without choosing deferred policy

1. Verify ROOM1 supplies USB and left photo through the real shared contract.
2. Verify ROOM2 preserves the left piece and supplies the right piece.
3. Verify ROOM3 accepts only those two old-photo pieces for album completion.
4. Bind transition eligibility to the owner-selected gate/backtracking policy only after that choice is approved.
5. Confirm missing-item hints identify locations only and never grant items.

### Step 8 — manual Unity validation

Run the acceptance checklist in §13 with placeholder visuals. Record UX issues separately from rule defects.

### Step 9 — later asset pass

After expected images are supplied:

1. replace backgrounds and object images;
2. align hotspots and responsive layout;
3. replace placeholder modals with final clue surfaces;
4. add animations/audio/effects;
5. polish the already-required drag/drop presentation without changing its controller requests;
6. rerun all rule, smoke, and manual flows.

## 12. Commit boundaries

Keep review and merge conflict resolution small:

1. `docs: add room specifications and implementation plan`
2. `fix: carry room 1 photo fragment into later rooms` — include its regression tests
3. `feat: add minimal shared inventory access seam` — include seam tests
4. `feat: add room 2 rule slices` — commit only green vertical slices with their tests
5. `refactor: extract shared room interaction primitives` — only with ROOM1 regression coverage and real ROOM2 consumers
6. `feat: add room 2 placeholder flow` — include drag/drop player path and smoke coverage
7. `feat: add room 3 rule slices` — commit only green vertical slices with their tests
8. `feat: add room 3 placeholder flow` — include its smoke coverage
9. `test: verify room 1 to room 3 continuity`

Do not mix final asset work into these commits.

## 13. Verification checklist

### Automated Rules

- ROOM2 accepts only `3412` for keypad unlock.
- ROOM2 memo and each X/Y/Z/W mapping remain reopenable.
- sink cannot drain by hand or without the hook.
- hook/photos/right piece cannot duplicate.
- ROOM3 cabinet requires ALBUM.
- album requires the two correct old-photo pieces and rejects sink photos.
- direction drawer accepts only right/down/left/up.
- calendar opens the exit only at 2019-05-20, not 2019-05-17.
- repeated interactions do not roll state backward.

### Automated integration/smoke

- existing ROOM1 smoke remains passing.
- ROOM1 items remain available on ROOM2 entry under the chosen continuity policy.
- ROOM2 old-photo pieces remain separate and arrive in ROOM3.
- shared newspaper combination still works.
- no item is directly fabricated to repair continuity.
- ROOM2 and ROOM3 complete end to end with placeholder UI.

### Manual Unity

- every placeholder target is discoverable and clickable.
- refusal messages explain the missing prerequisite.
- modal close/reopen works.
- keypad and direction input can be corrected after errors.
- clue text is legible at the target reference resolution.
- selected item does not accidentally activate an unrelated target.
- ROOM3 mirror evidence state is captured for later ending integration.

## 14. Definition of done for the first pass

The ROOM2/ROOM3 placeholder implementation is done when:

- all confirmed Specs' rule transitions are implemented and tested;
- both rooms can be completed through placeholder UI;
- required items remain distinct and do not duplicate;
- clues can be reinspected;
- ambiguous mechanics remain unimplemented behind explicit integration points;
- ROOM1 behavior remains passing;
- no final asset, drag/drop, ad, ROOM4, ROOM5, or ending work was accidentally pulled into scope;
- the user can manually play the complete ROOM2 and ROOM3 flows and report UX/content changes independently of rule correctness.
