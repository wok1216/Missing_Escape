# ROOM3 Gameplay/Product Specification

**Status:** Draft — pending user approval. This is an observable gameplay/product contract, not an approved Unity Design or implementation plan.

## 1. Source and context binding

This draft is bound to:

- the confirmed ROOM3 requirements supplied for branch `room2-minju`;
- the cross-room ownership context in that instruction; and
- the continuity contract in [`ROOM2_SPEC.md`](ROOM2_SPEC.md), as minimally corrected alongside this draft.

Another developer owns ROOM1 and is expected to provide shared inventory, timer, acquisition/use, combination, and possibly drag/drop or selected-item interactions. Those systems and their exact API remain unresolved. This specification states required player-observable outcomes without treating current or anticipated APIs as stable contracts.

Throughout this specification:

- **Confirmed** means required by the supplied ROOM3 intent.
- **Integration assumption** means required for cross-room continuity but not yet guaranteed by a concrete shared-system contract.
- **TBD** marks an unresolved product/integration choice that implementation must not silently decide.

## 2. Purpose, success terminal, and non-goals

### Purpose

Define the bounded ROOM3 living-room experience: complete the cabinet's `ALBUM` letter puzzle; restore a deliberately removed committee group photo using two separately carried old-photo pieces; derive and use a directional clue to obtain the interview-date clue; set that date on the calendar to open the exit; and support a separate mirror story discovery.

### Player-visible success terminal

ROOM3 succeeds when the wall calendar is set to `2019 / 05 / 20`, the exit door opens automatically without a separate password submission, and the open exit permits transition to ROOM4. Setting `2019 / 05 / 17` or any other date must not open the door. Narrative continuity into ROOM4 remains, but no ROOM3-carried inventory item is currently confirmed as a prerequisite for ROOM4.

### Explicit non-goals

This specification does not:

- implement code or prescribe Unity assets, scenes, scripts, prefabs, hierarchy, classes, or APIs;
- redesign ROOM1, ROOM2, or their owned/shared systems;
- combine or clarify the old-photo pieces before their placement in the ROOM3 activity album;
- treat the ROOM2 sink photos `X/Y/Z/W` as old-photo pieces or ROOM3 inputs;
- describe the school album as an official graduation album;
- identify an attacker or establish more about the attack than the confirmed mirror evidence supports;
- make the mirror story discovery a prerequisite for the calendar, exit, or ROOM4 transition;
- impose one total order on independent branches beyond actual puzzle prerequisites;
- add a timer rule, penalty, required hint or advertisement/rewarded-ad assistance, alternate exit condition, or additional cabinet contents for this slice;
- choose item consumption, concrete drag/drop/selection UX, persistence implementation, or visual/audio presentation where the requirements leave them unresolved.

## 3. Preconditions and carried-item assumptions

### Confirmed preconditions and continuity invariant

- ROOM3 is a living room.
- ROOM1, ROOM2, and ROOM3 form a mechanically connected item-continuity chain. ROOM4 has narrative continuity, but no ROOM3-carried inventory item requirement for ROOM4 is currently confirmed.
- Completing ROOM3's album puzzle requires two actual, distinct old-photo items:
  - the ROOM1 left/first piece, depicting or indicating four people;
  - the ROOM2 right/second piece, depicting or indicating one person and still blurry.
- The pieces have not been combined, completed, or clarified in ROOM2.
- The player must not be stranded in ROOM2 or ROOM3 without recoverable access to either required piece. The owner-approved policy may either **(A)** gate the relevant room transition until its required prior-room items are acquired or **(B)** permit revisit/backtracking so the actual missing items can be recovered. This specification does not require both policies and does not choose between them.
- A missing USB or old-photo piece must not be fabricated, directly granted, spawned into inventory, or auto-completed as recovery.

### Integration assumptions and TBDs

- **Integration assumption:** once acquired, the ROOM1 and ROOM2 pieces survive the mechanically connected progression as distinct, usable items without duplication; if either is not yet acquired, the chosen policy preserves recovery access.
- **Integration assumption:** ROOM3 can use the eventual shared acquisition, inventory, inspection, and item-use semantics.
- **Integration assumption:** if a shared timer exists, ROOM3 integration does not accidentally reset, duplicate, or stop it. No ROOM3-specific timer behavior is confirmed.
- **TBD:** the exact shared inventory and cross-room handoff API.
- **TBD:** whether applicable item use is drag/drop or selected-item use. Only one integrated UX is required.

