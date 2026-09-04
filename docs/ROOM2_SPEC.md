# ROOM2 Gameplay/Product Specification

**Status:** Confirmed ROOM2 gameplay/UX contract. Transition, timer, persistence lifetime, and final-art decisions remain open where explicitly identified.

## 1. Source and context binding

This draft is bound to:

- the confirmed ROOM2 context and requirements supplied for branch `room2-minju`;
- the repository state inspected while drafting, especially the current ROOM1 inventory and acquisition behavior in [`Assets/Scripts/InventoryManager.cs`](../Assets/Scripts/InventoryManager.cs), [`Assets/Scripts/InventoryCollectible.cs`](../Assets/Scripts/InventoryCollectible.cs), and [`Assets/Scripts/Room1GameController.cs`](../Assets/Scripts/Room1GameController.cs), plus the ROOM1 smoke coverage in [`Assets/Editor/Room1BatchSmokeTest.cs`](../Assets/Editor/Room1BatchSmokeTest.cs).

The shared inventory now establishes ownership, one-time acquisition, fixed-panel presentation, and generic item-drag release behavior. ROOM2 owns target resolution and puzzle meaning. Cross-scene transition, timer, persistence lifetime, and final item/result art remain separate integration concerns.

Throughout this specification:

- **Confirmed** means required by the supplied ROOM2 intent.
- **Integration assumption** means needed to describe ROOM2 against expected shared behavior but not yet guaranteed by an API.
- **TBD** means a product or integration choice remains unresolved and must not be silently decided during implementation.

## 2. Purpose, success terminal, and non-goals

### Purpose

Define the bounded, player-observable ROOM2 experience in a darkroom: discover and inspect two independent clue chains, deduce the exit code, unlock the exit, and preserve two separate old-photo pieces with story foreshadowing.

### Player-visible success terminal

ROOM2's keypad succeeds when the player enters `3412` and the exit unlocks. A wrong code must not unlock the exit. Onward transition to ROOM3 is additionally subject to the unresolved cross-room continuity policy in §3: unlocking the keypad must not strand the player without recoverable access to either old-photo piece required by ROOM3.

### Explicit non-goals

This specification does not:

- implement code or prescribe Unity assets, scenes, scripts, prefabs, or hierarchy;
- redesign ROOM1, its puzzles, or its owned shared systems;
- define new story, identities, relationships, dialogue, or puzzle mechanics beyond the confirmed material;
- make the old-photo story clue a prerequisite for accepting code `3412`; any transition constraint exists only to preserve required cross-room item continuity;
- conflate the four sink photos with the two-piece old photo;
- require a ROOM2-specific timer rule, time limit, penalty, advertisement/rewarded-ad hint, or reset loop;
- choose persistence/serialization, UI, audio, animation, or input implementation where the requirement is silent.

## 3. Preconditions and continuity assumptions

### Confirmed preconditions and continuity invariant

- ROOM1, ROOM2, and ROOM3 form a mechanically connected item-continuity chain. ROOM4 has narrative continuity, but no ROOM3-to-ROOM4 carried-item precondition is currently confirmed.
- ROOM2 is a darkroom whose required prior-room inputs are:
  - the ROOM1 USB;
  - the ROOM1 left/first old-photo piece.
- Solving ROOM1's exit through the phone-gallery hint must not permit an unrecoverable ROOM2 or ROOM3 progression state while either required ROOM1 item is missing.
- The player must not be stranded in ROOM2 or ROOM3 without recoverable access to required prior-room items. The owner-approved policy may either **(A)** block ROOM1→ROOM2 transition until both ROOM1 items are acquired or **(B)** permit revisit/backtracking to ROOM1 so they can be recovered. This specification does not require both policies and does not choose between them.
- The same invariant applies to the ROOM2 right/second old-photo piece before the mechanically connected ROOM3 album puzzle can be completed: an owner-approved transition gate or backtracking/recovery policy is acceptable; fabrication or direct grant is not.

