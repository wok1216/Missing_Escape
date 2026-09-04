# ROOM3 Gameplay/Product Specification

**Status:** Approved for implementation. This is the observable gameplay/product contract; Unity structure remains in `ROOM3_DESIGN.md`.

## 1. Source and context binding

This specification is bound to:

- the confirmed ROOM3 intent on branch `room2-minju`;
- the curated ROOM3 asset set at commit `a970bb1`, whose visible object locations, five-slot direction lock, and `2014 축제 준비위원회` album identity are approved product inputs;
- [`ROOM2_SPEC.md`](ROOM2_SPEC.md), especially its fixed compact inventory drag/drop, item-family separation, one-time acquisition, refusal, reinspection, and progress-state conventions; and
- the cross-room continuity context in [`ROOM2_ROOM3_IMPLEMENTATION_PLAN.md`](ROOM2_ROOM3_IMPLEMENTATION_PLAN.md) only where it states already-confirmed product behavior rather than Design or implementation shape.

This specification states required player-observable outcomes. It does not approve a class hierarchy, file layout, scene graph, prefab plan, input implementation, animation, font, or test harness.

Throughout this specification:

- **Confirmed** means required by the supplied ROOM3 intent.
- **Integration assumption** means required for cross-room continuity but not yet guaranteed by a concrete shared-system contract.
- **Design/TBD** marks an unresolved presentation or integration choice that implementation must not silently decide in the Spec layer.

## 2. Purpose, success terminal, and non-goals

### Purpose

Define the bounded ROOM3 living-room experience as two distinct cabinet-related stages followed by the existing album/photo/date exit chain:

1. collect and place `L`, `B`, `U`, and `M` on the central room letter board, where `A` starts fixed and the completed board visibly yields the clue word `ALBUM`;
2. use that clue on a separate five-position English combination lock on the china cabinet;
3. after the cabinet unlocks, discover the activity-album cut-out, combine the two actual old-photo pieces in inventory, place the combined old photo into the cut-out, read the gaze clue, set the direction drawer lock, acquire the interview notice/date clue, set the calendar to `2019 / 05 / 20`, and leave for ROOM4;
4. support the independent tissue/mirror story branch without making it an exit gate.

### Player-visible success terminal

ROOM3 succeeds when the wall calendar is set to `2019 / 05 / 20`, the exit door opens automatically without a separate password submission, and the open exit permits transition to ROOM4. Setting `2019 / 05 / 17` or any other date must not open the door. The student interview notice is scoped only to one-time acquisition into ROOM3 inventory and ROOM3 reinspection; ROOM3 exit is not gated by any future notice use, and later-room semantics remain outside this Spec.

### Explicit non-goals

This specification does not:

- implement code or prescribe Unity scenes, scripts, prefabs, hierarchy, classes, packages, files, or APIs beyond the approved player-visible asset facts;
- prescribe exact pointer gestures, source-object move/open gestures, arrow widgets, hit coordinates, snap behavior, font assets, visual effects, sound, animations, or control layout;
- choose the exact decoy letters, candidate ordering, initial combination, or art for the china-cabinet lock, except for the observable constraints below;
- redesign ROOM1, ROOM2, or their owned/shared systems;
- permit the old-photo pieces to combine before the activity album/event page and empty cut-out area have been discovered;
- treat the ROOM2 sink photos `X/Y/Z/W` as old-photo pieces or ROOM3 album inputs;
- describe the school album as an official graduation album;
- identify an attacker or establish more about the attack than the confirmed mirror evidence supports;
- make the mirror story discovery a prerequisite for the calendar, exit, or ROOM4 transition;
- impose one total order on independent branches beyond actual puzzle prerequisites;
- add a timer rule, penalty, required hint or advertisement/rewarded-ad assistance, alternate exit condition, or additional cabinet contents for this slice.

## 3. Preconditions and carried-item assumptions

### Confirmed preconditions and continuity invariant

- ROOM3 is a living room.
- ROOM1, ROOM2, and ROOM3 form a mechanically connected item-continuity chain. ROOM4 has narrative continuity, but this Spec does not require, specify, or reconcile any ROOM4 use/carry prerequisite for the ROOM3 student interview notice.
- Completing ROOM3's activity-album photo puzzle requires two actual, distinct old-photo items:
  - the ROOM1 left/first piece, depicting or indicating four people;
  - the ROOM2 right/second piece, depicting or indicating one person and still blurry.
- The pieces have not been combined, completed, or clarified in ROOM2.
- In ROOM3, the two pieces remain separate and cannot be combined until the unlocked activity album/event page and empty cut-out photo area have first been discovered.
- The player must not be stranded in ROOM2 or ROOM3 without recoverable access to either required old-photo piece. The owner-approved policy may either **(A)** gate the relevant room transition until its required prior-room items are acquired or **(B)** permit revisit/backtracking so the actual missing items can be recovered. This specification does not require both policies and does not choose between them.
- A missing old-photo piece must not be fabricated, directly granted, spawned into inventory, or auto-completed as recovery. ROOM2 consumes its USB after successful computer use, so USB ownership is not a ROOM3 precondition.

### Established ROOM2 product conventions applied to ROOM3

ROOM3 must preserve these conventions where applicable:

- gameplay progress facts are represented separately from presentation sprites or current visual assets;
- stateful/pickup objects are independent from stable background art;
- item-to-target use uses the proven fixed-inventory drag/drop grammar rather than adding a second selected-item normal path;
- one-time acquisitions do not duplicate on repeat inspection;
- refused attempts are observable and do not silently succeed;
- clues and progressed surfaces remain reinspectable;
- item families remain separate and cannot substitute for each other;
- presentation is replaceable without changing puzzle meaning;
- the supplied ROOM3 art fixes the visible letter-source mapping, five-slot direction lock, and `2014 축제 준비위원회` album identity;
- missing final art must not block functional implementation: render a clearly localized placeholder first, record the missing-asset request, and replace it later without changing Controller state;
- player input must not leak hidden answers, internal state names, or future clue results.

### Integration assumptions and open continuity choices

- **Integration assumption:** once acquired, the ROOM1 and ROOM2 old-photo pieces survive mechanically connected progression as distinct, usable items without duplication; if either is not yet acquired, the chosen policy preserves recovery access.
- **Integration assumption:** ROOM3 can use the shared acquisition, fixed-inventory drag/drop, inspection, and item-target refusal semantics proven in ROOM2.
- **Integration assumption:** if a shared timer exists, ROOM3 integration does not accidentally reset, duplicate, or stop it. No ROOM3-specific timer behavior is confirmed.
- **Design/TBD:** the exact shared inventory, cross-scene handoff, save/load, and persistence lifetime contract.

## 4. Observable flow and dependency graph

Required dependencies are:

```text
Find L + B + U + M in any order
        ↓
Place letters on the central room letter board in strict order L → B → U → M
(A starts fixed; only the current expected owned letter is accepted)
        ↓
Completed board visibly yields clue word ALBUM
        ↓
Set separate china-cabinet English combination lock to A/L/B/U/M
        ↓
Cabinet unlocks → inspect/open activity album and discover empty cut-out photo area
        ↓
Combine ROOM1 left piece + ROOM2 right piece in inventory into one combined old photo
        ↓
Drag combined old photo onto the album cut-out area
        ↓
Completed clear five-person photo
        ↓
Inspect the five-person gaze arrangement clue from left to right: ↑ ↓ ← ↓ →
        ↓
Set five-position direction drawer lock to ↑ / ↓ / ← / ↓ / →
        ↓
Acquire/inspect 학생 면담 통지서 → actual interview date 2019-05-20
        ↓
Set calendar to 2019 / 05 / 20
        ↓
Exit opens automatically → ROOM4 transition
```

A separate branch is independently completable:

```text
Collect clean tissue → use it on obscured mirror → inspect face match and neck mark
```

Letter items may be collected in any order, but board placement order is strict. Completing the board yields the clue `ALBUM`; it does not itself unlock the china cabinet. The cabinet unlocks only through the separate five-position combination lock. The tissue/mirror branch may occur whenever its own prerequisite is met and is non-gating. Objects such as the letter board, combination lock, direction lock, mirror, calendar, and exit may be inspected or attempted early; they advance only when their contracts are satisfied.

## 5. Object and item catalog

