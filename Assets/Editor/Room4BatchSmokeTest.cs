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

    private static void ValidateCrosswordRoundTrip(Room4ImageNavigationUI ui)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Type type = typeof(Room4ImageNavigationUI);
        Type viewType = type.GetNestedType("RoomView", System.Reflection.BindingFlags.NonPublic);
        var setView = type.GetMethod("SetView", flags);
        var goBack = type.GetMethod("GoBack", flags);
        var current = type.GetField("currentView", flags);
        setView.Invoke(ui, new object[] { Enum.Parse(viewType, "RightWall"), true });
        setView.Invoke(ui, new object[] { Enum.Parse(viewType, "NewspaperTwo"), true });
        bool activated = false;
        foreach (object hotspot in (System.Collections.IEnumerable)type.GetField("hotspots", flags).GetValue(ui))
        {
            Type hotspotType = hotspot.GetType();
            if (hotspotType.GetField("view").GetValue(hotspot).ToString() != "NewspaperTwo") continue;
            ((Action)hotspotType.GetField("action").GetValue(hotspot))();
            activated = true;
            break;
        }
        Require(activated && current.GetValue(ui).ToString() == "CrosswordCloseup", "Newspaper crossword target did not open its closeup.");
        var library = Resources.Load<Room4ImageLibrary>("Room4ImageLibrary");
        var image = (UnityEngine.UI.Image)type.GetField("sceneImage", flags).GetValue(ui);
        Require(library.crosswordCloseup != null && image.sprite == library.crosswordCloseup, "Closeup artwork is missing or wrong.");
        Require(ui.ProcessInspectionOutsideClick(new Vector2(-10000f, -10000f)), "Outside crossword did not dismiss.");
        Require(current.GetValue(ui).ToString() == "NewspaperTwo" && image.sprite == library.newspaperTwo, "Back skipped the newspaper.");
        Require(ui.ProcessInspectionOutsideClick(new Vector2(-10000f, -10000f)), "Outside newspaper did not dismiss.");
        Require(current.GetValue(ui).ToString() == "RightWall", "Second dismissal did not return to the wall.");
        foreach (string name in new[] { "NewspaperOne", "NewspaperTwo", "MemoOne", "MemoTwo" })
        {
            type.GetMethod("SetView", flags).Invoke(ui, new object[] { Enum.Parse(current.FieldType, name), true });
            Canvas.ForceUpdateCanvases();
            Require(!ui.ProcessInspectionOutsideClick(RectTransformUtility.WorldToScreenPoint(null, image.rectTransform.position)),
                "Inside-paper click dismissed " + name);
            Require(ui.ProcessInspectionOutsideClick(new Vector2(-10000f, -10000f)) && current.GetValue(ui).ToString() == "RightWall",
                "Outside-paper click did not return to wall: " + name);
        }
        goBack.Invoke(ui, null);
    }

    private static void ValidateAutomaticWrongCodes(Room4ImageNavigationUI ui)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var type = typeof(Room4ImageNavigationUI);
        var viewType = type.GetNestedType("RoomView", System.Reflection.BindingFlags.NonPublic);
        foreach (string view in new[] { "DrawerKeypad", "DoorKeypad" })
        {
            type.GetMethod("SetView", flags).Invoke(ui, new object[] { Enum.Parse(viewType, view), true });
            var add = type.GetMethod("AddPasswordDigit", flags);
            for (int i = 0; i < 3; i++) add.Invoke(ui, new object[] { "0" });
            Require((string)type.GetField("enteredPassword", flags).GetValue(ui) == "000", "Submitted before four digits.");
            add.Invoke(ui, new object[] { "0" });
            Require((string)type.GetField("enteredPassword", flags).GetValue(ui) == string.Empty,
                "Fourth wrong digit must auto-submit and reset without confirm.");
            type.GetMethod("GoBack", flags).Invoke(ui, null);
        }
    }

    private static void ValidateAfterStartup()
    {
        updateCount++;
        if (updateCount < 5 || SceneEntryInputGuard.IsBlocked)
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
            ValidateCrosswordRoundTrip(roomUI);

            controller.ConfigurePasswordsForSmokeTest("4657", "1357");
            ValidateAutomaticWrongCodes(roomUI);
            Require(!controller.SubmitDrawerPassword("0000"), "Wrong drawer password was accepted.");
            Require(controller.SubmitDrawerPassword("4657"), "Correct drawer password was rejected.");
            Require(controller.DrawerOpened, "Drawer did not open.");

            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var uiType = typeof(Room4ImageNavigationUI);
            var viewType = uiType.GetNestedType("RoomView", System.Reflection.BindingFlags.NonPublic);
            uiType.GetMethod("SetView", flags).Invoke(roomUI, new object[] { Enum.Parse(viewType, "RightWall"), true });
            var filmImage = (UnityEngine.UI.Image)uiType.GetField("sceneImage", flags).GetValue(roomUI);
            Require(filmImage.sprite == Resources.Load<Room4ImageLibrary>("Room4ImageLibrary").drawerWithFilm,
                "Open drawer must use the new film-containing artwork.");
            Require(!((UnityEngine.UI.Image)uiType.GetField("filmObject", flags).GetValue(roomUI)).gameObject.activeSelf,
                "Film artwork must not be duplicated by an extra film icon.");
            roomUI.OpenFilmChoice();
            Require(!((FieldChoiceModal)uiType.GetField("filmModal", flags).GetValue(roomUI)).IsOpen,
                "Film pickup must not open a choice modal.");
            Require(!((GameObject)uiType.GetField("messageBar", flags).GetValue(roomUI)).activeSelf &&
                    !((GameObject)uiType.GetField("hintBackgroundObject", flags).GetValue(roomUI)).activeSelf,
                "ROOM4 guidance must remain hidden.");
            foreach (Transform child in roomUI.GetComponentsInChildren<Transform>(true))
                Require(child.name != "DrawerDelete" && child.name != "DrawerSubmit", "Manual drawer controls remain.");
            Require(controller.FilmCollected, "Film was not collected directly.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.Film),
                "Film was not added to inventory.");

            controller.ToggleDrawer();
            Require(!controller.DrawerOpened && controller.FilmCollected, "Empty drawer could not close.");
            controller.ToggleDrawer();
            Require(controller.DrawerOpened && controller.FilmCollected, "Empty drawer did not reopen without respawning film.");
            roomUI.ShowMap();
            Require(roomUI.IsMapView && roomUI.CanDrawMapRoute && roomUI.MapRoutePointCount == 3,
                "First map visit must show an editable example before film use.");
            roomUI.ClearMapRoute();
            uiType.GetMethod("GoBack", flags).Invoke(roomUI, null);
            roomUI.ShowMap();
            Require(roomUI.MapRoutePointCount == 0, "Cleared example returned on map revisit.");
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
            Require(!((GameObject)uiType.GetField("mapClueRoot", flags).GetValue(roomUI)).activeSelf,
                "Y6/Z8 answer text must remain hidden while film artwork is visible.");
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
            uiType.GetMethod("SetView", flags).Invoke(roomUI, new object[] { Enum.Parse(viewType, "DoorKeypad"), true });
            foreach (string digit in new[] { "1", "3", "5", "7" })
                uiType.GetMethod("AddPasswordDigit", flags).Invoke(roomUI, new object[] { digit });
            Require(controller.DoorUnlocked && !controller.RoomCleared,
                "Automatic fourth-digit unlock must wait before completion.");
            roomUI.StartCoroutine(ValidateDelayedCompletion(controller));
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Exit(1);
        }
    }

    private static System.Collections.IEnumerator ValidateDelayedCompletion(Room4GameController controller)
    {
        yield return new WaitForSecondsRealtime(InteractionTimingSettings.Current.UnlockDelay + .2f);
        try
        {
            Require(controller.RoomCleared, "Door unlock did not automatically show completion after feedback.");
            var overlay = UnityEngine.Object.FindFirstObjectByType<RoomExitOverlay>();
            Require(overlay != null && overlay.IsVisible && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Room4",
                "Completion screen must wait for the explicit ROOM5 button, not load automatically.");
            Debug.Log("[Room4SmokeTest] PASS - interactions, route and delayed completion.");
            Exit(0);
        }
        catch (Exception exception) { Debug.LogException(exception); Exit(1); }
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