### Integration assumptions and TBDs

- **Integration assumption:** once acquired, required carried items remain distinct and available across the mechanically connected rooms unless an owner-approved recovery route remains available.
- **Confirmed inventory continuity:** ROOM2 begins with the ROOM1 phone, USB, newspaper, and left old-photo piece still owned. Only the USB and left piece are required by ROOM2/ROOM3 progression; the phone has completed its standalone role and exposes no `사용` action in ROOM2.
- **Confirmed interaction:** target-required ROOM2 items use drag/drop from the fixed compact inventory. Selected-item-then-click is not a second normal player path.
- **Confirmed consumption and retention:** successful computer use removes the USB from inventory after recording memo access. The hook and all four sink photos remain owned after successful use. Room progress is recorded separately from inventory ownership.
- **Integration assumption:** if a shared timer is active across rooms, entering or playing ROOM2 does not accidentally reset, duplicate, or stop it. No ROOM2-specific timer behavior is confirmed.
- **TBD:** the exact cross-scene/state handoff and persistence lifetime contract.

## 4. Observable room flow

The following dependencies are required, but independent branches need not be forced into a single order:

1. **Computer clue branch:** use the carried USB on the computer, then read the computer memo. Once revealed, the memo remains re-openable.
2. **Sink-photo branch:** acquire the independently presented old metal hook from the floor; drag it onto the sink drain target; immediately replace the drain interaction with the drained-sink/photo interaction; acquire inventory items named `사진 1`, `사진 2`, `사진 3`, and `사진 4`; load each photo into the enlarger by direct drop or workspace drop; click `확대한다` to produce and reinspect each magnified mapping result.
3. **Deduction and keypad:** combine the memo's death order with the four photo mappings to derive `3412`; enter it at the exit keypad to unlock it.
4. **Separate story branch:** open a ROOM2 drawer, acquire and reinspect the blurry right old-photo piece, and preserve both separate old-photo pieces for placement and completion in ROOM3. ROOM2 may present the confirmed foreshadowing monologue.
5. **Onward continuity:** before the player can become committed to ROOM3's mechanically connected album progression, the right piece must either have been acquired or remain recoverable through the owner-approved gate/backtracking policy.

The computer and sink-photo branches may be explored in either order. The story branch may be explored before, during, or after the code-clue branches and is not a prerequisite for the keypad to accept `3412`. The keypad may be inspected or attempted before all clues are found; only the correct code unlocks it. Unlocking does not override the cross-room recoverability invariant.

## 5. Object and item catalog

