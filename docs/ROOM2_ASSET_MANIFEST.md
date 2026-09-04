# ROOM2 Asset Manifest

Canonical human-readable source for ROOM2 art requirements and runtime image-library mappings. Runtime slots are declared on `Room2ImageLibrary` and populated by `Room2ImageLibraryBuilder`; the mapping table is therefore both the artist delivery checklist and the builder contract.

Scope guardrails: preserve every current PNG path and Unity GUID; do not rename, move, edit, delete, redraw, or duplicate current art. ROOM3 is out of scope. This manifest authorizes asset delivery and mapping only; presentation wiring and gameplay changes require a later phase.

“Missing and required” means required to declare ROOM2 replacement art complete, not currently required by the playable-runtime `IsReady` gate or by release acceptance. “Missing optional override” means the shared loaded/magnified pair already fulfills the delivery contract; the file is only an optional per-photo replacement. A later acceptance decision must explicitly promote replacement-art completeness to a release gate.

## Delivery contract

- Match the existing ROOM2 dark-red darkroom style, lighting, texture, and perspective of the named reference image. Do not add UI buttons, hotspot marks, captions, or baked Korean text.
- Full sink/enlarger views and enlarged results: `1402×1122`. The unlocked door view: `1118×839`, matching `room2_door_closeup.png` exactly.
- Exact-registration layers use RGBA transparency, match the listed base image canvas exactly, and contain only the named object/surface as opaque pixels:
  - `room2_right_old_photo_fragment_drawer.png`: `1140×911`, registered to `room2_computer_area_drawer_open.png`.
  - `room2_computer_memo_screen_base.png`: `1402×1122`, registered to `room2_computer_closeup_usb_inserted.png`; only the powered CRT screen treatment is opaque, with no memo lettering.
  - `room2_sink_wet_photos_layer.png`: `1402×1122`, registered to `room2_sink_closeup_drained.png`; only the four wet photos are opaque.
- `room2_old_metal_hook.png`: tight-cropped transparent RGBA object art, recommended `768×256`, matching the hook orientation and proportions in `room2_overview_hook_available.png`. Keep modest transparent padding. This one sprite must remain usable both as a positioned room object and as inventory/detail art.
- Inventory/inspection images: `1024×1024` RGBA with consistent object scale and margins. The four sink-photo images must be visually distinguishable but must not show X/Y/Z/W or a solved mapping; the runtime card supplies the exact `사진 1`–`사진 4` labels.
- `room2_enlarger_closeup_before_use.png` must show the enlarger body, controls, and empty carrier/work surface closely enough to make clicking or dropping a photo understandable. It must not reuse the wider sink/enlarger area view or the through-lens projection-floor view.
- The enlarger two-stage workspace has two shared presentation slots: `room2_enlarger_photo_loaded.png` for a photo loaded but not magnified, and `room2_enlarger_photo_magnified.png` for a magnified presentation fallback. Do not bake X/Y/Z/W or `X=1`-style solved mappings into either shared raster.
- Enlarged per-photo results reuse the framing of `room2_enlarger_reveal.png`. Photo 1/2/3/4 visibly reveals only X/Y/Z/W respectively in the exposed image area; do not bake `X=1`-style solved mappings into the raster. Runtime state/text owns the mapping statement.
- New PNGs receive newly generated Unity `.meta` files during import; commit each new PNG with its own generated `.meta`. Never copy or reuse another asset's GUID.

### Glossary

- `Room2ImageLibrary`: typed runtime sprite slots.
- `Room2ImageLibraryBuilder`: the exact asset-path-to-slot mapping.
- `Room2SurfacePresentation`: later consumer that selects a background for the current surface; not changed by this manifest phase.
- `IsReady`: current playable fallback readiness, intentionally tolerant of missing replacement art.
- `IsRoom2ReplacementArtComplete`: art-delivery completeness only; not yet a release gate.

## Composition and text contracts