| Object/item | Initial/source state | Required observable role and persistence | Acquisition / use status |
|---|---|---|---|
| Central room letter board `A` | `A` starts fixed on the board | Shows the start of the clue word; accepts later letters only in expected order; completed board visibly reads `ALBUM` | Fixed room state |
| Sofa cushion | Initially covers the `U` item and its hotspot | Moving it slightly changes and persists the cushion presentation, immediately revealing a separate `U` item layer/hotspot | Stateful room object; exact move gesture is Design-owned |
| Coffee-table magazine | Initially covers the `M` item and its hotspot | Moving it changes and persists the magazine presentation, immediately revealing a separate `M` item layer/hotspot | Stateful room object; exact move gesture is Design-owned |
| Picture frame | Initially covers/obscures the `L` item and its hotspot | Moving/offsetting it changes and persists the frame presentation, immediately revealing a separate `L` item layer/hotspot | Stateful room object; exact move gesture is Design-owned |
| Ordinary TV-cabinet compartment/object | Initially covers/contains the `B` item and its hotspot; this is not the separately locked china cabinet | Opening or moving it changes and persists its presentation, immediately revealing a separate `B` item layer/hotspot | Stateful room object; exact open/move gesture is Design-owned |
| Letter `L` | Initially hidden behind the unshifted picture frame | After the frame is moved, appears as a separate collectible item/layer; accepted only as the first placed movable board letter | One-time acquisition; acquiring it removes only the `L` item/layer; source object remains moved; accepted board placement later fixes it to board state and it is no longer carried/draggable |
| Letter `B` | Initially hidden inside the closed ordinary TV-cabinet compartment/object | After the compartment is opened, appears as a separate collectible item/layer; accepted only after `L` is fixed | One-time acquisition; acquiring it removes only the `B` item/layer; source object remains open; accepted board placement later fixes it to board state and it is no longer carried/draggable |
| Letter `U` | Initially hidden beneath the unmoved sofa cushion | After the cushion is moved, appears as a separate collectible item/layer; accepted only after `L` and `B` are fixed | One-time acquisition; acquiring it removes only the `U` item/layer; source object remains moved; accepted board placement later fixes it to board state and it is no longer carried/draggable |
| Letter `M` | Initially hidden beneath the unmoved coffee-table magazine | After the magazine is moved, appears as a separate collectible item/layer; accepted only after `L`, `B`, and `U` are fixed | One-time acquisition; acquiring it removes only the `M` item/layer; source object remains moved; accepted board placement later fixes it to board state and it is no longer carried/draggable |
| China-cabinet English combination lock | Separate five-position adjustable/cycling lock; initial value is not `ALBUM` | Auto-unlocks immediately when all five positions match `A/L/B/U/M`; any other value remains locked and adjustable | Room object; positions remain adjustable until solved, then the lock target/control is retired as inactive |
| Locked china cabinet | Initially locked behind the combination lock | Opens only after the separate lock is set to `ALBUM`; remains unlocked afterward | Room object |
| `2014 축제 준비위원회` activity album | Inside the unlocked cabinet | The only selectable/investigable cabinet content in this slice; the event page dated `2014.09.21` and its cut-out remain reinspectable | Retained accessible clue; inventory status not required |
| ROOM1 left old-photo piece | Carried distinct item; four people | Remains separate until the activity album/event page and empty cut-out area are discovered; then can combine only with the ROOM2 right piece | Cross-room retained item; replaced by the combined old photo only on valid post-discovery combination |
| ROOM2 right old-photo piece | Carried distinct blurry item; one person | Remains separate until the activity album/event page and empty cut-out area are discovered; then can combine only with the ROOM1 left piece | Cross-room retained item; replaced by the combined old photo only on valid post-discovery combination |
| Combined old photo | Created only by combining the ROOM1 left piece and ROOM2 right piece after cut-out discovery | Draggable inventory item accepted by the album cut-out area; wrong targets preserve ownership | One-time combined item; removed from carried inventory only after successful cut-out placement |
| Completed group photo | Produced only when the combined old photo is placed into the discovered album cut-out | Clear five-person committee photo; all faces identifiable; remains closely inspectable | Persistent album clue; exact representation Design/TBD |
| Directional drawer lock | Separate locked drawer with five adjustable/cycling direction positions | Auto-unlocks immediately when the five positions align as `↑ / ↓ / ← / ↓ / →`; any other arrangement remains locked and adjustable | Room object; positions remain adjustable until solved, then the lock target/control is retired as inactive |
| `학생 면담 통지서` | Inside directional drawer | One-time acquired ROOM3 inventory item; shows creation and actual interview dates; remains inspectable/reinspectable during ROOM3 | Retained ROOM3 inventory clue; no ROOM4 use/carry prerequisite is specified |
| Clean tissue | On coffee table | Collectible once and applicable to the mirror | One-time acquisition; consumed only on successful mirror cleaning while cleaned state persists |
| Mirror | Initially obscured by dust/stains | Cannot identify the face until cleaned; cleaned state and discovery persist | Room object; transformed state |
| Analog numeric calendar | Wall-mounted | Adjustable year/month/day control for the exit date | Room object; input may be retried |
| Exit door and formula | Door initially closed; `yyyy + mm + dd` displayed above it | Opens automatically only at the actual interview date; permits ROOM4 transition | Persistent room progress |

**Separation rule:** ROOM2's sink photos `X/Y/Z/W` are a separate code-clue set. They are not accepted by the old-photo combine action, activity-album cut-out area, central letter board, or china-cabinet lock and must never be conflated with either old-photo piece, the combined old photo, or the completed group photo.

## 6. Puzzle contracts

### 6.1 Central `ALBUM` letter board

- The board is visible in the room and begins with `A` fixed.
- The player can acquire distinct `L`, `B`, `U`, and `M` letter items at the specified locations.
- Each movable letter uses the same stateful-container/separate-content pattern while preserving its confirmed location:
  - `L` is revealed by moving/offsetting the picture frame;
  - `B` is revealed by opening or moving its ordinary TV-cabinet compartment/object, not by unlocking the separately locked china cabinet;
  - `U` is revealed by moving the sofa cushion;
  - `M` is revealed by moving the coffee-table magazine.
- Each source object has a persistent moved/open state. Its one-shot source hotspot retires immediately after that transition; only the newly revealed letter hotspot remains until acquisition.
- Before its source object is moved/opened, the corresponding letter item and pickup hotspot remain hidden.
- Moving/opening the source object changes and persists that source object's presentation and immediately reveals a separate letter Sprite/layer/hotspot.
- Revealing a letter never auto-acquires it; the player separately confirms/acquires the revealed letter.
- Acquiring a revealed letter removes only that letter Sprite/layer/hotspot; the source object remains moved/open.
- Source-object moved/open facts, letter-revealed facts, and letter-owned facts are determined by room/controller state, not by reading the background Sprite or current art asset.
- Exact source-object move/open gestures and art implementation are Design concerns.
- The coffee-table puzzle image is the stable base surface. Clicking or dropping on the board does not navigate to or swap in a second background; tissue, magazine, revealed `M`, and board progress are independently composited over that base.
- The board uses the fixed compact inventory drag/drop grammar for item-to-target use directly on the coffee-table surface.
- The board's expected movable-letter order is strictly `L → B → U → M`.
- Only the current expected letter is accepted, and only if the player owns that distinct letter item.
- A wrong, out-of-order, already-fixed, unowned, or unrelated item is refused without loss, duplication, or progress rollback.
- Each accepted letter becomes fixed board state and is no longer carried or draggable as a reusable item.
- Completing the board visibly yields the clue word `ALBUM` and remains reinspectable.
- Completing the board does not unlock the china cabinet, open the activity album, or bypass the cabinet combination lock.