| Object/item | Origin/status | Acquisition or use | Required persistence / inspection behavior | Consumption status |
|---|---|---|---|---|
| Phone | Carried from ROOM1 | No standalone use in ROOM2 | Remains owned, but its ROOM1-only `사용` action is hidden in ROOM2 | Retained |
| USB | Carried from ROOM1 | Dragged onto a discoverable ROOM2 computer target before activation | Enables the computer screen and memo access; after success the USB target is inactive, while repeat computer interaction reopens the memo | Consumed after successful use |
| Newspaper | Carried from ROOM1 | No new ROOM2 puzzle role | Remains owned without creating a ROOM2 action | Retained |
| Old-photo left piece | Carried from ROOM1 | Preserved as a separate carried item for ROOM3 | Must remain available through ROOM2 and its transition to ROOM3 | Retained; ROOM3 owns later placement/completion behavior |
| Computer memo | Revealed ROOM2 clue; not necessarily an inventory item | Available after USB use | Must be re-openable and show the exact four statements | Retained as accessible clue |
| Old metal hook | Acquired from an independent darkroom-floor object | Dragged onto the sink plug target | Cannot duplicate; successful use refreshes the same sink view immediately and disables the completed drain target | Retained after use |
| Sink drain plug | Room object | Hook removes/pulls it; hand interaction cannot | Removed/drained result remains progressed; after success, only the newly available photo interaction remains active | Not an inventory requirement |
| Four sink photos | Acquired from sink after draining and presented as `사진 1`–`사진 4` | Each is dragged onto the enlarger object or its workspace floor, then explicitly enlarged with `확대한다` | Inventory naming and the loaded-but-not-magnified workspace do not reveal X/Y/Z/W. Only the explicit enlargement reveals `사진 1→Z=3`, `사진 2→W=4`, `사진 3→X=1`, `사진 4→Y=2`, making `X=1`, `Y=2`, `Z=3`, `W=4` inferable and reinspectable | Retained after use |
| Enlarger | Room object and reusable work surface | Click opens `확인한다 / 사용한다 / 취소`; direct photo drop loads that photo into the workspace without magnifying it | `사용한다` opens a base floor image with Back and an active drop area; each valid photo drop replaces the workspace with the shared loaded-photo state and enables `확대한다`; clicking `확대한다` switches to the magnified result/mapping while preserving continuous drag/drop | Not applicable |
| Old-photo right piece | Acquired from a ROOM2 drawer; blurry | Preserved as a separate carried item for ROOM3 | Must not duplicate on repeat drawer interaction; remains reinspectable in its blurry state | Retained; ROOM3 owns later placement/completion behavior |
| Exit keypad/door | Room object | Accepts code entry | Wrong codes remain locked; `3412` unlocks; onward transition obeys the owner-approved continuity gate or backtracking policy; progress does not revert on repeat interaction | Not applicable |

**Separation rule:** the four sink photos are the enlarger/code clue set. The left and right old-photo pieces belong to one separate story-photo continuity. No item, mapping, or progress state may treat these sets as interchangeable.

## 6. Puzzle contracts

### 6.1 Computer and USB

**Confirmed contract**

- Without an available USB, the computer must not reveal the memo as though the USB had been used.
- Dragging the carried USB onto a clearly discoverable computer drop target makes the memo available. The valid target is visibly emphasized while an inventory item is being dragged.
- A draggable USB released without an active target does not count as use.
- Successful use removes the USB from inventory, enables the computer screen/memo state, and immediately disables the completed USB drop target. No plugged-versus-unplugged computer image is required.
- Once available, the memo remains re-openable through the computer interaction without another USB.
- The memo must display this exact wording, numbering, and punctuation; visual typography and line wrapping may vary:

  ① X가 죽었을 때 Y와 W 중 정확히 한 명만 살아 있었다.  
  ② X와 Z는 연달아 죽지 않았다.  
  ③ Y와 Z는 연달아 죽지 않았다.  
  ④ W가 죽었을 때 X와 Y는 모두 살아 있었다.

The ROOM2 inventory card for the carried phone does not expose its ROOM1-only `사용` action. This room-context presentation rule must not remove the phone or regress its ROOM1 behavior.

### 6.2 Hook, sink, and drain

**Confirmed contract**

- The old metal hook is collectible from an independent room-object image/layer rather than being treated as background state.
- The sink initially contains water and has a drain plug.
- Trying to remove the plug by hand does not remove it or drain the sink.
- Dragging the hook onto the sink target pulls the plug and drains the water; the hook remains owned.
- The same sink view refreshes immediately after success. The completed drain target becomes inactive, and the four-photo hotspot becomes active without requiring a Back/re-entry round trip.
- The four sink photos become acquirable only after draining.
- Once drained, repeat sink interaction does not restore the water, plug, or a duplicate photo set.

### 6.3 Enlarger and four sink photos

**Confirmed contract**

