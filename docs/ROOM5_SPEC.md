# ROOM5 Gameplay/Product Specification

**Status:** Draft — pending approval and source/context binding. This is a bounded gameplay/product contract, not an approved Unity Design or implementation plan.

## 1. Source and context binding

This draft is bound to the confirmed ROOM5 concept supplied for branch `room2-minju`. It uses the current draft ROOM2–ROOM4 specifications only as continuity context, especially:

- ROOM3's five-person festival preparation committee, completed group photo, interview notice dated `2019-05-20`, and cleaned-mirror face evidence;
- ROOM4's four-victim tracking plan, 김민준 disciplinary record, court article, and transition to ROOM5; and
- ROOM2's four sink photos and ROOM1's sealed-room opening as required ending references.

The upstream drafts are pending approval, and no complete canonical source package for final narrative prose, names, codes, handwriting art, or snapshot assets is currently bound. Those details remain explicitly TBD rather than being invented here.

## 2. Purpose, success terminal, and non-goals

### Purpose

ROOM5 is an old school festival preparation room where reality and memory overlap. Its five desks and five lockers spatially re-present the five-person committee and show that the player remains psychologically trapped in the day 김민준 was framed. The room reveals how four students shifted responsibility to 김민준, then confirms that the player is 김민준 and hands off immediately to the ending montage.

### Success terminal

ROOM5 reaches its success terminal when the player inspects 김민준's student ID in the opened locker, can perceive both the name `김민준` and a photo matching the face observed in ROOM3's cleaned mirror, and thereby confirms `player = 김민준`. That same inspection immediately starts the ordered ending sequence. There is no additional memory-recovery puzzle, confirmation puzzle, or return to ROOM5 progression after identity confirmation.

### Explicit non-goals

This specification does not:

- design exact hidden digits, cabinet codes, quiz questions, numeric answers, read-order artwork, typography puzzles, handwriting prose, or final narration;
- invent the committee's full five-name roster, exact student-label mechanism, or final disciplinary outcome wording;
- add a puzzle after student-ID inspection;
- reveal `player = 김민준` before the student-ID trigger;
- redesign or modify ROOM1–ROOM4 or shared systems;
- prescribe Unity layout implementation, classes, APIs, save data, input mechanics, visual effects, asset production, or test implementation.

## 3. Preconditions and continuity assumptions

- The player enters from ROOM4 after its exit succeeds.
- Prior continuity has established a five-person 2019 festival preparation committee, interview date `2019-05-20`, four victims, disciplinary/criminal records concerning 김민준, and the spaces later referenced by the ending.
- ROOM5 may rely on a shared interaction, inspection, progress, transition, and persistence contract, but no concrete API is fixed here.
- The ending represents scenes as the player's recollection of evidence directly observed during play. Before student-ID inspection can commit the player irreversibly to the ending, every required upstream evidence beat must either have been observed or remain recoverable through an owner-approved gate/backtracking policy. The ending must not falsely present an optional, skipped surface as directly observed.
- In particular, ROOM3's cleaned-mirror face evidence must be observed before the irreversible identity/ending handoff, or the player must retain a route to observe it before that handoff. ROOM5 does not silently fabricate or substitute this evidence.
- The same continuity invariant covers the completed five-person photo, ROOM4 records/articles and tracking plan, ROOM2 sink photos, and the ROOM1 sealed-room observation. Exact integration gates and recovery routes are TBD and belong to cross-room Design; this specification does not edit prior-room contracts.

## 4. Observable flow and dependency graph

```text
Enter old festival preparation room
  ├─ inspect five central desks / five left-side lockers
  ├─ inspect blackboard isolation text
  └─ inspect interview record dated 2019-05-20
             ↓
      four statements place responsibility on 김민준
             ↓
      derive four hidden digits from the four writers
      + use a future unambiguous ordering cue (exact digits/order TBD)
             ↓
      open 도윤's cabinet
             ↓
      inspect four-writer collusive note
             ↓
      compare note handwriting against five desk samples
             ↓
      identify the single desk handwriting absent from the note
             ↓
      select/move that correct 김민준 desk
             ↓
      hidden floor/device mechanism opens 김민준's locker
             ↓
      inspect student ID (name + matching photo)
             ↓
      immediate identity confirmation and ordered ending montage
```