### 6.2 China-cabinet English combination lock

- The china cabinet is protected by a separate five-position English combination lock that reads as a rotating/cycling letter lock.
- Each of the five positions is independently adjustable/cyclable.
- Each position draws from the same deliberately limited candidate pool: the five solution letters `A`, `L`, `B`, `U`, and `M`, plus exactly three or four decoy letters, for eight or nine total candidates.
- The candidate pool is not the full alphabet.
- The exact decoy identities, candidate order, initial non-solution value, gesture/control widgets, font, snap behavior, and animation are Design/TBD.
- The initial lock value must not already be `ALBUM`.
- As soon as the full five-position arrangement matches `A/L/B/U/M`, the lock auto-unlocks immediately and releases the cabinet; no separate submit or confirm action is required.
- Successful unlock must provide clear perceptible feedback that the lock released, then remain unlocked. The exact combination of visual state, short message, sound, and animation belongs to Design.
- After successful unlock, the lock is retired as an interaction target: its adjustment hotspot/control becomes inactive and cannot receive further input.
- The newly unlocked china cabinet becomes the relevant active object.
- The retired lock may disappear or remain as a non-interactive unlocked visual per Design.
- Any other combination leaves the cabinet locked and adjustable without false-success feedback or progress loss.
- Once unlocked, the cabinet remains unlocked and repeat lock manipulation is impossible; repeat cabinet interaction does not relock it or duplicate unlock progress.

### 6.3 Cabinet album identity and removed-photo discovery

- In this slice, the unlocked cabinet exposes no selectable/investigable content other than the school-related `2014 축제 준비위원회` activity album.
- It is a school-event activity record, not an official graduation album.
- Opening it exposes the `2014 축제 준비위원회` event page dated `2014.09.21`.
- The group-photo area on that page is empty because the photo was deliberately cut out. The player can learn both the album's identity and that the group photo was intentionally removed.
- The album and this information remain available for later reinspection.

### 6.4 Old-photo discovery, inventory combination, and album placement

- Opening the event page exposes an empty cut-out photo area.
- Discovering the unlocked activity album/event page and its empty cut-out photo area is the observable trigger that enables inventory combination for the old-photo pieces.
- Before that cut-out discovery, the ROOM1 left old-photo piece and ROOM2 right old-photo piece remain separate and cannot be combined prematurely.
- After cut-out discovery, exactly the ROOM1 left old-photo piece plus the ROOM2 right old-photo piece can combine in inventory into one combined old-photo item.
- A valid combination removes/replaces the two separate old-photo pieces with the combined old-photo inventory item.
- ROOM2 sink photos and any unrelated items are rejected by the old-photo combine action without loss, consumption, substitution, or progress.
- The player then drags the combined old photo onto the album cut-out area using fixed-inventory drag/drop item-to-target use.
- Successful placement removes the combined old photo from carried inventory, displays the completed newly clear five-person group photo in the album, and enables reinspection and the gaze clue.
- A wrong target or wrong item preserves ownership and does not advance album/photo progress.
- If either actual old-photo piece is missing, the chosen continuity policy preserves a route to recover the actual piece rather than fabricating or directly granting one.
- The completed photo establishes that the four missing people and the previously unidentified fifth person belonged to the same `2014 축제 준비위원회`.

### 6.5 Gaze-direction clue

- Close inspection of the completed five-person group photo exposes one cardinal gaze direction for each person, read from left to right:
  - person 1 = left
  - person 2 = up
  - person 3 = down
  - person 4 = right
  - person 5 = left
- The resulting drawer-lock arrangement is exactly `↑ ↓ ← ↓ →`.
- The clue is unavailable as a completed-photo observation before the combined old photo has been placed into the album cut-out.
- The photo and direction information remain reinspectable after discovery.

### 6.6 Directional drawer lock

- The separate drawer starts locked behind the supplied five-position adjustable/cycling direction lock.
- The lock is analogous to the china-cabinet English combination lock, but each position cycles only the four direction candidates: up, right, down, and left.
- Each of the five positions is independently adjustable/cyclable.
- As soon as the full five-position arrangement aligns as up, down, left, down, right (`↑ ↓ ← ↓ →`), the lock auto-unlocks immediately and releases the drawer; no separate submit or confirm action is required.
- Successful unlock must provide clear perceptible feedback that the lock released, then remain unlocked. The exact combination of visual state, short message, sound, and animation belongs to Design.
- After successful unlock, the lock is retired as an interaction target: its adjustment hotspot/control becomes inactive and cannot receive further input.
- The newly unlocked directional drawer becomes the relevant active object.
- The retired lock may disappear or remain as a non-interactive unlocked visual per Design.
- Any other arrangement leaves the drawer locked and adjustable without false-success feedback or progress loss.
- Exact pointer gesture, arrow assets/font, snap controls, and feedback presentation are Design concerns.
- Once unlocked, the drawer remains unlocked, repeat lock manipulation is impossible, and the drawer exposes the notice for one-time acquisition without duplicating it.

### 6.7 Interview notice