- The enlarger operates on the four sink-photo contents, not on either old-photo piece.
- Inventory presents the contents as `사진 1`, `사진 2`, `사진 3`, and `사진 4`; X/Y/Z/W are hidden reveal results, not item names.
- Clicking the enlarger opens exactly three actions: `확인한다 / 사용한다 / 취소`.
  - `확인한다` keeps the current room surface and shows only a short sentence communicating that a photo could be enlarged. The exact prose remains a Design choice.
  - `사용한다` enters the enlarger workspace on its base image: the enlarged empty floor, an active photo-drop area, and Back.
  - `취소` closes the choice without changing ownership or puzzle state.
- A carried sink photo may also be dragged directly onto the enlarger object. This skips the choice and opens the same workspace with that photo loaded but not magnified.
- In the workspace, dragging a photo onto the floor replaces the current presentation with that photo's non-magnified loaded state. It must not reveal X/Y/Z/W, display `X=1`-style text, call the Rules-owned photo inspection/reveal operation, or mark the photo revealed.
- A clear `확대한다` button is visible and active only when a valid photo is loaded and not yet magnified. Clicking it is the only path that calls the Rules-owned photo inspection/reveal operation.
- After `확대한다`, the workspace switches to the magnified presentation/result and only then displays the mapping. Result state does not disable the workspace drop area. Another photo can be dropped immediately, replacing the result with that new photo's loaded state and requiring `확대한다` again.
- Back returns to the sink/enlarger room surface and preserves existing player-controlled context behavior. Re-entering/re-dropping even an already revealed photo returns to the loaded non-magnified state; re-enlarging reproduces the same deterministic result.
- The four magnified result contracts follow the delivered source-folder order: `사진 1→Z=3`, `사진 2→W=4`, `사진 3→X=1`, and `사진 4→Y=2`. The photo numbers are inventory handles only; the magnified marks and the USB memo establish the keypad deduction.
- All four photos remain owned after use.
- An unrelated item or inactive-area drop does not fabricate a loaded state, magnified result, or mapping; it does not consume an item or mark a photo as processed.

### 6.4 Deduction contract and verification

Use the natural interpretation specified by the source intent:

- “when A died, B was alive” means B dies later than A;
- “exactly one alive” refers to that time;
- “died consecutively” means adjacent positions in the death order.

Under that interpretation, the memo has a unique order:

1. Statement ④ gives `W < X` and `W < Y` (where `<` means “dies before”).
2. At X's death, W is therefore already dead. For exactly one of Y and W to be alive in statement ①, Y must still be alive, so `X < Y`.
3. Thus `W < X < Y`. Insert Z into the remaining position. Placing Z between any members or after Y makes Z adjacent to X or Y, violating statement ② or ③. Only placing Z before W satisfies both non-adjacency statements.
4. The unique death order is therefore `Z → W → X → Y`.

Applying the photo mappings yields `Z,W,X,Y → 3,4,1,2`, so the final keypad code is **`3412`**.

This deduction is player reasoning; the specification does not require an additional in-game ordering UI, automatic solver, or explicit clue-completion gate.

### 6.5 Keypad and exit

**Confirmed contract**

- Entering exactly `3412` unlocks the exit door.
- Any other submitted code does not unlock it.
- A wrong attempt does not erase acquired items, revealed clues, drained-sink progress, or story progress.
- Once unlocked, the exit remains unlocked. It permits irreversible onward progression only when the owner-approved continuity policy preserves recoverable access to the right old-photo piece; alternatively, backtracking remains available so the piece can be recovered.
- No requirement mandates that the system verify the player inspected every clue before accepting `3412`; keypad acceptance and onward-transition eligibility are distinct outcomes.

### 6.6 Separate old-photo story clue

**Confirmed contract**

- A ROOM2 drawer contains the blurry right/second old-photo piece, which depicts or indicates one person. The particular drawer and location are not yet important.
- Opening the drawer permits one-time acquisition of that piece, and the acquired piece remains reinspectable in ROOM2.
- The ROOM1 left piece depicts or indicates four people. The left and right pieces remain separate carried items throughout ROOM2 and are handed forward separately to ROOM3.
- ROOM2 does not combine, clarify, or complete the two old-photo pieces. Actual placement and completion occur in ROOM3 inside the activity album.
- ROOM2 may communicate the suspected connection with this exact monologue:

  > “첫 번째 사진엔 네 명, 이번 사진엔 한 명… 이 다섯 사람이 서로 관련된 건가?”

