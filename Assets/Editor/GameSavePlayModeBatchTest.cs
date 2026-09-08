#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Runs a real scene reload, using an isolated key rather than the player's saved game.
public static class GameSavePlayModeBatchTest
{
    private const string Key = "GhostGame.Tests.PlayResume";
    private static int phase, frames, lastFrame;
    private static double deadline;
    private static GameSaveSession session;
    private static GameSaveData saved;
    private static float menuTime;
    public static void Run()
    {
        new GameSaveStore(Key).Clear();
        EditorSceneManager.OpenScene("Assets/Scenes/Room5.unity");
        EditorApplication.playModeStateChanged += Entered;
        EditorApplication.isPlaying = true;
    }
    private static void Entered(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        phase = frames = 0; lastFrame = -1; deadline = EditorApplication.timeSinceStartup + 90;
        EditorApplication.update += Tick;
    }
    private static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Save/resume test timed out.");
            if (phase == 11)
            {
                var first = Room1GameController.Instance;
                if (first == null || !first.IsSaveReady || GameSaveSession.InputBlocked) return;
                Require(new GameSaveStore(Key).TryRead(out var oldSave) && oldSave.scene == "Room5" && oldSave.room5.ending,
                    "New Game deleted or silently replaced the previous checkpoint.");
                Require(InventoryManager.Instance.ItemCount == 0 && !first.PhoneUnlocked, "New Game did not reset the live run.");
                session.RequestSave(); phase = 12; return;
            }
            if (phase == 12)
            {
                if (!new GameSaveStore(Key).TryRead(out var newSave) || newSave.scene != "HorrorRoom") return;
                Require(newSave.inventory.Length == 0 && !newSave.room1.phoneUnlocked, "Manual replacement did not save the new run.");
                Debug.Log("[GameSavePlayModeBatchTest] PASS - manual save only, landing gate, new-run checkpoint preservation, cabinet instruction visibility, all five reload adapters, expiry and ending.");
                Finish(0); return;
            }
            if (phase == 4)
            {
                var first = Room1GameController.Instance;
                if (first == null || !first.IsSaveReady || GameSaveSession.InputBlocked) return;
                Require(first.PhoneUnlocked && first.RightDrawerCompleted && InventoryManager.Instance.HasItem(InventoryItemType.USB),
                    "ROOM1 bootstrap or progress was missing after continuation reload.");
                var rules = new Room2Rules(); rules.UseUsb(true); rules.CollectHook(); rules.TryDrainSinkWithHook();
                rules.CollectSinkPhotos(); rules.InspectPhoto(Room2SinkPhoto.Photo2);
                var state = rules.CaptureSaveState(); state.rightPiece = true;
                Replay(new GameSaveData { scene = "Room2", visitedRooms = 2, remainingSeconds = 2900, room2 = state,
                    inventory = new[] { InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment,
                        InventoryItemType.SinkPhoto1, InventoryItemType.SinkPhoto2, InventoryItemType.SinkPhoto3, InventoryItemType.SinkPhoto4 } }, 5);
                return;
            }
            if (phase == 5)
            {
                var second = UnityEngine.Object.FindFirstObjectByType<Room2Bootstrap>();
                if (second?.Timer == null || GameSaveSession.InputBlocked) return;
                Require(second.Controller.Rules.IsMemoAvailable && second.Controller.Rules.IsSinkDrained &&
                    second.Controller.Rules.IsPhotoRevealed(Room2SinkPhoto.Photo2) && InventoryManager.Instance.ItemCount == 6 &&
                    !InventoryManager.Instance.HasItem(InventoryItemType.USB), "ROOM2 restore lost progress or respawned consumed USB.");
                var state = new Room3Rules().CaptureSaveState();
                state.cabinet = true; state.tissue = true; state.tissueConsumed = true; state.mirrorClean = true;
                state.drawerUnlocked = true; state.notice = true;
                Replay(new GameSaveData { scene = "Room3", visitedRooms = 4, remainingSeconds = 2700, room3 = state,
                    inventory = new[] { InventoryItemType.StudentInterviewNotice } }, 6);
                return;
            }
            if (phase == 6)
            {
                var third = UnityEngine.Object.FindFirstObjectByType<Room3Bootstrap>();
                if (third?.Timer == null || GameSaveSession.InputBlocked) return;
                Require(third.Controller.Rules.IsTissueConsumed && third.Controller.Rules.IsMirrorCleaned &&
                    third.Controller.Rules.IsCabinetLockRetired && third.Controller.Rules.IsNoticeAcquired &&
                    !InventoryManager.Instance.HasItem(InventoryItemType.CleanTissue), "ROOM3 consumed items/retired locks were not restored.");
                Replay(new GameSaveData { scene = "Room4", visitedRooms = 8, remainingSeconds = 2500,
                    inventory = Array.Empty<InventoryItemType>(), room4 = new Room4GameController.SaveState {
                        drawerUnlocked = true, film = true, filmPlaced = true, mapInitialized = true, route = Array.Empty<Vector2>() } }, 7);
                return;
            }
            if (phase == 7)
            {
                var fourth = Room4GameController.Instance;
                if (fourth == null || !fourth.IsSaveReady || GameSaveSession.InputBlocked) return;
                var ui = UnityEngine.Object.FindFirstObjectByType<Room4ImageNavigationUI>(); ui.ShowMap();
                Require(fourth.FilmPlacedOnMap && !fourth.FilmOverlayVisible && ui.MapExampleInitialized && ui.MapRoutePointCount == 0 &&
                    !InventoryManager.Instance.HasItem(InventoryItemType.Film), "ROOM4 restore reseeded a cleared route or respawned film.");
                var expired = new GameSaveData { scene = "Room4", visitedRooms = 8, remainingSeconds = 0,
                    inventory = Array.Empty<InventoryItemType>(), room4 = fourth.CaptureSaveState() };
                Replay(expired, 8); return;
            }
            if (phase == 8)
            {
                var fourth = Room4GameController.Instance;
                if (fourth == null || !fourth.IsSaveReady || GameSaveSession.InputBlocked) return;
                Require(fourth.TimeExpired && RoomCountdownTimer.SharedRemainingSeconds == 0, "Expired save resumed with playable time.");
                Replay(new GameSaveData { scene = "Room5", visitedRooms = 16, remainingSeconds = 1200,
                    inventory = Array.Empty<InventoryItemType>(), room5 = new Room5GameController.SaveState {
                        doyunUnlocked = true, openedDoyun = true, minjunUnlocked = true, minjunOpen = true,
                        studentId = true, ending = true, lastDesk = 3, desks = new[] { false, false, false, true, false, false } } }, 9);
                return;
            }
            if (phase == 9)
            {
                var fifth = Room5GameController.Instance;
                if (fifth == null || !fifth.IsSaveReady || GameSaveSession.InputBlocked) return;
                Require(fifth.EndingStarted && Mathf.Abs(RoomCountdownTimer.SharedRemainingSeconds - 1200) < .1f &&
                    !InventoryManager.Instance.HasItem(InventoryItemType.StudentId), "Ending restore did not stop time or acquired student ID.");
                ClearPresentationFixture();
                session.NewGameForTesting(); phase = 11; return;
            }
            var controller = Room5GameController.Instance;
            if (controller == null || !controller.IsSaveReady || Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            frames++;
            if (phase == 0 && frames > 10 && !SceneEntryInputGuard.IsBlocked)
            {
                session = GameSaveSession.StartForTesting(Key, false);
                Require(!GameSaveSession.InputBlocked && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Room5" && !new GameSaveStore(Key).HasData,
                    "Direct editor scene entry must not force landing, load another room or write a checkpoint.");
                UnityEngine.Object.DestroyImmediate(session.gameObject);
                session = GameSaveSession.StartForTesting(Key);
                Require(GameSaveSession.InputBlocked && !new GameSaveStore(Key).HasData, "Fresh launch must show landing without writing a save.");
                session.EnterCurrentSceneForTesting(); // Isolated ROOM5 fixture; production New Game starts ROOM1.
                controller.SubmitDoyunPassword("3142"); controller.OpenDoyunLocker();
                controller.CollectInterviewRecord();
                controller.MoveDesk(1);
                var ui = UnityEngine.Object.FindFirstObjectByType<Room5ImageNavigationUI>();
                controller.CloseDoyunLocker(); controller.OpenDoyunLocker();
                Require(!ui.IsDeskInstructionVisible, "Cabinet opening displayed the note instruction prematurely.");
                ui.ShowNote();
                Require(ui.IsDeskInstructionVisible, "Successful note pickup failed to show the instruction.");
                phase = 1; frames = 0;
            }
            else if (phase == 1 && frames > 10)
            {
                Require(!new GameSaveStore(Key).HasData, "Playing silently wrote an automatic save.");
                var ui = UnityEngine.Object.FindFirstObjectByType<Room5ImageNavigationUI>();
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var bar = (GameObject)typeof(Room5ImageNavigationUI).GetField("messageBar", flags).GetValue(ui);
                Require(ui.IsDeskInstructionVisible && bar.transform.GetSiblingIndex() == bar.transform.parent.childCount - 1,
                    "Note inspection hid the required instruction behind its modal.");
                ui.ProcessInspectionPointer(new Vector2(-10000, -10000));
                session.RequestSave(); phase = 10; frames = 0;
            }
            else if (phase == 10 && frames > 10)
            {
                Require(new GameSaveStore(Key).TryRead(out saved), "Explicit manual save was not written.");
                Require(saved.scene == "Room5" && saved.room5.desks[1] && saved.inventory.Length == 2, "Saved run is missing pickup/penalty state.");
                UnityEngine.Object.DestroyImmediate(session.gameObject);
                session = GameSaveSession.StartForTesting(Key);
                Require(GameSaveSession.InputBlocked, "Continue menu did not block gameplay.");
                menuTime = RoomCountdownTimer.SharedRemainingSeconds;
                phase = 2; frames = 0;
            }
            else if (phase == 2 && frames > 30)
            {
                Require(Mathf.Abs(RoomCountdownTimer.SharedRemainingSeconds - menuTime) < .1f, "Timer advanced while choosing whether to continue.");
                session.ContinueForTesting(); phase = 3; frames = 0;
            }
            else if (phase == 3 && frames > 10 && !GameSaveSession.InputBlocked)
            {
                Require(!UnityEngine.Object.FindFirstObjectByType<Room5ImageNavigationUI>().IsDeskInstructionVisible,
                    "Save restoration replayed the note pickup instruction.");
                Require(controller.HasMovedDesk(1) && controller.HasOpenedDoyunLocker && !controller.MinjunLockerUnlocked,
                    "Scene reload lost puzzle state.");
                Require(InventoryManager.Instance.ItemCount == 2 && InventoryManager.Instance.HasItem(InventoryItemType.InterviewRecord) &&
                    InventoryManager.Instance.HasItem(InventoryItemType.BetrayalNote), "Scene reload duplicated/lost items.");
                Require(RoomCountdownTimer.SharedRemainingSeconds <= saved.remainingSeconds &&
                    RoomCountdownTimer.SharedRemainingSeconds > saved.remainingSeconds - 3f, "Remaining time was not restored.");
                float before = controller.RemainingSeconds;
                controller.MoveDesk(1);
                Require(Mathf.Abs(controller.RemainingSeconds - before) < .1f, "A previously penalized desk charged again after reload.");
                UnityEngine.Object.DestroyImmediate(session.gameObject);
                new GameSaveStore(Key).Write(new GameSaveData { scene = "HorrorRoom", visitedRooms = 1, remainingSeconds = 3000,
                    inventory = new[] { InventoryItemType.USB }, room1 = new Room1GameController.SaveState { phoneUnlocked = true, rightDone = true } });
                session = GameSaveSession.StartForTesting(Key);
                session.ContinueForTesting(); phase = 4;
            }
        }
        catch (Exception ex) { Debug.LogException(ex); Finish(1); }
    }
    private static void ClearPresentationFixture()
    {
        var presentation = UnityEngine.Object.FindFirstObjectByType<GamePresentation>();
        if (presentation != null) UnityEngine.Object.DestroyImmediate(presentation.gameObject);
    }
    private static void Replay(GameSaveData fixture, int nextPhase)
    {
        ClearPresentationFixture();
        UnityEngine.Object.DestroyImmediate(session.gameObject);
        new GameSaveStore(Key).Write(fixture);
        session = GameSaveSession.StartForTesting(Key);
        session.ContinueForTesting(); phase = nextPhase;
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static void Finish(int code)
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= Entered;
        if (session != null) UnityEngine.Object.DestroyImmediate(session.gameObject);
        ClearPresentationFixture();
        new GameSaveStore(Key).Clear();
        EditorApplication.Exit(code);
    }
}
#endif
