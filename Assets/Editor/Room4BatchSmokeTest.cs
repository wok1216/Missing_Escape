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

            controller.ConfigurePasswordsForSmokeTest("4657", "1357");
            Require(!controller.SubmitDrawerPassword("0000"), "Wrong drawer password was accepted.");
            Require(controller.SubmitDrawerPassword("4657"), "Correct drawer password was rejected.");
            Require(controller.DrawerOpened, "Drawer did not open.");

            controller.CollectFilm();
            Require(controller.FilmCollected, "Film was not collected.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.Film),
                "Film was not added to inventory.");

            roomUI.ShowMap();
            Require(roomUI.IsMapView, "Map view did not open.");
            Require(!roomUI.CanDrawMapRoute, "Route drawing unlocked before film use.");
            roomUI.AppendMapRoutePoint(new Vector2(475f, 215f));
            Require(roomUI.MapRoutePointCount == 0, "Drawing before film use was accepted.");
            InventoryManager inventory = InventoryManager.Instance;
            inventory.OpenInventory();
            Canvas.ForceUpdateCanvases();
            Vector2 mapDropPoint = Vector2.zero;
            bool foundTarget = false;
            for (int y = 1; y < 10 && !foundTarget; y++)
                for (int x = 1; x < 10 && !foundTarget; x++)
                {
                    Vector2 candidate = new Vector2(Screen.width * x / 10f, Screen.height * y / 10f);
                    if (!roomUI.IsFilmDropTarget(candidate)) continue;
                    mapDropPoint = candidate;
                    foundTarget = true;
                }
            Require(foundTarget, "No map drop area remains accessible beside inventory.");
            Require(inventory.BeginItemDragFromSlot(inventory.ItemCount - 1, Vector2.zero), "Film drag did not start.");
            inventory.ReleaseItemDrag(new Vector2(-100f, -100f));
            Require(!controller.FilmPlacedOnMap && inventory.HasItem(InventoryItemType.Film),
                "Dropping outside the map consumed film.");
            Require(inventory.BeginItemDragFromSlot(inventory.ItemCount - 1, Vector2.zero), "Second film drag did not start.");
            inventory.ReleaseItemDrag(mapDropPoint);
            Require(controller.FilmPlacedOnMap, "Film-on-map state was not saved.");
            Require(roomUI.IsFilmResultVisible, "Film result image was not shown.");
            Require(!InventoryManager.Instance.HasItem(InventoryItemType.Film),
                "Film remained in inventory after being placed on the map.");

            Require(!roomUI.CanDrawMapRoute && controller.FilmOverlayVisible, "Film should initially be ON.");
            controller.ToggleMapFilm();
            Require(roomUI.CanDrawMapRoute && !roomUI.IsFilmResultVisible, "Film OFF did not enable drawing.");
            roomUI.AppendMapRoutePoint(new Vector2(475f, 215f));
            roomUI.AppendMapRoutePoint(new Vector2(835f, 225f));
            Require(roomUI.MapRoutePointCount == 2, "Building route was not recorded.");
            Room4MapRouteGraphic route = roomUI.GetComponentInChildren<Room4MapRouteGraphic>();
            Require(route != null && route.GetComponent<CanvasRenderer>() != null,
                "Route graphic is missing its CanvasRenderer.");
            Canvas.ForceUpdateCanvases();
            Mesh routeMesh = route.canvasRenderer.GetMesh();
            Require(routeMesh != null && routeMesh.vertexCount > 0, "Route points exist but no rendered mesh was produced.");
            Require(GameObject.Find("ClearMapRoute") != null, "Route clear button is hidden while film is OFF.");
            controller.ToggleMapFilm();
            roomUI.ClearMapRoute();
            roomUI.AppendMapRoutePoint(new Vector2(1160f, 195f));
            Require(roomUI.MapRoutePointCount == 2 && !roomUI.CanDrawMapRoute,
                "Film ON must preserve the route and reject edits.");
            controller.ToggleMapFilm();
            Require(roomUI.MapRoutePointCount == 2 && roomUI.CanDrawMapRoute, "Route did not survive film toggling.");
            roomUI.ClearMapRoute();
            Require(roomUI.MapRoutePointCount == 0 && !inventory.HasItem(InventoryItemType.Film),
                "Route clear must not restore film or leave route points.");

            Require(!controller.SubmitDoorPassword("0000"), "Wrong door password was accepted.");
            Require(controller.SubmitDoorPassword("1357"), "Correct door password was rejected.");
            Require(controller.DoorUnlocked && !controller.RoomCleared,
                "Unlocking the door must not clear the room before exit use.");
            controller.TryExitRoom();
            Require(controller.RoomCleared, "Room 4 did not clear after exit use.");
            RoomExitOverlay exitOverlay = UnityEngine.Object.FindFirstObjectByType<RoomExitOverlay>();
            Require(exitOverlay != null && exitOverlay.IsVisible,
                "Exit must show a continuation screen, not load the next room immediately.");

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