- This is story foreshadowing only. It must not contribute a digit, reorder the memo, stand in for a sink photo, or gate acceptance of code `3412`. Acquiring or retaining recoverable access to the right piece may constrain irreversible onward progression solely to preserve the ROOM3 item dependency.

## 7. Required persistent progress facts

The ROOM2 experience must be able to preserve these facts for as long as the relevant play/session continuity requires. These are domain facts, not a prescribed class, file, or serialization model:

- whether the ROOM1 USB is still available or has been consumed by successful use, and whether it has enabled the ROOM2 computer memo;
- whether the memo is available for reopening;
- whether the floor hook has been acquired;
- whether the sink plug has been pulled and the sink has drained;
- whether the four sink photos have become available and which have been acquired;
- for each numbered sink photo, whether its image-based enlarger result is available and remains re-inspectable;
- whether the enlarger workspace is closed, showing its base floor, holding a particular loaded photo, or showing that loaded photo magnified; loaded/magnified presentation must remain explicit Controller state rather than inferred from the active Sprite or UI text;
- whether the ROOM2 right old-photo piece has been acquired and remains available for reinspection;
- whether the exact optional foreshadowing monologue has been presented;
- the separate availability of both old-photo pieces for the ROOM2-to-ROOM3 handoff;
- whether the exit door has been unlocked;
- whether the player has left/completed ROOM2;
- recoverable access to both required ROOM1 items during ROOM2, under either the owner-approved entry-gate or revisit policy;
- recoverable access to the ROOM2 right old-photo piece before commitment to ROOM3's album progression, without fabrication or direct grant.

Repeat interactions must not roll these facts backward or award duplicate one-time acquisitions.

## 8. Failure and feedback contracts

Feedback wording and presentation are Design concerns unless exact text is specified above, but the player must receive a perceptible response rather than a silent false success.

| Situation | Required observable outcome |
|---|---|
| Computer use attempted without USB | Memo is not newly revealed; interaction indicates that the required means/item is unavailable or missing without inventing a substitute solution |
| Sink plug attempted by hand | Plug remains in place, water does not drain, and feedback communicates that hand removal does not work |
| Hook use attempted while hook is unavailable | Sink remains unchanged; no success state or photos are awarded |
| Photos sought before sink drains | Four-photo set is not acquirable through the water/plug state |
| Enlarger inspected without choosing use | Only explanatory prose appears; no workspace/result or progress is fabricated |
| Unrelated item dropped on the enlarger or workspace floor | No loaded state, magnified result, or mapping is fabricated, no unrelated item is consumed, and no photo reveal is falsely recorded |
| Revealed-result workspace receives another numbered photo | The current result is immediately replaced by the new photo's non-magnified loaded state; mapping hides again, `확대한다` becomes active, and the drop area and Back remain usable |
| Wrong keypad code | Door remains locked; existing progress remains intact; another attempt remains possible |
| Previously collected one-time item is targeted again | No duplicate inventory content is granted |
| Computer revisited after USB success | Memo reopens without a USB target or another USB requirement |
| Processed/revealed sink photo revisited by drop/reinsertion | That photo first appears loaded and non-magnified again; clicking `확대한다` deterministically restores the same mapping |
| Sink drains successfully | The same view immediately disables the drain target and enables the photo interaction without requiring re-entry |
| Drained sink revisited | Sink remains drained; the old drain target stays inactive and no duplicate photos are granted |
| Opened drawer revisited | Drawer remains open/available as appropriate and does not grant another right piece |
| Acquired right old-photo piece revisited | The same blurry piece remains inspectable; no duplicate piece or clear/completed photo is produced |
| Player reaches ROOM2 without USB or left old-photo piece | The player is not stranded: the chosen policy either prevented the transition or preserves a route to revisit ROOM1 and recover the actual missing item; no substitute is fabricated or directly granted |
| `3412` accepted while the right old-photo piece is missing | Keypad unlock remains valid, but the player is not irreversibly committed to ROOM3 without a gate or backtracking route that permits recovery of the actual piece |
| Advertisement/rewarded-ad hint used, if such assistance exists | It provides location-only guidance, such as `ROOM 1의 서랍을 다시 확인해보세요.`; it does not grant, spawn into inventory, fabricate, or auto-complete a USB or photo piece, and viewing it is never required for solving or recovery |
| Unlocked exit/keypad revisited | Exit does not relock or reject the already-achieved keypad unlock state; onward transition still preserves the continuity invariant |