- The drawer contains a one-time acquired inventory item, `학생 면담 통지서`.
- The notice states both:
  - document creation date: `2019-05-17`;
  - actual interview date: `2019-05-20`.
- It must remain in ROOM3 inventory and be inspectable/reinspectable with both dates distinguishable during ROOM3.
- The actual interview date, not the creation date, is the final calendar clue.
- ROOM3 exit must not be gated by any future notice use; later-room notice semantics remain outside this Spec.

### 6.8 Tissue and mirror story branch

- The clean tissue is collectible from the coffee table.
- Before cleaning, dust/stains prevent identification of the player's face in the mirror.
- Attempting to clean or resolve the mirror without the tissue does not reveal the face or neck evidence.
- Using the clean tissue successfully on the mirror cleans the mirror and consumes the tissue.
- The cleaned mirror reveals the player's face and a clear pressure/strangulation-like mark on the player's neck.
- Face-match recognition requires both observations: the cleaned-mirror face and the completed group photo. If the completed photo was already inspected, cleaning and inspecting the mirror establishes that the player is the previously unidentified fifth person. If the mirror is cleaned first, the face and neck mark remain reinspectable, and the match becomes establishable only after the completed photo is later inspected.
- The supported inference after the neck mark is observed is that the player was also attacked. The interaction must not identify an attacker or assert an exact event beyond that inference.
- Once cleaned, repeating the interaction does not dirty the mirror, require another tissue, or duplicate story progress; the revealed state remains inspectable.
- This branch is important story content but does not gate the exit under the current requirements.

### 6.9 Calendar and exit

- The wall-mounted analog numeric calendar permits adjustment of year, month, and day.
- The text above the exit reads exactly `yyyy + mm + dd`.
- Setting the calendar to `2019 / 05 / 20` opens the exit automatically. No separate password submission is required.
- Setting it to the creation date `2019 / 05 / 17`, or any other date, does not open the exit and allows continued adjustment.
- The player need not complete the mirror branch for the correct date to open the exit.
- Once open, the exit remains open, permits ROOM4 transition, and repeat interaction does not relock it or trigger duplicate completion.

## 7. Required domain progress facts

ROOM3 must preserve the following gameplay facts for the required play/session continuity. These are domain facts, not class, API, file, serialization, or Sprite requirements:

- availability of each distinct carried old-photo piece at ROOM3 entry;
- moved/open state of each letter source object: sofa cushion, coffee-table magazine, picture frame, and ordinary TV-cabinet compartment/object;
- revealed state of each separate letter item layer/hotspot for `L`, `B`, `U`, and `M`;
- acquisition status of each `L`, `B`, `U`, and `M` letter;
- fixed board status of `A`, `L`, `B`, `U`, and `M`;
- current expected board letter and whether the board clue `ALBUM` is complete/reinspectable;
- current five-position china-cabinet lock value while locked;
- whether the china-cabinet lock target/control has been retired as inactive;
- whether the china cabinet is unlocked;
- whether the activity album and deliberately cut-out event page are available for reinspection;
- whether the activity album/event page and empty cut-out photo area have been discovered;
- whether old-photo inventory combination is enabled by that discovery;
- availability/separate ownership of the left and right old-photo pieces before valid combination;
- whether the combined old-photo inventory item exists;
- whether the combined old photo has been placed into the album cut-out;
- whether the five-person photo is complete/clear and its committee identity and gaze clue are inspectable;
- current five-position direction drawer lock arrangement while locked;
- whether the direction-lock target/control has been retired as inactive;
- whether the directional drawer is unlocked;
- whether the interview notice has been acquired into ROOM3 inventory and is available for ROOM3 reinspection;
- whether the tissue has been acquired, whether it has been consumed by successful mirror cleaning, and whether the mirror has been cleaned;
- whether the cleaned-mirror face and neck mark have been inspected, and separately whether comparison with the completed group photo has established the fifth-person face match;
- the calendar's adjustable value;
- whether the exit has opened and whether ROOM3 completion/ROOM4 transition has occurred;
- recoverable access to both actual old-photo pieces until valid combination, under the owner-approved transition-gate or revisit policy.

Repeat interactions must not roll these facts backward or duplicate one-time acquisitions.

## 8. Failure and repeat-interaction contracts

Feedback wording and audiovisual presentation are Design concerns unless exact content is specified elsewhere, but refusal must be observable rather than a false success.