## 4. Observable flow and dependency graph

Required dependencies are:

```text
Find L + B + U + M
        ↓
Complete ALBUM on cabinet (A starts fitted)
        ↓
Cabinet unlocks → inspect/open activity album
        ↓
Place ROOM1 left piece + ROOM2 right piece in empty photo area
        ↓
Completed clear five-person photo
        ↓
Inspect gaze sequence: → ↓ ← ↑
        ↓
Unlock directional drawer
        ↓
Inspect 학생 면담 통지서 → actual interview date 2019-05-20
        ↓
Set calendar to 2019 / 05 / 20
        ↓
Exit opens automatically → ROOM4 transition
```

A separate branch is independently completable:

```text
Collect clean tissue → use it on obscured mirror → inspect face match and neck mark
```

The letter pieces may be collected in any order. Before the album can be mechanically completed, both actual old-photo pieces must be available or recoverable through the chosen transition-gate/backtracking policy; no missing piece is fabricated. The tissue/mirror branch may occur whenever its own prerequisite is met and is non-gating. Objects such as the direction lock, mirror, calendar, and exit may be inspected or attempted early; they advance only when their contracts are satisfied.

## 5. Object and item catalog

| Object/item | Initial/source state | Required observable role and persistence | Acquisition / consumption status |
|---|---|---|---|
| Cabinet letter `A` | Already fitted on the locked cabinet | Remains fitted; is not a collectible requirement | Fixed room state |
| Letter `L` | Under a sofa cushion | Collectible once; available for fitting into `ALBUM` | One-time acquisition; post-fit inventory representation **TBD** |
| Letter `B` | Under a magazine on the coffee table | Collectible once; available for fitting into `ALBUM` | One-time acquisition; post-fit inventory representation **TBD** |
| Letter `U` | Behind a picture frame | Collectible once; available for fitting into `ALBUM` | One-time acquisition; post-fit inventory representation **TBD** |
| Letter `M` | At/in the TV cabinet | Collectible once; available for fitting into `ALBUM`; exact presentation within that stated location is **TBD** | One-time acquisition; post-fit inventory representation **TBD** |
| Locked cabinet/china cabinet | Shows the `ALBUM` letter puzzle with `A` fitted | Unlocks only when `ALBUM` is complete; remains unlocked afterward | Room object |
| Activity album | Inside the unlocked cabinet | The only selectable/investigable cabinet content in this slice; identity and cut-out event page remain reinspectable | Retained accessible clue; inventory status not required |
| ROOM1 left old-photo piece | Carried distinct item; four people | Can be placed only in its applicable album area/side; one piece alone remains incomplete | Cross-room retained item; consumed/transformed on placement **TBD** |
| ROOM2 right old-photo piece | Carried distinct blurry item; one person | Can be placed only in its applicable album area/side; one piece alone remains incomplete | Cross-room retained item; consumed/transformed on placement **TBD** |
| Completed group photo | Produced only when both pieces are correctly placed | Clear five-person committee photo; all faces identifiable; remains closely inspectable | Persistent transformed/assembled clue; exact representation **TBD** |
| Directional drawer/keypad | Separate locked drawer | Accepts directional input and remains unlocked after the correct sequence | Room object |
| `학생 면담 통지서` | Inside directional drawer | Shows creation and actual interview dates; remains inspectable/reinspectable | Retained accessible clue; inventory status **TBD** |
| Clean tissue | On coffee table | Collectible once and applicable to the mirror | One-time acquisition; consumed/retained after cleaning **TBD** |
| Mirror | Initially obscured by dust/stains | Cannot identify the face until cleaned; cleaned state and discovery persist | Room object; transformed state |
| Analog numeric calendar | Wall-mounted | Adjustable year/month/day control for the exit date | Room object; input may be retried |
| Exit door and formula | Door initially closed; `yyyy + mm + dd` displayed above it | Opens automatically only at the actual interview date; permits ROOM4 transition | Persistent room progress |

