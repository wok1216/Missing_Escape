# Shared System Integration Spec

## Scope and authority

This document freezes the phase boundary for the current shared-system integration. It does not redesign any room puzzle. The authoritative baselines are:

- Inventory: ROOM1 snapshot at `06bfbc188c225a4990465856ebe553afdbf130fc`, `Assets/Scripts/InventoryManager.cs` blob `2e43c64288ae69aa8a9e08c75ca09538450953df`.
- Timer: shared timer snapshot at the same commit, including `RoomCountdownTimer.cs`, `RoomTimerSettings.cs`, and `Resources/RoomTimerSettings.asset`.

## Phase boundary

- Only Inventory and Timer are adopted shared gameplay systems in this phase.
- The inventory baseline is the ROOM1 behavior frozen in `docs/SHARED_INVENTORY_SPEC.md`.
- The timer baseline is the per-room shared timer behavior frozen in `docs/SHARED_TIMER_SPEC.md`.
- ROOM1, ROOM2, ROOM3, and ROOM5 puzzle logic is out of scope and must not be changed by this integration.
- ROOM2/3 may receive only the adapters/extensions needed to consume the shared inventory/timer contracts.
- Inventory may coordinate ownership, UI, item activation/preview, pointer ownership, and room-owned extension points. It must not become the source of puzzle truth.
- Timer may coordinate countdown, visible state, explicit deductions, stop, expiry overlay, inventory closure on expiry, and retry callback/default reload. It must not become the source of puzzle truth.

## Explicitly deferred choices

The following are later phases and must not be folded into this integration:

- ROOM4 integration.
- Final scene progression/navigation.
- Save/load.
- WebGL deployment.
- Performance optimization.
- Global wording/art polish.
- Broad room refactors or architecture rewrites.
- Cross-room timer persistence or global time budgets.
- Generalized scene progression. It may be named as a future shared-system candidate, but it is not specified now.

## Success terminal for this phase

The current success terminal is a common integration base that compiles and passes focused shared-system and room non-regression checks. This terminal means “safe base for further integration,” not final integration, deployment readiness, or content-complete gameplay.

Future changes to room logic require a separate confirmed Spec before mutation.

## Acceptance scenarios

- The shared inventory contract preserves ROOM1/5 observable inventory behavior while allowing ROOM2/3 to route item drag-release and room-owned presentation/combination outcomes through shared surfaces.
- The shared timer contract preserves ROOM1/5 12-minute per-room behavior while allowing ROOM2/3 to consume timer surfaces only where their room-owned rules confirm it.
- Focused non-regression checks show ROOM1/2/3/5 puzzle outcomes unchanged except for their consumption of the adopted shared inventory/timer contracts.
- ROOM2/3 adapters/extensions do not move correctness, progression, item-consumption policy, or rollback decisions out of room Rules/Controllers.
- No implementation claims final scene progression, ROOM4 readiness, save/load readiness, WebGL readiness, broad refactor completion, or deployment readiness as part of this phase.

## Stop condition

Stop this phase when:

1. `docs/SHARED_INVENTORY_SPEC.md`, `docs/SHARED_TIMER_SPEC.md`, and this document exist and freeze the contracts above;
2. a common integration base compiles; and
3. focused shared-system and room non-regression checks pass.

A blocking ambiguity must be reported and implementation must stop, but reporting it does not satisfy this phase's success terminal. If work requires changing any room puzzle logic, adding deferred systems, redesigning shared architecture beyond the contract surfaces, or claiming final deployment readiness, stop and request a separate confirmed Spec.

## Evidence / oracles

- Baseline source snapshots named above, read directly with `git show 06bfbc1:<path>`.
- Focused shared-system tests and room non-regression tests.
- Runtime observations of the relevant scenes where needed.
- Build/test pass logs may support verification, but they are not substitutes for source-snapshot and behavior oracles.

## Known ambiguity policy

When current ROOM2/3 behavior conflicts with the ROOM1 inventory baseline, preserve ROOM1 baseline behavior and report the fork. Do not silently reinterpret ROOM2/3 implementation details as shared baseline behavior.