| Situation | Required observable outcome |
|---|---|
| Letter source object inspected before movement/opening | Its letter remains hidden; no pickup is granted |
| Sofa cushion, coffee-table magazine, picture frame, or ordinary TV-cabinet compartment/object moved/opened | That source object's moved/open presentation persists and its separate letter Sprite/layer/hotspot is immediately revealed |
| Revealed letter acquired | Only that letter Sprite/layer/hotspot is removed; its source object remains moved/open; no duplicate letter is granted on repeat inspection |
| Board attempted with a letter the player has not acquired | The board state does not change; no absent letter is fabricated |
| Board attempted with the wrong, out-of-order, already-fixed, or unrelated item | The item is not lost or consumed; board progress does not advance; retry remains possible |
| Accepted board letter targeted again | No duplicate letter, duplicate placement, or rollback occurs |
| Board completes as `ALBUM` | The clue word remains visibly inspectable, but the china cabinet remains locked until the separate lock is solved |
| China-cabinet lock value is anything other than `ALBUM` | Cabinet remains locked; the lock remains adjustable/retryable without false-success feedback or progress loss |
| China-cabinet lock initial state is inspected | It is not already set to `ALBUM` |
| China-cabinet lock reaches `ALBUM` | Cabinet auto-unlocks immediately without a separate submit/confirm action, provides clear perceptible release feedback, and retires the lock adjustment target/control as inactive |
| Retired china-cabinet lock manipulated after unlock | Input is ignored/refused without adjustment, relock, duplicate feedback, or duplicate progress; the unlocked cabinet is the active object |
| Cabinet unlocked and revisited | Cabinet remains unlocked and does not duplicate contents or unlock progress |
| Old-photo combination attempted before activity-album cut-out discovery | The two pieces remain separate; no combined old photo is created; no item is consumed or lost |
| Old-photo combination attempted with only one actual piece available | No combined old photo is created; no counterpart is fabricated or directly granted; the chosen policy either had gated this progression or preserves backtracking to recover the actual missing piece |
| Old-photo combination attempted with a sink photo or unrelated item | Combination is refused; unrelated item is not consumed; old-photo progress does not advance |
| Separate old-photo piece offered directly to the album cut-out | Placement is refused; ownership is preserved; completed photo is not displayed |
| Combined old photo offered to the wrong target | Placement is refused; combined old-photo ownership is preserved; album/photo progress does not advance |
| Combined old photo offered to the discovered album cut-out | Combined old photo is removed from carried inventory; completed clear group photo appears in the album; gaze clue becomes available |
| Completed photo or album revisited | Album identity, deliberate cut-out, clear group photo, committee relationship, and gaze clue remain inspectable as applicable |
| Direction drawer lock arrangement is anything other than `↑ ↓ ← ↓ →` | Drawer remains locked; the lock remains adjustable/retryable without false-success feedback or progress loss |
| Direction drawer lock reaches `↑ ↓ ← ↓ →` | Drawer auto-unlocks immediately without a separate submit/confirm action, provides clear perceptible release feedback, and retires the lock adjustment target/control as inactive |
| Retired direction lock manipulated after unlock | Input is ignored/refused without adjustment, relock, duplicate feedback, or duplicate progress; the unlocked drawer is the active object |
| Opened directional drawer revisited | Drawer remains unlocked and does not grant a duplicate notice |
| Directional drawer notice acquired and revisited | Notice is acquired once into ROOM3 inventory, remains reinspectable during ROOM3, and both dates remain readable and distinguishable |
| Mirror inspected/used without tissue | Face and neck evidence remain unresolved; mirror does not become clean |
| Tissue used on a wrong target | Tissue remains owned; mirror does not become clean |
| Tissue successfully used on mirror | Tissue is consumed; mirror becomes clean and its face/neck evidence becomes inspectable; a photo match is not fabricated before the completed group photo is observed |
| Completed photo inspected after the mirror evidence, or mirror inspected after the completed photo | The two actual observations establish the fifth-person face match regardless of branch order |
| Cleaned mirror revisited or cleaning repeated | Mirror remains clean and inspectable; no duplicate tissue use or story progress is required |
| Calendar set to a wrong date | Exit remains closed; calendar remains adjustable; other progress remains intact |
| Calendar set to `2019 / 05 / 17` | Exit remains closed, specifically guarding against the creation-date trap |
| Correct date set after wrong attempts | Exit opens automatically without a separate submission |
| Advertisement/rewarded-ad hint used, if such assistance exists | It provides location-only guidance, such as `ROOM 1의 서랍을 다시 확인해보세요.`; it does not grant, spawn into inventory, fabricate, or auto-complete a USB or photo piece, and viewing it is never required for solving or recovery |
| Open exit used repeatedly | Exit remains open; no duplicate completion/transition side effect is required; no future notice use gates ROOM3 exit |

## 9. Acceptance scenarios and evidence/oracles

The oracle is observed room state, exact visible clue content, distinct item/progress state, and actual transition behavior — not an implementation's self-reported success log alone.

### A. Happy path to ROOM4

**Given** ROOM3 starts with both old-photo pieces carried separately
**When** the player collects `L`, `B`, `U`, and `M`; places them on the central board in order `L → B → U → M`; observes clue word `ALBUM`; sets the separate cabinet lock to `ALBUM`; opens the cabinet and album; discovers the empty cut-out; combines the two old-photo pieces; drags the combined old photo onto the cut-out; reads `↑ ↓ ← ↓ →`; sets the directional drawer lock to `↑ / ↓ / ← / ↓ / →`; acquires/inspects the notice; and sets the calendar to `2019 / 05 / 20`
**Then** the board clue, cabinet unlock, completed photo, drawer unlock, notice, exit opening, and ROOM4 transition occur in that dependency order.

**Evidence/oracle:** direct observation of `A` initially fixed; each letter source object initially hiding its letter; source-object movement/opening persisting while a separate letter Sprite/layer/hotspot appears; separate confirmation/acquisition removing only the letter layer/hotspot; accepted board placement order; board clue `ALBUM`; separate cabinet lock state changing to `ALBUM`; activity-album cut-out discovery before old-photo combination; separate old-photo items replaced by one combined old-photo item; combined item removed only on successful cut-out placement; direction drawer lock state changing to `↑ / ↓ / ← / ↓ / →`; each locked/unlocked state; exact album title, event identity, direction clue, both notice dates, ROOM3 notice inventory/reinspection state, and `yyyy + mm + dd` text; actual open-door navigation/ROOM4 transition after the correct calendar value.

