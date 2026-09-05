#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Room4BatchSmokeTest
{
    private static int updateCount;
    private static bool exitEditorWhenFinished;

    [MenuItem("Tools/Room 4/Run Smoke Test")]
    public static void Run()
    {
        exitEditorWhenFinished = Application.isBatchMode;
        EditorSceneManager.OpenScene("Assets/Scenes/Room4.unity");
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        EditorApplication.isPlaying = true;
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode)
            return;

        updateCount = 0;
        EditorApplication.update += ValidateAfterStartup;
    }

    private static void ValidateAfterStartup()
    {
        updateCount++;
        if (updateCount < 5)
            return;

        EditorApplication.update -= ValidateAfterStartup;

        try
        {
            Room4GameController controller = UnityEngine.Object.FindFirstObjectByType<Room4GameController>();
            Room4ImageNavigationUI roomUI = UnityEngine.Object.FindFirstObjectByType<Room4ImageNavigationUI>();

            Require(controller != null, "Room4GameController was not created.");
            Require(roomUI != null, "Room4ImageNavigationUI was not created.");
            Require(GameObject.Find("Room4Canvas") != null, "Room4Canvas was not created.");
            Require(InventoryManager.Instance != null, "InventoryManager was not created.");
            Require(UnityEngine.Object.FindFirstObjectByType<RoomCountdownTimer>() != null,
                "Shared room timer was not created.");
            Require(Mathf.Abs(RoomCountdownTimer.SharedTotalSeconds - 3600f) < 0.1f,
                "Shared timer duration is not one hour in Room 4.");
            Require(roomUI.HasAdjustableMapClues, "Adjustable map clue labels were not created.");

            Require(roomUI.HasArtworkAlignedKeypads, "Artwork-aligned keypad controls were not created.");

            controller.ConfigurePasswordsForSmokeTest("24681", "1357");
            Require(!controller.SubmitDrawerPassword("00000"), "Wrong drawer password was accepted.");
            Require(controller.SubmitDrawerPassword("24681"), "Correct drawer password was rejected.");
            Require(controller.DrawerOpened, "Drawer did not open.");

            controller.CollectFilm();
            Require(controller.FilmCollected, "Film was not collected.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.Film),
                "Film was not added to inventory.");

            roomUI.ShowMap();
            Require(roomUI.IsMapView, "Map view did not open.");
            Require(controller.TryPlaceFilmOnMap(), "Film could not be placed on the map.");
            Require(controller.FilmPlacedOnMap, "Film-on-map state was not saved.");
            Require(roomUI.IsFilmResultVisible, "Film result image was not shown.");
            Require(!InventoryManager.Instance.HasItem(InventoryItemType.Film),
                "Film remained in inventory after being placed on the map.");

            Require(!controller.SubmitDoorPassword("0000"), "Wrong door password was accepted.");
            Require(controller.SubmitDoorPassword("1357"), "Correct door password was rejected.");
            Require(controller.DoorUnlocked && controller.RoomCleared,
                "Room 4 did not clear after the correct door password.");

            Debug.Log("[Room4SmokeTest] PASS - Room 4 full state flow completed.");
            Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Exit(1);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Exit(int exitCode)
    {
        EditorApplication.update -= ValidateAfterStartup;
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;

        if (exitEditorWhenFinished)
            EditorApplication.Exit(exitCode);
        else
            EditorApplication.isPlaying = false;
    }
}
#endif