**Separation rule:** ROOM2's sink photos `X/Y/Z/W` are a separate code-clue set. They are not accepted by the album placement area and must never be conflated with either old-photo piece or the completed group photo.

## 6. Puzzle contracts

### 6.1 `ALBUM` cabinet puzzle

- The cabinet is initially locked and visibly uses the target word `ALBUM`.
- `A` is already fitted.
- The player can find `L`, `B`, `U`, and `M` at the locations in the catalog. The location mapping is confirmed provisionally from the stated order; this specification does not invent extra reveal mechanics.
- Missing or incorrectly placed letters do not unlock the cabinet.
- Fitting the four found letters correctly completes `ALBUM` and unlocks the cabinet.
- Completion is one-time progress: revisiting the cabinet does not relock it or duplicate letters.

### 6.2 Cabinet album identity and removed-photo discovery

- In this slice, the unlocked cabinet exposes no selectable/investigable content other than the school-related album titled `2019 축제 준비위원회 활동 앨범`.
- It is a school-event activity record, not an official graduation album.
- Opening it exposes the `2019 축제 준비위원회` event page.
- The group-photo area on that page is empty because the photo was deliberately cut out. The player can learn both the album's identity and that the group photo was intentionally removed.
- The album and this information remain available for later reinspection.

### 6.3 Old-photo placement and completion

- Opening the event page exposes an empty photo placement area.
- The area accepts the ROOM1 left old-photo piece and ROOM2 right old-photo piece through the chosen shared item-use interaction.
- A correctly placed single piece remains visibly incomplete and does not reveal the completed-photo information. If its counterpart is missing, the chosen continuity policy preserves a route to recover the actual piece rather than fabricating or directly granting one.
- Both correctly placed pieces produce one completed, newly clear five-person group photo with all faces identifiable.
- The completed photo establishes that the four missing people and the previously unidentified fifth person belonged to the same `2019 축제 준비위원회`.
- An unrelated item, including any ROOM2 sink photo, does not fill the area, consume the unrelated item, or advance completion.
- Exact component-slot inventory transformation and drag/drop versus selected-item use remain integration/Design questions; shipping both interaction modes is not required.

### 6.4 Gaze-direction clue

- Close inspection of the completed group photo exposes four labeled/relevant people's gaze directions in this order:
  - `A = right`
  - `B = down`
  - `C = left`
  - `D = up`
- The resulting answer sequence is exactly `→ ↓ ← ↑`.
- The clue is unavailable as a completed-photo observation while either photo piece is missing.
- The photo and direction information remain reinspectable after discovery.

### 6.5 Directional drawer lock

- The separate drawer starts locked and accepts a directional sequence.
- Entering right, down, left, up in order unlocks it.
- A wrong sequence does not unlock it, does not destroy prior room progress, and permits another attempt.
- Exact reset timing and feedback presentation after an incorrect input are Design concerns.
- Once unlocked, the drawer remains unlocked and exposes the notice without duplicating it.

### 6.6 Interview notice

- The drawer contains a `학생 면담 통지서`.
- The notice states both:
  - document creation date: `2019-05-17`;
  - actual interview date: `2019-05-20`.
- It must remain inspectable/reinspectable with both dates distinguishable.
- The actual interview date, not the creation date, is the final calendar clue.

### 6.7 Tissue and mirror story branch

- The clean tissue is collectible from the coffee table.
- Before cleaning, dust/stains prevent identification of the player's face in the mirror.
- Attempting to clean or resolve the mirror without the tissue does not reveal the face or neck evidence.
- Using the clean tissue cleans the mirror.
- The cleaned mirror reveals that the player's face matches the previously unidentified fifth person in the completed group photo and shows a clear pressure/strangulation-like mark on the player's neck.
- Cleaning does not require prior photo completion. If the mirror is cleaned first, the match becomes establishable when the player later inspects the completed photo.
- The supported inference is that the player was also attacked. The interaction must not identify an attacker or assert an exact event beyond that inference.
- Once cleaned, repeating the interaction does not dirty the mirror, consume another tissue, or duplicate story progress; the revealed state remains inspectable.
- This branch is important story content but does not gate the exit under the current requirements.