### B. Board order and cabinet separation

**Given** the player owns some or all of `L`, `B`, `U`, and `M`
**When** the player attempts to place a non-current letter, an unowned letter, an already-fixed letter, or an unrelated item on the central board
**Then** placement is refused without item loss or progress rollback.
**When** the letters are placed in strict order `L`, `B`, `U`, `M`
**Then** the board visibly reads `ALBUM`; the accepted letters are no longer carried/draggable; and the china cabinet remains locked until the separate lock is set correctly.

**Evidence/oracle:** before/after board state and inventory ownership for wrong and correct attempts; visible completed board clue; cabinet still locked immediately after board completion.

### C. China-cabinet lock candidate pool and retry

**Given** the central board clue is known or unknown
**When** the china-cabinet lock is inspected
**Then** it has five independently adjustable/cycling positions, all using the same limited pool of eight or nine candidates: `A`, `L`, `B`, `U`, `M`, plus exactly three or four decoys; it is not already `ALBUM`; and it is not a full-alphabet lock.
**When** any non-`ALBUM` combination is set
**Then** the cabinet remains locked and adjustable without false-success feedback or progress loss.
**When** the full arrangement becomes `ALBUM`
**Then** the cabinet auto-unlocks immediately without a separate submit/confirm action, provides clear perceptible release feedback, retires the lock target/control, and makes the unlocked cabinet the active object.

**Evidence/oracle:** visible/captured candidate cycle for each position; initial value capture; locked state after a wrong combination; immediate unlocked cabinet state and release feedback when the arrangement reaches `ALBUM`; failed/ignored post-unlock manipulation of the retired lock target/control; successful interaction with the unlocked cabinet.

### D. Cross-room old-photo continuity, discovery-gated combination, and item-set separation

**Given** the player obtained the left piece in ROOM1 and the blurry right piece in ROOM2 without ROOM2 combining them
**When** the player reaches ROOM3 before discovering the unlocked activity album/event page and empty cut-out area
**Then** the two pieces remain separate and cannot be combined prematurely.
**When** the cut-out area has been discovered
**Then** combining exactly the ROOM1 left piece and ROOM2 right piece replaces them with one combined old-photo inventory item; ROOM2 sink photos `X/Y/Z/W` and unrelated items are rejected without loss.
**When** only one actual old-photo piece is available
**Then** combination and clarification do not occur, no counterpart is fabricated or directly granted, and the selected gate/backtracking policy leaves the actual counterpart recoverable.
**When** the combined old photo is dragged onto the album cut-out
**Then** the combined item is removed from carried inventory and one clear, identifiable five-person group photo appears in the album.

**Evidence/oracle:** inventory/state identity across both transitions; failed pre-discovery combine attempt; cut-out discovery observation; before/after inventory state for valid combination; refusal observation using a sink photo without inventory loss; cut-out placement observation that removes only the combined item and reveals the completed photo.

### E. Album identity and intentional-removal discovery

**Given** the china cabinet has unlocked through the separate English combination lock
**When** the cabinet and school album are investigated
**Then** the only selectable/investigable cabinet content for this slice is the `2014 축제 준비위원회` activity album, its event page dated `2014.09.21` has an empty group-photo area, and the player can learn that the area was deliberately cut out.

**Evidence/oracle:** visible album title/page content and empty cut-out presentation; interaction sweep confirming no other cabinet content is selectable/investigable in this slice.

### F. Gaze clue and direction-lock refusal

**Given** the combined old photo has not been placed into the album cut-out
**When** the player inspects the area
**Then** no completed-photo gaze solution is presented.
**Given** the completed photo exists
**When** it is closely inspected
**Then** the five people reveal left/up/down/right/left in left-to-right order.
**When** the five-position direction lock is aligned to any arrangement other than `↑ / ↓ / ← / ↓ / →`
**Then** the drawer stays locked and permits continued adjustment without false-success feedback or progress loss.
**When** the full arrangement becomes `↑ / ↓ / ← / ↓ / →`
**Then** the drawer auto-unlocks immediately without a separate submit/confirm action, provides clear perceptible release feedback, retires the lock target/control, and makes the unlocked drawer the active object.

**Evidence/oracle:** direct comparison of incomplete and complete inspection states; labeled gaze observations independent of the lock configuration; visible/captured direction candidate cycling for each position; actual drawer lock state after wrong arrangements; immediate unlocked drawer state and release feedback when the arrangement reaches `↑ / ↓ / ← / ↓ / →`; failed/ignored post-unlock manipulation of the retired lock target/control; successful interaction with the unlocked drawer.

### G. Notice reinspection and creation-date trap

**Given** the direction drawer is unlocked
**When** the notice is acquired, opened, closed, and reopened after other interactions
**Then** it is acquired once into ROOM3 inventory, remains reinspectable during ROOM3, `2019-05-17` remains identifiable as creation date, and `2019-05-20` as actual interview date.
**When** the calendar is set to `2019 / 05 / 17` or another incorrect date
**Then** the exit remains closed and adjustment remains possible.
**When** it is changed to `2019 / 05 / 20`
**Then** the exit opens automatically without separate submission.