The room must visibly present five high-school desks grouped centrally and five lockers/cabinets on the left. Each desk has writing in a distinct handwriting style. Exact clue digits, code, statement wording, handwriting content, student names, association labels, and ordering cue remain TBD.

The blackboard reads exactly:

- `다들 아무 일 없었다는 듯 졸업했다.`
- `나만 그날에 멈춰 있다.`

These lines communicate isolation and resentment but must not identify the speaker/player as 김민준.

## 5. Object, clue, and item catalog

| Object/clue/item | Required role and repeat behavior |
|---|---|
| Five central desks | Represent the five committee members; each bears one distinct desk-writing sample and can be associated one-to-one with a student through a later approved, identity-safe cue |
| Five left-side lockers/cabinets | Spatial counterpart to the five desks; include 도윤's cabinet and 김민준's initially locked locker |
| Blackboard | Shows the two exact lines above; remains inspectable without confirming player identity |
| Interview record | Actual record dated `2019-05-20`; four people's statements concentrate responsibility on 김민준; contains four hidden handwriting digits and remains reinspectable |
| Cabinet clue/input | Uses the four digits plus an unambiguous, owner-approved ordering cue; exact digits, order, and input presentation are TBD |
| 도윤's cabinet | Opens only for the valid clue result; remains open afterward |
| Collusive note | Inside 도윤's cabinet; contains four distinct handwriting styles and indicates coordinated circumstances/statements intended to shift responsibility onto 김민준; remains reinspectable |
| Five desk handwriting samples | One distinct style per desk; exactly four match the note's four styles and one is absent |
| Correct movable desk | The desk whose writing is absent from the note; moving/selecting it operates the hidden mechanism |
| Hidden floor/device mechanism | Responds only to the correct desk and opens 김민준's locker; completed state does not revert |
| 김민준's locker | Initially locked; opens from the correct-desk mechanism and exposes one student ID |
| Student ID | Shows name `김민준` and a photo matching ROOM3's cleaned-mirror face; inspection is the exact identity/ending trigger and must not duplicate |

`도윤` is the confirmed cabinet referent. The complete five-name roster and exact desk/locker association treatment remain TBD.

## 6. Gameplay and ending contracts

### 6.1 Interview record and cabinet clue

- The record is visibly an actual interview record dated `2019-05-20`, connecting it to ROOM3's interview notice and actual interview date.
- It presents four distinguishable people's statements that collectively concentrate responsibility on 김민준. Exact statement/question wording is content TBD.
- Each statement/writer contributes one hidden digit through handwriting. Exact digits are TBD.
- A later owner-approved cue must define one unambiguous read order. Spatial placement or implementation iteration order must not accidentally become the answer.
- A wrong cabinet input keeps 도윤's cabinet locked, preserves all observations/progress, and allows retry. Correct input opens it permanently.

### 6.2 Collusive note and handwriting comparison

- The note indicates that the four students coordinated circumstances or statements to shift responsibility onto 김민준.
- Its four distinct handwriting styles match four, and only four, of the five desk samples one-to-one.
- The fifth desk style is absent, supporting that 김민준 did not participate in the collusive note.
- The room must eventually provide a clear one-to-one association between each desk and its student and a comparison surface clear enough to reject ambiguous or mismatched art.
- Exact handwriting art/content, full names, labels/nameplates, and comparison presentation are TBD.
- Identity-safety constraint: association cues may identify committee members and the target desk as needed for the puzzle, but must not label that desk as “the player's,” equate the mirror face with 김민준, or otherwise confirm `player = 김민준` before student-ID inspection.

### 6.3 Desk movement and locker reveal

- Selecting/moving the single desk whose handwriting is absent from the note operates a hidden floor/device mechanism and opens 김민준's locker.
- A wrong desk does not open that locker, does not mark the comparison solved, and permits retry without erasing prior progress.
- Exact wrong-desk feedback, reset, movement presentation, and mechanism visuals are TBD.
- Once correctly operated, the mechanism and locker remain in their completed/open states; repeated interaction does not duplicate the student ID or ending trigger.

### 6.4 Student ID and exact ending trigger