### 6.8 Calendar and exit

- The wall-mounted analog numeric calendar permits adjustment of year, month, and day.
- The text above the exit reads exactly `yyyy + mm + dd`.
- Setting the calendar to `2019 / 05 / 20` opens the exit automatically. No separate password submission is required.
- Setting it to the creation date `2019 / 05 / 17`, or any other date, does not open the exit and allows continued adjustment.
- The player need not complete the mirror branch for the correct date to open the exit.
- Once open, the exit remains open, permits ROOM4 transition, and repeat interaction does not relock it or trigger duplicate completion.

## 7. Required domain progress facts

ROOM3 must preserve the following gameplay facts for the required play/session continuity. These are domain facts, not class, API, file, or serialization requirements:

- availability of each distinct carried old-photo piece at ROOM3 entry;
- acquisition and fitted status of each `L`, `B`, `U`, and `M` letter;
- whether `ALBUM` is complete and the cabinet is unlocked;
- whether the activity album and deliberately cut-out event page are available for reinspection;
- placement status of the left and right old-photo pieces;
- whether the five-person photo is complete/clear and its committee identity and gaze clue are inspectable;
- whether the directional drawer is unlocked;
- whether the interview notice is available for reinspection;
- whether the tissue has been acquired and the mirror has been cleaned;
- whether the mirror face-match and neck-mark discovery is available for reinspection;
- the calendar's adjustable value;
- whether the exit has opened and whether ROOM3 completion/ROOM4 transition has occurred;
- recoverable access to both actual old-photo pieces until album completion, under the owner-approved transition-gate or revisit policy.

Repeat interactions must not roll these facts backward or duplicate one-time acquisitions.

## 8. Failure and repeat-interaction contracts

Feedback wording and audiovisual presentation are Design concerns unless exact content is specified elsewhere, but refusal must be observable rather than a false success.

| Situation | Required observable outcome |
|---|---|
| Cabinet attempted with one or more missing letters | Cabinet remains locked; no absent letter is fabricated |
| Letter fitted in a wrong place/order | `ALBUM` is not falsely completed; cabinet remains locked and correction/retry remains possible |
| Previously collected/fitted letter targeted again | No duplicate letter or duplicate completion is granted |
| Album placement attempted with only one old-photo piece, including because one is missing from prior-room acquisition or handoff | The available piece may remain placed, but no counterpart is fabricated or directly granted and the image remains incomplete; the chosen policy either had gated this progression or preserves backtracking to recover the actual missing piece |
| Old-photo piece offered to the wrong applicable side/position | Completion is not awarded; the item is not lost; correction/retry remains possible |
| Unrelated item offered to the album, including a sink photo | Placement is refused; unrelated item is not consumed; album/photo progress does not advance |
| Completed photo or album revisited | Album identity, deliberate cut-out, clear group photo, committee relationship, and gaze clue remain inspectable as applicable |
| Wrong directional sequence | Drawer remains locked; another attempt is possible; existing progress remains intact |
| Opened directional drawer revisited | Drawer remains unlocked and does not duplicate the notice |
| Notice revisited | Both dates remain readable and distinguishable |
| Mirror inspected/used without tissue | Face and neck evidence remain unresolved; mirror does not become clean |
| Cleaned mirror revisited or cleaning repeated | Mirror remains clean and inspectable; no duplicate tissue use or story progress is required |
| Calendar set to a wrong date | Exit remains closed; calendar remains adjustable; other progress remains intact |
| Calendar set to `2019 / 05 / 17` | Exit remains closed, specifically guarding against the creation-date trap |
| Correct date set after wrong attempts | Exit opens automatically without a separate submission |
| Advertisement/rewarded-ad hint used, if such assistance exists | It provides location-only guidance, such as `ROOM 1의 서랍을 다시 확인해보세요.`; it does not grant, spawn into inventory, fabricate, or auto-complete a USB or photo piece, and viewing it is never required for solving or recovery |
| Open exit used repeatedly | Exit remains open; no duplicate completion/transition side effect is required; no carried inventory item from ROOM3 is required by any currently confirmed ROOM4 precondition |

## 9. Acceptance scenarios and evidence/oracles