## 9. Acceptance scenarios and evidence/oracles

The oracle must be the observed room state, visible content, inventory/state inspection, and transition outcome—not an implementation's self-reported “success” log alone.

### A. Happy path to ROOM2 exit

**Given** ROOM2 starts with the USB and left old-photo piece carried from ROOM1  
**When** the player drags the USB onto the computer, acquires the independent hook, drains the sink with it, acquires `사진 1`–`사진 4`, loads each photo through direct enlarger drop and/or the continuous workspace, clicks `확대한다` for each magnified reveal, acquires the right old-photo piece, deduces the code, and submits `3412`
**Then** the memo shows all four exact statements, the photos reveal exactly `Z=3`, `W=4`, `X=1`, `Y=2` in photo 1–4 order, the exit unlocks, and the player can proceed to ROOM3 with both old-photo pieces still distinct.

**Evidence/oracle:** direct capture/assertion of the exact memo and mappings; inventory/progress evidence for acquisitions; door collision/navigation or room-transition evidence showing the player can leave after `3412`.

### B. Logical clue oracle

**Given** all 24 permutations of X, Y, Z, W and the stated natural-language interpretation  
**When** the four memo constraints are evaluated  
**Then** exactly one permutation satisfies them: `Z,W,X,Y`; applying the four mappings produces `3412`.

**Evidence/oracle:** an independent truth-table/permutation check or equivalent human-reviewed derivation, not the keypad's configured answer by itself.

### C. Memo and photo reinspection

**Given** the USB has revealed the memo and one or more numbered sink photos have produced enlarger result images
**When** the player closes and reopens the memo, re-drops a revealed photo directly on the enlarger, or uses it again in the workspace after other interactions
**Then** the memo remains inspectable, the photo first returns to its loaded non-magnified state with no mapping visible, clicking `확대한다` restores the same unchanged result/mapping, and the workspace still accepts the next photo without requiring re-entry.

**Evidence/oracle:** repeated UI/content observations matched to the specified text/mapping; retained progress observed after intervening interactions.

### D. Wrong-code refusal

**Given** the exit is locked  
**When** the player submits any code other than `3412`, including after collecting some or all clues  
**Then** the exit remains locked, the player cannot leave through it, progress is not erased, and another attempt is possible.  
**When** `3412` is subsequently submitted  
**Then** the exit unlocks.

**Evidence/oracle:** actual locked/unlocked door behavior or room-transition boundary, plus unchanged clue/item progress before and after the wrong attempt.

### E. Unavailable-item interactions

**Given** the relevant item or prerequisite is unavailable  
**When** the player tries the computer without USB, the sink by hand or without the hook, or the enlarger without an applicable sink photo  
**Then** none of those interactions advances its success fact, consumes an unrelated item, or fabricates its output; perceptible refusal feedback is provided. The USB is consumed only by successful use on the active computer target.

**Evidence/oracle:** before/after comparison of inventory and the required progress facts, plus direct observation that the memo, drained sink/photos, or mapping did not appear.

### F. Story clue independence and item-set separation