- Missing art is intentional until final PNGs are delivered. Future files must plug into the listed builder paths; do not guess alternate filenames.
- `Room2ImageLibrary.IsReady` remains the playable-runtime readiness gate and intentionally excludes absent future replacement art. `IsRoom2ReplacementArtComplete` reports whether this manifest's required replacement-art slots are filled.
- The old metal hook uses one reusable object/detail image: `oldMetalHook`. Inventory/detail presentation should reuse that sprite rather than creating a second hook filename unless a later spec changes the contract.
- The right old-photo fragment is separate from the ROOM1/left old-photo fragment (`InventoryItemType.PhotoFragment`) and separate from the four numbered wet sink photos.
- The four numbered sink photos are individual inventory/inspection sprites. They are not the left/right old-photo fragments.
- Drained-sink composition uses a separate photos layer contract: `sinkCloseupDrained` is the drained sink base; `sinkWetPhotosLayer` is composited over it only while the four wet numbered photos are available.
- Exact Korean computer memo wording remains runtime text, not baked/generated lettering. `computerMemoScreenBase` is only the powered/memo screen visual base or screen overlay beneath that text.
- `enlargerReveal` is the legacy serialized alias for the empty projection-floor/base result view. The builder assigns `enlargedEmptyFloorBase` to the same Sprite object, not merely another copy at the same path. Neither is the missing dedicated enlarger-object closeup before use, the loaded-photo presentation, or the shared magnified fallback.
- `room2_computer_area_drawer_open.png` already exists and is mapped, but `Room2SurfacePresentation` currently selects `computerAreaDrawerClosed` for `ComputerArea`; the open drawer is currently represented by a code-rendered patch. Do not redraw or duplicate the existing drawer-open PNG.

## Runtime mapping table