- Opening the locker alone does not confirm the player's identity or start the ending.
- The trigger is inspection of the student ID such that both `김민준` and the matching face photo are perceptible.
- The ID photo must canonically match the face the player observed in ROOM3's cleaned mirror.
- Identity confirmation and ending transition occur as one immediate interaction outcome. No further answer, memory puzzle, code, confirmation button, or collectible use intervenes.
- Exact camera timing and transition treatment are Design choices, but must not create an additional gameplay gate.

### 6.5 Ordered ending montage

The ending is a rapid still-image/panorama montage. It must use canonical or capture-ready representations of scenes the player directly observed and preserve this order:

1. ROOM3 mirror face → student-ID photo: `내 이름은 김민준이었다.`
2. Completed five-person preparation-committee photo: `나는 준비위원회 5명 중 한 명이었다.`
3. ROOM5 interview record → 도윤 cabinet note → handwriting comparison: the four victims coordinated statements and shifted responsibility to 김민준.
4. ROOM4 김민준 disciplinary record → court article: 김민준 received school discipline and criminal punishment and left school. Final wording among expulsion, departure, or withdrawal is TBD and must not be invented.
5. ROOM4 four-victim tracking plan: `복수를 계획했다.`
6. ROOM2 four sink photos: `모두를 죽였다.`
7. ROOM1 unfamiliar sealed room: after attempting suicide, he survived and awoke with memory loss. Exact final prose is TBD unless supplied by a bound source.

The montage reverses the meaning of familiar evidence; it must not introduce an unobserved replacement event as though the player had seen it. Exact prose not quoted above, shot duration, transitions, audio, and visual treatment remain content/Design TBD.

## 7. Required domain progress facts and repeat/failure behavior

These are gameplay facts, not classes, APIs, or save-schema requirements:

- whether the blackboard and interview record have been inspected;
- whether the cabinet clue is available and whether 도윤's cabinet is open;
- whether the collusive note and each required handwriting comparison are available for reinspection;
- whether the absent handwriting/desk has been correctly identified;
- whether the correct desk mechanism has operated and 김민준's locker is open;
- whether the student ID is available, has been inspected, and identity confirmation has fired;
- whether the ending has started/completed;
- whether each required upstream montage evidence beat was observed or remains recoverable before irreversible ending commitment.

Wrong code or wrong desk attempts preserve all valid progress and permit retry. Reinspection does not alter clue content. One-time openings, mechanism operation, identity confirmation, and ending transition do not duplicate or roll backward.

## 8. Asset and content needs checklist

No assets are produced by this specification. Later content/Design must supply:

- [ ] old classroom/festival-preparation-room presentation with five grouped desks and five left-side lockers/cabinets;
- [ ] fantasy memory/reality-overlap overlays that preserve clue readability;
- [ ] exact blackboard text;
- [ ] interview record dated `2019-05-20` with four statement areas;
- [ ] four hidden digits and a single owner-approved ordering cue (**all exact values/content TBD**);
- [ ] five visually distinct desk handwriting styles;
- [ ] four note handwriting styles that canonically match exactly four desk styles;
- [ ] legibility/comparison references proving the fifth style is absent;
- [ ] identity-safe desk-to-student association cue; full five-name roster and mechanism TBD;
- [ ] 도윤 cabinet, collusive note, movable correct desk, hidden mechanism, and 김민준 locker states;
- [ ] student ID with name `김민준` and a photo canonically matching the ROOM3 cleaned-mirror face;
- [ ] capture-ready/canonical montage source 1: ROOM3 mirror face and student-ID photo;
- [ ] source 2: completed five-person preparation-committee photo;
- [ ] source 3: ROOM5 interview record, 도윤 note, and handwriting comparison;
- [ ] source 4: ROOM4 disciplinary record and court article with owner-approved departure wording;
- [ ] source 5: ROOM4 four-victim tracking plan;
- [ ] source 6: ROOM2 four sink photos;
- [ ] source 7: ROOM1 unfamiliar sealed room;
- [ ] final approved montage narration/prose where this specification marks wording TBD.

## 9. Acceptance scenarios and evidence/oracles

The oracle is observed clue content, independently reviewed handwriting correspondence, persistent room state, and actual transition behavior—not an implementation's success message alone.

### A. Happy path

**Given** required upstream evidence continuity is satisfied, **when** the player reads the record, derives the ordered cabinet clue, opens 도윤's cabinet, identifies the sole desk style absent from the note, moves that desk, and inspects the student ID, **then** the locker opens, the ID confirms the name/photo match, and the ending starts immediately.

