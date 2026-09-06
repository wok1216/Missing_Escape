# ROOM4 Current Behavior and Structure Snapshot

**Branch:** `integration/room1-5-shared`

**Snapshot point:** after merging `origin/inventory-implementation` commit `8c3ce07` (`4번방 완료`) into the integration branch.

**Purpose:** preserve current behavior before playtest-driven fixes and later refactoring. This is a snapshot of the implementation as-is, not a target design.

**Verification:** Code-reading snapshot only. Unity compilation and actual play have not been verified for this snapshot.

Shared behavior and refactor boundary: [Shared snapshot](SHARED_CURRENT_SNAPSHOT.md).

Primary files:

- `Assets/Scripts/Room4GameController.cs`
- `Assets/Scripts/Room4ImageNavigationUI.cs`
- `Assets/Scripts/Room4ImageLibrary.cs`
- `Assets/Scripts/Room4PuzzleSettings.cs`
- `Assets/Resources/Room4ImageLibrary.asset`
- `Assets/Resources/Room4PuzzleSettings.asset`
- Scene: `Assets/Scenes/Room4.unity`
- Art: `Assets/4번방/`

### Runtime structure

- `Room4GameController` owns state and rules:
  - `DrawerOpened`
  - `FilmCollected`
  - `FilmPlacedOnMap`
  - `DoorUnlocked`
  - `RoomCleared`
  - `TimeExpired`
- `Room4ImageNavigationUI` owns the image views, hotspots, drawer keypad UI, door keypad UI, map clue overlay, clear overlay, and next-room button.
- `Room4PuzzleSettings` owns configurable passwords and map clue display settings.

### Current player flow

1. ROOM4 auto-creates `Room4GameController` when active scene name is `Room4`.
2. Controller ensures a camera exists, gets/creates shared inventory, loads `Room4ImageLibrary` and `Room4PuzzleSettings`, creates UI, subscribes to `ItemActivated`, and starts/continues the one-hour shared timer.
3. Player can inspect:
   - overview
   - left wall
   - map
   - right wall
   - first newspaper
   - crossword newspaper
   - W memo
   - X memo
   - memo pad message
   - drawer keypad
   - drawer
   - door
   - door keypad
4. Drawer password is read from `Room4PuzzleSettings.drawerPassword` and must be five digits.
5. Door password is read from `Room4PuzzleSettings.doorPassword` and must be four digits.
6. Current asset snapshot has both `drawerPassword` and `doorPassword` empty, so password submission currently reports configuration errors unless set by editor tooling or smoke-test override.
7. After drawer password succeeds, drawer opens and film can be collected.
8. Film collection adds `InventoryItemType.Film` to inventory.
9. Film use succeeds only while the current UI view is the map.
10. Correct film placement:
    - sets `FilmPlacedOnMap = true`
    - removes `Film` from inventory
    - refreshes the map view
    - displays map clues from settings, currently `Z8` and `Y6`
11. Door password success:
    - sets `DoorUnlocked = true`
    - sets `RoomCleared = true`
    - stops timer
    - closes inventory
    - shows room clear overlay
12. Clear overlay button calls `MoveToNextRoom()` and loads `Room5` if the scene is available in Build Settings.

### Current image/state behavior

- Right wall uses `rightWallDrawerOpened` after drawer opens.
- Map uses `mapWithFilm` after film is placed.
- Drawer uses `drawerWithFilm` before film collection and `drawerEmpty` after film collection.
- Door and drawer keypad overlays are programmatically created over art-aligned keypad sprites.

### Regression points to verify before refactor

- `Room4PuzzleSettings.asset` needs real drawer/door passwords before production playtest.
- Film can be placed by map click and by inventory item activation while on map.
- Film activation outside map shows the “not here” message and does not consume the film.
- Film is not duplicated on repeated drawer clicks.
- Clear overlay loads `Room5`.
- Timer/expiration behavior does not create duplicate timer canvases across room transitions.