| Path | State | Library field | Current presentation status |
| --- | --- | --- | --- |
| `Assets/Art/Room2/Views/Overview/room2_overview_hook_available.png` | Already present and mapped | `overviewHookAvailable` | Legacy whole-frame hook-present source kept for comparison/future patch extraction; not selected as a playable whole background. |
| `Assets/Art/Room2/Views/Overview/room2_overview_hook_collected.png` | Already present and mapped | `overviewHookCollected` | Selected by `Room2SurfacePresentation` for `Overview`; stable playable overview background. |
| `Assets/Art/Room2/Layers/room2_old_metal_hook.png` | Missing and required | `oldMetalHook` | Presentation can show this object layer when supplied; currently falls back to a code-rendered localized hook placeholder. Reuse for item/detail art. |
| `Assets/Art/Room2/Views/Computer/room2_computer_area_drawer_closed.png` | Already present and mapped | `computerAreaDrawerClosed` | Selected by `Room2SurfacePresentation` for `ComputerArea`. |
| `Assets/Art/Room2/Views/Computer/room2_computer_area_drawer_open.png` | Present but not yet used by presentation | `computerAreaDrawerOpen` | Already mapped/catalogued, but `Room2SurfacePresentation` does not select it; current open-drawer state uses a code-rendered patch. |
| `Assets/Art/Room2/Layers/room2_right_old_photo_fragment_drawer.png` | Missing and required | `rightOldPhotoFragmentDrawerLayer` | Future layer for the right old-photo fragment visible in the open drawer; currently code-rendered as a patch. |
| `Assets/Art/Room2/Inventory/room2_right_old_photo_fragment_inspection.png` | Missing and required | `rightOldPhotoFragmentInventoryInspection` | Future inventory/inspection image for the right old-photo fragment; not wired yet. |
| `Assets/Art/Room2/Views/Computer/room2_computer_closeup.png` | Already present and mapped | `computerCloseup` | Selected by `Room2SurfacePresentation` for `ComputerCloseup`. |
| `Assets/Art/Room2/Views/Computer/room2_computer_closeup_usb_inserted.png` | Already present and mapped | `computerCloseupUsbInserted` | Mapped but not selected by `Room2SurfacePresentation`; presentation currently uses base closeup plus code/UI state. |
| `Assets/Art/Room2/Layers/room2_computer_memo_screen_base.png` | Missing and required | `computerMemoScreenBase` | Future visual base/overlay beneath runtime Korean memo text; current memo screen is code-rendered. |
| `Assets/Art/Room2/Views/Sink/room2_sink_enlarger_area.png` | Already present and mapped | `sinkEnlargerArea` | Selected by `Room2SurfacePresentation` for `SinkArea`. |
| `Assets/Art/Room2/Views/Sink/room2_sink_enlarger_area_closeup.png` | Already present and mapped | `sinkEnlargerAreaCloseup` | Selected by `Room2SurfacePresentation` for `EnlargerCloseup`; route/area closeup, not the missing dedicated enlarger-object closeup. |
| `Assets/Art/Room2/Views/Sink/room2_sink_closeup_plugged.png` | Already present and mapped | `sinkCloseupPlugged` | Selected by `Room2SurfacePresentation` for `SinkCloseup`. |
| `Assets/Art/Room2/Views/Sink/room2_sink_closeup_drained.png` | Missing and required | `sinkCloseupDrained` | Future drained sink base after plug/drain state; current drained sink indication is code-rendered. |
| `Assets/Art/Room2/Layers/room2_sink_wet_photos_layer.png` | Missing and required | `sinkWetPhotosLayer` | Future separate layer over `sinkCloseupDrained` while four wet numbered photos are available; current photos indication is code-rendered. |
| `Assets/Art/Room2/Inventory/room2_sink_photo_1_inspection.png` | Missing and required | `sinkPhoto1InventoryInspection` | Future distinct numbered wet photo 1 inventory/inspection art; reveals X after enlargement. |
| `Assets/Art/Room2/Inventory/room2_sink_photo_2_inspection.png` | Missing and required | `sinkPhoto2InventoryInspection` | Future distinct numbered wet photo 2 inventory/inspection art; reveals Y after enlargement. |
| `Assets/Art/Room2/Inventory/room2_sink_photo_3_inspection.png` | Missing and required | `sinkPhoto3InventoryInspection` | Future distinct numbered wet photo 3 inventory/inspection art; reveals Z after enlargement. |
| `Assets/Art/Room2/Inventory/room2_sink_photo_4_inspection.png` | Missing and required | `sinkPhoto4InventoryInspection` | Future distinct numbered wet photo 4 inventory/inspection art; reveals W after enlargement. |
| `Assets/Art/Room2/Views/Sink/room2_enlarger_closeup_before_use.png` | Missing and required | `enlargerCloseupBeforeUse` | Future dedicated enlarger-object closeup before use; not the existing area closeup or empty reveal floor. |
| `Assets/Art/Room2/Views/Sink/room2_enlarger_reveal.png` | Already present and mapped | `enlargerReveal`, `enlargedEmptyFloorBase` | Selected for empty `EnlargerReveal` and as the final fallback when no per-photo result or shared magnified art exists. Legacy alias preserved. |
| `Assets/Art/Room2/Views/Sink/room2_enlarger_photo_loaded.png` | Missing and required | `enlargerPhotoLoaded` | Future shared workspace image for a valid sink photo loaded but not yet magnified; current code uses a localized placeholder if absent. |
| `Assets/Art/Room2/Views/Sink/room2_enlarger_photo_magnified.png` | Missing and required | `enlargerPhotoMagnified` | Future shared magnified presentation fallback when a per-photo final result sprite is absent; runtime mapping text remains authoritative. |
| `Assets/Art/Room2/Views/Sink/room2_enlarger_photo1_result.png` | Missing optional override | `enlargedPhoto1Result` | Optional enlarged photo 1 replacement. Without it, the required shared magnified art is used and runtime text shows X=1. |
| `Assets/Art/Room2/Views/Sink/room2_enlarger_photo2_result.png` | Missing optional override | `enlargedPhoto2Result` | Optional enlarged photo 2 replacement. Without it, the required shared magnified art is used and runtime text shows Y=2. |
| `Assets/Art/Room2/Views/Sink/room2_enlarger_photo3_result.png` | Missing optional override | `enlargedPhoto3Result` | Optional enlarged photo 3 replacement. Without it, the required shared magnified art is used and runtime text shows Z=3. |
| `Assets/Art/Room2/Views/Sink/room2_enlarger_photo4_result.png` | Missing optional override | `enlargedPhoto4Result` | Optional enlarged photo 4 replacement. Without it, the required shared magnified art is used and runtime text shows W=4. |
| `Assets/Art/Room2/Views/Door/room2_door_closeup.png` | Already present and mapped | `doorCloseup` | Selected by `Room2SurfacePresentation` for `DoorCloseup`. |
| `Assets/Art/Room2/Views/Door/room2_door_unlocked_closeup.png` | Missing and required | `doorUnlockedCloseup` | Future unlocked exit/door visual state; current unlocked indication is code-rendered. |
| `Assets/Art/Room2/Views/Door/room2_keypad_closeup.png` | Already present and mapped | `keypadCloseup` | Selected by `Room2SurfacePresentation` for `Keypad`. |

## Code-rendered ROOM2 presentation states with no raster slot

| State | Current presentation status |
| --- | --- |
| Hook fallback label | Code-rendered only when `oldMetalHook` is absent; replaced by `oldMetalHook` when delivered. |
| Open drawer patch | Code-rendered despite the existing mapped drawer-open PNG; deferred until visual wiring phase. |
| Right old-photo fragment patch | Code-rendered until `rightOldPhotoFragmentDrawerLayer` is delivered and wired. |
| Computer memo text | Must remain runtime text over `computerMemoScreenBase`; no raster lettering. |
| Drained sink patch | Code-rendered until `sinkCloseupDrained` is delivered and wired. |
| Four wet photos available patch | Code-rendered until `sinkWetPhotosLayer` is delivered and wired. |
| Keypad/door unlocked patch | Code-rendered until `doorUnlockedCloseup` is delivered and wired. |
| Enlarged mapping label | Runtime text currently overlays fallback/result view; result art may reveal marks, but puzzle text/state remains runtime-driven. |