**Evidence/oracle:** repeated notice captures with labels and dates; actual closed/open exit boundary at each calendar value.

### H. Mirror branch, refusal, repeat behavior, and non-gating status

**Given** the mirror is dirty and the tissue is unavailable
**When** the player inspects or attempts to clean it
**Then** the face and neck evidence are not identifiable.
**When** the tissue is collected and successfully used on the mirror
**Then** the tissue is consumed, the mirror remains clean, and its face and neck mark become inspectable without fabricating a comparison to a photo the player has not observed.
**When** the cleaned mirror and completed group photo have both been inspected in either order
**Then** the player is established as the fifth photo person, the neck mark supports only the inference that the player was also attacked, and both observations remain reinspectable without duplicate progress.
**And given** this branch is not completed
**When** the player satisfies the date branch and sets `2019 / 05 / 20`
**Then** the exit still opens.

**Evidence/oracle:** dirty/clean mirror observations; tissue ownership before and after wrong-target and successful mirror use; separate pre-comparison face/neck observation; the same face-match result after exercising both branch orders; retained cleaned state; successful exit in a run where tissue/mirror progress remains incomplete.

### I. Reinspection and one-time stability

**Given** letters, tissue, photo pieces, album clues, completed photo, notice, mirror discovery, letter source-object movement/opening, or unlocks have been obtained
**When** their source objects and clue surfaces are revisited after intervening actions
**Then** one-time items are not duplicated, moved/open source objects do not revert, progressed locks do not revert, and all required clues remain available for reinspection.

**Evidence/oracle:** item counts/identities and progress facts before and after repetition; repeated visible clue content; persistent board, cabinet, drawer, mirror, and exit states.

### J. ROOM1, ROOM2, and shared-system non-regression

**Given** ROOM3 is integrated with shared inventory, timer, acquisition/use, and transitions
**When** existing ROOM1 and ROOM2 acceptance/smoke coverage and end-to-end ROOM1→ROOM2→ROOM3 continuity checks run, including the ROOM1 phone-gallery exit path, ROOM2 USB consumption, and attempts with the left or right old-photo piece missing
**Then** their existing puzzle behavior still passes; ROOM2's keypad still accepts `3412` without requiring its old-photo branch; the chosen single gate/backtracking policy prevents an unrecoverable state for every actual required item; no item is fabricated or directly granted; the two old-photo pieces are separately available on ROOM3 entry, combine only after activity-album cut-out discovery, and are replaced by one combined old-photo item; sink photos remain separate; the student interview notice is scoped to ROOM3 inventory acquisition/reinspection only; shared item interactions continue to work under the owner-approved contract; and the timer follows its owner-approved continuity behavior.

**Evidence/oracle:** existing room tests remain passing, supplemented by owner-approved shared-system checks and an observed cross-room run. ROOM3-only success logs are insufficient evidence.

## 10. Open questions and unresolved forks

1. What is the final cross-scene handoff and persistence lifetime for room progress and carried items beyond the current session?
2. What is the owner-approved timer behavior across ROOM2→ROOM3→ROOM4 transitions, if a shared timer is present?
3. Which owner-approved continuity policy applies at each mechanically connected boundary: **(A)** block commitment until required prior-room items are acquired or **(B)** preserve revisit/backtracking to recover the actual items? Advertisement/rewarded-ad hints, if present, remain optional location-only assistance and are not a third recovery policy.
4. Which exact decoy letters are used in the china-cabinet lock's shared candidate pool: three decoys for eight total candidates or four decoys for nine total candidates?
5. What is the candidate order and initial non-`ALBUM` value for the cabinet lock?
6. What exact ordinary TV-cabinet compartment gesture presents the asset-confirmed `B` reveal? This is separate from the locked china cabinet and does not imply an additional puzzle.
7. Which final replacement assets will be supplied after the functional placeholder pass for the clean mirror, interview notice, open exit, transparent tissue icon, and any other rough-rendered surface?

## 11. Design fence

Later Design owns:

- class/module layout and naming;
- package/file layout;
- Unity scene hierarchy, GameObjects, components, prefabs, and asset selection;
- concrete shared inventory, acquisition/use, timer, transition, and persistence APIs;
- serialization, save/load, cross-scene persistence, and data ownership;
- exact pointer gesture, letter source-object move/open gestures, arrow controls, cycling controls, hit targets, hotspot coordinates, snap implementation, input handling, and control layout;
- exact china-cabinet decoy identities, candidate order, initial non-solution value, font, whether the retired lock disappears or remains as a non-interactive visual, and unlock feedback presentation across visual state, short message, sound, and animation;
- exact direction-lock pointer gesture, runtime glyph/font, snap controls, candidate cycling presentation, whether the retired lock disappears or remains as a non-interactive visual, and unlock feedback presentation across visual state, short message, sound, and animation;
- visual, animation, audio, camera, lighting, and feedback effects;
- temporary localized rendering for missing assets during functional implementation, plus later replacement with requested final clue, mirror, notice, exit, tissue, animation, and feedback artwork;
- test harness structure and automation details.

Design and implementation must preserve the observable contracts, dependency boundaries, refusals, non-gating mirror branch, cross-room item separation, established ROOM2 product conventions, approved asset-aligned facts, and explicitly open integration questions above.