**Given** the ROOM1 left old-photo piece is carried and the ROOM2 drawer is opened  
**When** the player acquires and reinspects the blurry right piece  
**Then** both pieces remain separate, no clear/completed photo is produced in ROOM2, and ROOM2 may present the exact confirmed monologue without awarding a code digit or sink-photo mapping.  
**And given** the right piece has not been acquired or the optional monologue has not been presented  
**When** the player otherwise submits `3412`  
**Then** the keypad can still unlock, but irreversible onward progression must either wait for acquisition of the right piece or preserve backtracking so the actual piece remains recoverable.  
**When** the player proceeds into ROOM3's mechanically connected album progression  
**Then** the left and right pieces are available as two separate items; neither has been fabricated or directly granted.

**Evidence/oracle:** inspection capture of the blurry right piece and, when presented, the exact monologue; inventory/progress evidence that both old-photo pieces remain separate from each other and from the four sink photos; keypad unlock without completing the story branch; transition-gate or backtracking evidence while the right piece is missing; ROOM3 album-progression evidence of two distinct actual pieces.

### G. Repeat-interaction stability

**Given** one-time acquisitions and progress actions have completed  
**When** the player repeats floor, sink, drawer, computer, enlarger/photo loading and enlargement, old-photo, keypad, and exit interactions
**Then** no duplicate hook, photo set, or right photo piece appears; completed progress does not revert; reinserted sink photos require `확대한다` again before mappings show; required clues, including the blurry right old-photo piece, remain inspectable.

**Evidence/oracle:** item counts/identities and progress facts before and after repetition, plus repeated visible clue inspection.

### H. ROOM1/shared-system non-regression

**Given** ROOM2 is integrated with the shared inventory, timer, item acquisition/use, and room transition behavior  
**When** existing ROOM1 acceptance/smoke coverage and a ROOM1→ROOM2→ROOM3 continuity check run, including the phone-gallery exit path and attempts with each required item missing  
**Then** ROOM1's existing puzzle flow still passes; its item selection/use behavior is not broken; the timer follows its owner-approved continuity rule; and the chosen single continuity policy prevents stranding by either gating transition or preserving revisit access to each actual missing item without duplication, direct grant, or fabrication.

**Evidence/oracle:** the existing ROOM1 smoke test remains passing, supplemented by owner-approved shared-system tests and an end-to-end transition observation. ROOM2-only success logs are insufficient evidence of no regression.

## 10. Open integration questions

Only the following unresolved choices remain necessary for later integration:

1. What is the final cross-scene handoff and persistence lifetime for room progress and carried items beyond the current session?
2. What is the owner-approved timer behavior across the ROOM1-to-ROOM2 transition, if a shared timer is present?
3. Which single continuity policy applies at each mechanically connected boundary: **(A)** block commitment until required prior-room items are acquired or **(B)** preserve revisit/backtracking to recover the actual items? Advertisement/rewarded-ad hints, if present, remain optional location-only assistance and are not a third recovery policy.
4. Which final hook cutout/removal patch, enlarged-floor base, and four result-image assets will replace the current placeholders?

The ROOM2 interaction mode, USB consumption, hook/photo retention, numbered photo presentation, and two-stage enlarger workspace behavior are confirmed and must not be reopened as implementation guesses.

## 11. Design fence

Later Design owns:

- class/module layout and naming;
- Unity scene hierarchy, GameObjects, components, prefabs, and asset selection;
- UI construction and presentation beyond the exact required clue/monologue content;
- the concrete shared inventory and timer APIs;
- serialization, save/load, scene persistence, and data ownership strategy;
- concrete component layout for the confirmed fixed-inventory drag/drop, target highlighting, and pointer handling;
- animations, audio, camera behavior, collision details, and feedback wording not fixed here;
- test harness structure and automation details.

Design and implementation must preserve the observable contracts, dependency boundaries, item-set separation, and explicitly open questions above.