**Oracle:** direct captures of each clue/state transition, a reviewed four-of-five handwriting mapping, visible ID name/photo match, and actual ending playback.

### B. Wrong cabinet input

A wrong input leaves 도윤's cabinet locked, preserves progress, gives perceptible refusal feedback, and permits a later correct attempt. **Oracle:** actual lock state and before/after progress comparison.

### C. Ambiguous or mismatched handwriting rejection

If two desk samples could plausibly match one note writer, a note style has no desk match, more than one desk style is absent, or labels cannot establish one-to-one ownership, the content set fails acceptance and must not ship as a solvable comparison. **Oracle:** independent content review/matching exercise producing exactly four unique matches and one unique absence without implementation hints.

### D. Wrong desk and retry

Moving any non-target desk does not open 김민준's locker or award solved state; the correct desk remains selectable afterward. **Oracle:** observed mechanism/locker state after each wrong attempt and subsequent success with the unique target.

### E. Student-ID exact trigger

Opening the locker or merely seeing the ID does not start the ending. Inspecting it so name and matching photo are perceptible confirms identity and starts the ending exactly once. **Oracle:** event/state observation at pre-open, locker-open, ID-visible, and ID-inspected boundaries.

### F. Montage order and no extra puzzle

After ID inspection, the seven beats play in §6.5 order with the specified meanings, and no answer, code, item use, or memory-recovery puzzle intervenes. **Oracle:** captured ending timeline/storyboard compared beat-for-beat with §6.5.

### G. No premature identity reveal

Before ID inspection, the blackboard, labels, desk associations, UI feedback, and ROOM5 narration do not state or logically confirm that the player is 김민준. **Oracle:** human review of every pre-trigger player-visible surface, including absence checks for player-linked labels and mirror/name equivalence.

### H. Upstream evidence continuity

Attempting the irreversible ending path with a required montage source never strands the player after that source was skipped. In particular, skipped ROOM3 mirror evidence remains recoverable or is gated before ending commitment; once the ending plays, its recalled beats correspond to actually observed evidence. **Oracle:** end-to-end runs that intentionally skip each recoverable evidence surface, demonstrating the approved gate/backtracking route and later observed evidence before ID inspection.

### I. ROOM1–ROOM4/shared-system non-regression

ROOM5 integration preserves prior-room puzzle outcomes, required evidence reinspection/recovery, item/state identity, timer behavior if any, and transitions. **Oracle:** existing upstream acceptance/smoke coverage plus an observed ROOM1→ending run; ROOM5-only logs are insufficient.

## 10. Genuine TBDs and open questions

1. What canonical source/context package approves final narrative prose, names, records, and visual evidence?
2. What are the four hidden digits, their exact visual treatment, and the owner-approved unambiguous read-order cue?
3. What are the exact interview statements/questions and collusive-note wording? These remain content TBD, not gameplay Design work here.
4. What is the complete five-student roster, and what identity-safe mechanism associates each desk with one student without confirming the player's identity early?
5. What exact handwriting samples/art make four matches and one absence independently unambiguous?
6. What is the wrong-desk feedback/reset presentation?
7. What final school-outcome wording is approved for beat 4: expulsion, departure, withdrawal, or another supplied term?
8. What exact final prose is approved for beats 3, 4, and 7 where this specification intentionally summarizes rather than invents narration?
9. Which owner-approved cross-room gate/backtracking policy guarantees direct observation and recoverability of all montage evidence, especially ROOM3's mirror?
10. What persistence lifetime and replay policy apply to ROOM5 completion and the ending?

## 11. Design fence

Later Design/implementation/content work owns Unity scene layout and hierarchy; classes, modules, APIs, state storage, save/load, and shared-system integration; input and movement mechanics; cabinet UI; handwriting comparison presentation; wrong-attempt feedback; camera, overlays, lighting, animation, audio, and transition effects; production of every listed asset; exact TBD clue/content values and final prose; and test harness/automation details.

Those choices must preserve this flow, the unique handwriting oracle, identity-safe reveal boundary, exact student-ID trigger, ordered montage, continuity invariant, and no-extra-puzzle terminal without treating this Draft as approval.