The oracle is observed room state, exact visible clue content, distinct item/progress state, and actual transition behavior—not an implementation's self-reported success log alone.

### A. Happy path to ROOM4

**Given** ROOM3 starts with both old-photo pieces carried separately  
**When** the player collects and correctly fits `L`, `B`, `U`, `M`; opens the cabinet and album; places both old-photo pieces; reads `→ ↓ ← ↑`; unlocks the directional drawer; inspects the notice; and sets the calendar to `2019 / 05 / 20`  
**Then** the cabinet and drawer unlock in sequence, the completed photo and notice show the required facts, the exit opens automatically, and the player can transition to ROOM4.

**Evidence/oracle:** direct observation of `A` initially fitted; `L`, `B`, `U`, and `M` at their specified locations; each locked/unlocked state; exact album title, event identity, direction sequence, both notice dates, and `yyyy + mm + dd` text; actual open-door navigation/ROOM4 transition after the correct calendar value.

### B. Cross-room old-photo continuity and item-set separation

**Given** the player obtained the left piece in ROOM1 and the blurry right piece in ROOM2 without ROOM2 combining them  
**When** the player reaches ROOM3's album progression  
**Then** two distinct pieces are available, retain their left/right identities, and can be placed into the album; ROOM2 sink photos `X/Y/Z/W` are neither substituted nor accepted.  
**When** only one old-photo piece is placed  
**Then** completion and clarification do not occur, no counterpart is fabricated or directly granted, and the selected gate/backtracking policy leaves the actual counterpart recoverable.  
**When** both are correctly placed  
**Then** one clear, identifiable five-person group photo results.

**Evidence/oracle:** inventory/state identity across both transitions; before/after album observations for zero, one, and two pieces; refusal observation using a sink photo without inventory loss.

### C. Album identity and intentional-removal discovery

**Given** `ALBUM` has unlocked the cabinet  
**When** the cabinet and school album are investigated  
**Then** the only selectable/investigable cabinet content for this slice is `2019 축제 준비위원회 활동 앨범`, its `2019 축제 준비위원회` page has an empty group-photo area, and the player can learn that the area was deliberately cut out.

**Evidence/oracle:** visible album title/page content and empty cut-out presentation; interaction sweep confirming no other cabinet content is selectable/investigable in this slice.

### D. Gaze clue and direction-lock refusal

**Given** fewer than two old-photo pieces are correctly placed  
**When** the player inspects the area  
**Then** no completed-photo gaze solution is presented.  
**Given** the completed photo exists  
**When** it is closely inspected  
**Then** A/B/C/D reveal right/down/left/up in order.  
**When** a different direction sequence is submitted  
**Then** the drawer stays locked and permits retry; submitting right/down/left/up then unlocks it.

**Evidence/oracle:** direct comparison of incomplete and complete inspection states; labeled gaze observations independent of the lock configuration; actual drawer lock state after wrong and correct sequences.

### E. Notice reinspection and creation-date trap

**Given** the direction drawer is unlocked  
**When** the notice is opened, closed, and reopened after other interactions  
**Then** `2019-05-17` remains identifiable as creation date and `2019-05-20` as actual interview date.  
**When** the calendar is set to `2019 / 05 / 17` or another incorrect date  
**Then** the exit remains closed and adjustment remains possible.  
**When** it is changed to `2019 / 05 / 20`  
**Then** the exit opens automatically without separate submission.

**Evidence/oracle:** repeated notice captures with labels and dates; actual closed/open exit boundary at each calendar value.

### F. Mirror branch, refusal, repeat behavior, and non-gating status

**Given** the mirror is dirty and the tissue is unavailable  
**When** the player inspects or attempts to clean it  
**Then** the face and neck evidence are not identifiable.  
**When** the tissue is collected and used  
**Then** the mirror remains clean, the face matches the fifth photo person, the neck mark is clear, and only the inference that the player was also attacked is established.  
**When** the cleaned mirror is revisited  
**Then** the evidence remains inspectable without duplicate progress.  
**And given** this branch is not completed  
**When** the player satisfies the date branch and sets `2019 / 05 / 20`  
**Then** the exit still opens.

**Evidence/oracle:** dirty/clean mirror observations; visual/content comparison between mirror face and fifth photo person; retained cleaned state; successful exit in a run where tissue/mirror progress remains incomplete.

### G. Missing letters, wrong placements, and unrelated-item refusals

**Given** a prerequisite/item is missing, misplaced, or unrelated  
**When** the player attempts cabinet completion with missing/wrong letters, offers an old-photo piece to the wrong applicable position, or offers an unrelated item to the album  
**Then** the corresponding completion does not occur, no unrelated item is consumed, no item is fabricated or lost, and correction/retry remains possible.

**Evidence/oracle:** before/after item identities and progress facts plus observed locked/incomplete state, followed by successful correction using the valid input.

### H. Reinspection and one-time stability

**Given** letters, tissue, photo pieces, album clues, completed photo, notice, mirror discovery, or unlocks have been obtained  
**When** their source objects and clue surfaces are revisited after intervening actions  
**Then** one-time items are not duplicated, progressed locks do not revert, and all required clues remain available for reinspection.

**Evidence/oracle:** item counts/identities and progress facts before and after repetition; repeated visible clue content; persistent cabinet, drawer, mirror, and exit states.

### I. ROOM1, ROOM2, and shared-system non-regression

**Given** ROOM3 is integrated with shared inventory, timer, acquisition/use, and transitions  
**When** existing ROOM1 and ROOM2 acceptance/smoke coverage and end-to-end ROOM1→ROOM2→ROOM3 continuity checks run, including the ROOM1 phone-gallery exit path and attempts with the USB, left piece, or right piece missing  
**Then** their existing puzzle behavior still passes; ROOM2's keypad still accepts `3412` without requiring its old-photo branch; the chosen single gate/backtracking policy prevents an unrecoverable state for every actual required item; no item is fabricated or directly granted; the two old-photo pieces are separately available for ROOM3 album completion; sink photos remain separate; shared item interactions continue to work under the owner-approved contract; and the timer follows its owner-approved continuity behavior.

**Evidence/oracle:** existing room tests remain passing, supplemented by owner-approved shared-system checks and an observed cross-room run. ROOM3-only success logs are insufficient evidence.

## 10. Open integration questions

1. What is the final shared inventory and cross-room handoff contract for distinct item identity, acquisition, inspection, selection/use, one-time collection, and duplication prevention?
2. Does the shared interaction use drag/drop or selected-item use for letters, album photo placement, tissue/mirror use, and other applicable interactions? Only one coherent integrated mode is required.
3. After fitting/using them, are letters, old-photo pieces, and tissue retained, consumed, or represented as transformed state while preserving required reinspection and continuity?
4. Is the notice an inventory item or a retained drawer inspection surface? Either is acceptable if reinspection is preserved.
5. What persistence lifetime does the owner approve for ROOM3 progress and the transition to ROOM4?
6. If a shared timer is present, what is its owner-approved behavior across ROOM2→ROOM3→ROOM4 transitions?
7. Within the confirmed `at/in TV cabinet` location, what exact presentation locates `M`? No additional search mechanic is implied by this question.
8. Which owner-approved continuity policy applies at each mechanically connected boundary: **(A)** gate ROOM1→ROOM2 and/or ROOM2→ROOM3 progression until its required prior-room items are acquired, or **(B)** preserve revisit/backtracking so the actual missing items remain recoverable? Either policy may be chosen per boundary; both are not required. The invariant is that ROOM2/ROOM3 cannot strand the player without recoverable access to the USB or either old-photo piece. Advertisement/rewarded-ad hints, if present, remain optional location-only assistance and are not a third recovery policy.

## 11. Design fence

Later Unity Design owns:

- class/module layout and naming;
- Unity scene hierarchy, GameObjects, components, prefabs, and asset selection;
- concrete shared inventory, acquisition/use, combination, and timer APIs;
- serialization, save/load, cross-scene persistence, and data ownership;
- drag/drop versus selected-item mechanics, hit targets, and input handling;
- exact drawer input reset timing and presentation;
- visual, animation, audio, camera, lighting, and feedback effects;
- test harness structure and automation details.

Design and implementation must preserve the observable contracts, dependency boundaries, refusals, non-gating mirror branch, cross-room item separation, and unresolved TBDs without treating this Draft as user approval.
