#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Room3ViewBootstrapBatchTest
{
    [MenuItem("Tools/Room 3/Run View Bootstrap Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            RunAssertionsOnly();
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    public static void RunAssertionsOnly()
    {
        CleanupTransientObjects();
        Room3ImageLibrary library = Room3ImageLibraryBuilder.Rebuild();
        VerifyLibrary(library);

        EditorSceneManager.OpenScene("Assets/Scenes/Room3.unity");
        SceneManager.SetActiveScene(SceneManager.GetSceneByName("Room3"));
        Room3Bootstrap.EnsureForActiveScene();

        Room3Bootstrap bootstrap = UnityEngine.Object.FindFirstObjectByType<Room3Bootstrap>();
        Room3View view = UnityEngine.Object.FindFirstObjectByType<Room3View>();
        Require(bootstrap != null && view != null, "ROOM3 bootstrap did not create a View.");
        Require(UnityEngine.Object.FindObjectsByType<Room3Bootstrap>(FindObjectsSortMode.None).Length == 1, "ROOM3 has duplicate Bootstrap objects.");
        Require(UnityEngine.Object.FindObjectsByType<Room3View>(FindObjectsSortMode.None).Length == 1, "ROOM3 has duplicate View objects.");
        Require(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length == 1, "ROOM3 should have exactly one camera.");
        EventSystem[] eventSystems = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None);
        Require(eventSystems.Length == 1 && eventSystems[0].GetComponent<InputSystemUIInputModule>() != null,
            "ROOM3 player-facing buttons had no single Input System EventSystem.");

        Require(view.CurrentSurface == Room3ViewSurface.Overview && view.HistoryDepth == 0,
            "ROOM3 did not start at Overview with empty history.");
        Require(view.CurrentBackgroundSprite == library.overview && !view.IsBackgroundPlaceholderVisible,
            "ROOM3 Overview did not use the bound Overview Sprite.");

        ExerciseActualNavigationButtons(view, library);
        VerifyRoom3NavigationHotspotRepairs(view);
        VerifyRepeatedInitializationIsIdempotent(bootstrap, view, library);
        VerifyNullArtPlaceholderShell();
        VerifyModalBlocksRaycasts(view);
        VerifyDragReleaseRefusesWithoutNavigationOrRulesMutation(view, bootstrap.Controller);
        VerifyStandaloneSeed();

        Require(UnityEngine.Object.FindFirstObjectByType<Room1ImageNavigationUI>() == null,
            "ROOM3 incorrectly created ROOM1's magnifier View.");
        Require(UnityEngine.Object.FindFirstObjectByType<Room2View>() == null,
            "ROOM3 incorrectly created ROOM2's View.");
        Debug.Log("[Room3ViewBootstrapBatchTest] PASS - ROOM3 image library, bootstrap, navigation shell, and placeholders verified.");
    }

    private static void VerifyLibrary(Room3ImageLibrary library)
    {
        Require(library != null, "ROOM3 image library was not created.");
        Require(library.HasSuppliedBaseSurfaces, "ROOM3 base surface art was not bound.");
        Require(library.HasSuppliedBlankControls, "ROOM3 blank controls were not bound.");
        Require(library.letterBoardA != null && library.letterBoardAL != null && library.letterBoardALB != null &&
                library.letterBoardALBU != null && library.letterBoardALBUM != null,
            "ROOM3 LetterBoard progression art was not bound.");
        Require(library.coffeeTableBoardAL != null && library.coffeeTableBoardALB != null &&
                library.coffeeTableBoardALBU != null && library.coffeeTableBoardALBUM != null,
            "ROOM3 coffee-table board progression overlays were not bound.");
        Require(library.cabinetOpen != null && library.drawerOpen != null &&
                library.drawerCloseupWithNotice != null && library.drawerCloseupEmpty != null &&
                library.activityAlbumEmpty != null && library.activityAlbumPhotoPlaced != null &&
                library.combinedOldPhotoItem != null,
            "ROOM3 state/control/item assets were not bound.");
        Require(library.tissueRawWhiteBackgroundReference != null && library.InventorySpriteFor(InventoryItemType.CleanTissue) == library.tissueRawWhiteBackgroundReference,
            "ROOM3 tissue-box sprite was not mapped into live item presentation.");
        Require(library.cleanMirror != null, "ROOM3 cleaned-mirror face art was not bound.");
        Require(library.studentInterviewNotice != null &&
                library.InventorySpriteFor(InventoryItemType.StudentInterviewNotice) == library.studentInterviewNotice,
            "ROOM3 interview-notice detail/inventory art was not bound.");
        Require(library.openExit == null,
            "ROOM3 remaining exit-art hook should stay a null placeholder.");

        Sprite[] forbidden =
        {
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Room3/Reference/PrefilledControls/room3_cabinet_letter_lock_abcde_reference.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Room3/Reference/PrefilledControls/room3_calendar_zeroes_reference.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Room3/Reference/PrefilledControls/room3_direction_lock_five_arrows_reference.png")
        };
        foreach (FieldInfo field in typeof(Room3ImageLibrary).GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            if (field.FieldType != typeof(Sprite))
                continue;
            Sprite value = (Sprite)field.GetValue(library);
            foreach (Sprite forbiddenSprite in forbidden)
                Require(value == null || forbiddenSprite == null || value != forbiddenSprite,
                    "ROOM3 exposed Reference/PrefilledControls as live state: " + field.Name);
        }
    }

    private static void ExerciseActualNavigationButtons(Room3View view, Room3ImageLibrary library)
    {
        VerifyRoute(view, library, "GoLeftWall", Room3ViewSurface.LeftWall,
            library.leftWallWithoutInteractables != null ? library.leftWallWithoutInteractables : library.leftWall);
        VerifyRoute(view, library, "GoCenterWall", Room3ViewSurface.CenterWall, library.centerWall);
        VerifyRoute(view, library, "GoRightWall", Room3ViewSurface.RightWall, library.rightWall);
        VerifyRoute(view, library, "GoCoffeeTable", Room3ViewSurface.CoffeeTable, library.coffeeTable);
    }

    private static void VerifyRoute(Room3View view, Room3ImageLibrary library, string hotspotId, Room3ViewSurface expectedSurface, Sprite expectedSprite)
    {
        Require(view.CurrentSurface == Room3ViewSurface.Overview, "Navigation route did not start from Overview.");
        Button button = view.GetHotspotButton(hotspotId);
        Require(button != null && button.gameObject.activeInHierarchy, "Missing active hotspot button: " + hotspotId);
        button.onClick.Invoke();
        Require(view.CurrentSurface == expectedSurface && view.HistoryDepth == 1,
            "Hotspot callback did not navigate to " + expectedSurface);
        Require(view.CurrentBackgroundSprite == expectedSprite, "Background did not switch for " + expectedSurface);
        Require(string.IsNullOrEmpty(view.ContextHintText), "Persistent context sentence remained on " + expectedSurface + ".");
        Button back = view.GetBackButton();
        Require(back != null && back.gameObject.activeInHierarchy, "Back button was not active after detail navigation.");
        back.onClick.Invoke();
        Require(view.CurrentSurface == Room3ViewSurface.Overview && view.HistoryDepth == 0,
            "Back callback did not restore Overview/history.");
        Require(view.CurrentBackgroundSprite == library.overview, "Back did not restore Overview Sprite.");
    }

    private static void VerifyRoom3NavigationHotspotRepairs(Room3View view)
    {
        string[] removedReturnIds =
        {
            "LeftToOverview", "CenterToOverview", "RightToOverview", "CoffeeToOverview",
            "LetterBoardToCenter", "CabinetLockToCenter", "ActivityAlbumToCenter",
            "DirectionLockToRight", "InterviewNoticeToRight", "MirrorToLeft",
            "CalendarToRight", "ExitDoorToOverview"
        };

        VerifyNoRemovedReturnHotspots(view, removedReturnIds);
        Require(view.ActivateHotspot("GoCenterWall"), "Could not navigate to CenterWall for repaired hotspots.");
        VerifyNoRemovedReturnHotspots(view, removedReturnIds);
        RequireRectClose(PixelRect(view.GetHotspotRect("GoMirror")), new Rect(920f, 270f, 320f, 370f), "GoMirror CenterWall geometry");
        RequireRectClose(PixelRect(view.GetHotspotRect("GoCabinetLock")), new Rect(195f, 240f, 410f, 680f), "GoCabinetLock CenterWall geometry");
        Require(!ContainsHotspot(view.ActiveHotspotIds, "GoLetterBoard"), "GoLetterBoard remained active on CenterWall instead of CoffeeTable.");
        Require(view.ActivateHotspot("GoMirror") && view.CurrentSurface == Room3ViewSurface.Mirror && view.HistoryDepth == 2,
            "CenterWall mirror hotspot did not navigate with history.");
        VerifyNoRemovedReturnHotspots(view, removedReturnIds);
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.CenterWall && view.HistoryDepth == 1,
            "Back button did not restore CenterWall from Mirror.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.Overview && view.HistoryDepth == 0,
            "Back button did not restore Overview after repaired mirror path.");

        Require(view.ActivateHotspot("GoCoffeeTable"), "Could not navigate to CoffeeTable for repaired hotspots.");
        RequireRectClose(PixelRect(view.GetHotspotRect("LetterBoardDropTarget")), new Rect(436f, 256f, 664f, 512f), "LetterBoardDropTarget CoffeeTable geometry");
        RequireRectClose(PixelRect(view.GetHotspotRect("TissueHotspot")), new Rect(230f, 285f, 190f, 290f), "TissueHotspot CoffeeTable geometry");
        Require(!ContainsHotspot(view.ActiveHotspotIds, "GoLetterBoard") && view.CurrentSurface == Room3ViewSurface.CoffeeTable && view.HistoryDepth == 1,
            "CoffeeTable retained obsolete LetterBoard navigation instead of the stable puzzle surface.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.Overview && view.HistoryDepth == 0,
            "Back button did not restore Overview after the coffee-table puzzle surface.");
    }

    private static void VerifyNoRemovedReturnHotspots(Room3View view, IEnumerable<string> removedIds)
    {
        foreach (string id in removedIds)
            Require(view.GetHotspotButton(id) == null, "Removed transparent return hotspot is still registered: " + id);
    }

    private static bool ContainsHotspot(IEnumerable<string> ids, string expected)
    {
        foreach (string id in ids)
            if (id == expected)
                return true;
        return false;
    }

    private static void VerifyRepeatedInitializationIsIdempotent(Room3Bootstrap bootstrap, Room3View view, Room3ImageLibrary library)
    {
        int canvasCountBefore = CountNamed("Room3Canvas");
        Room3Bootstrap repeated = Room3Bootstrap.EnsureForActiveScene();
        Require(ReferenceEquals(repeated, bootstrap), "Repeated bootstrap ensure replaced the existing Bootstrap.");
        Require(UnityEngine.Object.FindObjectsByType<Room3View>(FindObjectsSortMode.None).Length == 1,
            "Repeated bootstrap ensure created another View component.");
        Require(CountNamed("Room3Canvas") == canvasCountBefore, "Repeated bootstrap ensure created another Room3Canvas.");
        Require(view.CurrentSurface == Room3ViewSurface.Overview && view.HistoryDepth == 0 &&
                view.CurrentBackgroundSprite == library.overview,
            "Repeated bootstrap ensure changed the stable Overview shell.");
    }

    private static void VerifyNullArtPlaceholderShell()
    {
        GameObject go = new GameObject("Room3NullArtViewTest");
        FakeInventoryAccess fakeInventory = new FakeInventoryAccess();
        Room3GameController controller = new Room3GameController(fakeInventory);
        Room3View view = go.AddComponent<Room3View>();
        view.Initialize(controller, null, null);
        Require(view.IsInitialized && view.CurrentSurface == Room3ViewSurface.Overview,
            "Null-library View did not initialize at Overview.");
        Require(view.CurrentBackgroundSprite == null && view.IsBackgroundPlaceholderVisible,
            "Null-library View did not render the dark placeholder.");
        Require(view.RequestNavigate(Room3ViewSurface.LeftWall) && view.IsBackgroundPlaceholderVisible,
            "Null-library View could not navigate while using placeholders.");
        UnityEngine.Object.DestroyImmediate(go);
    }

    private static void VerifyModalBlocksRaycasts(Room3View view)
    {
        view.OpenTestModal();
        Require(view.IsFieldModalOpen && view.FieldModalBlocksRaycasts, "FieldChoiceModal did not block raycasts when open.");
        Require(view.GetHotspotButton("GoLeftWall") == null || !view.GetHotspotButton("GoLeftWall").gameObject.activeInHierarchy,
            "Modal did not suppress room hotspots.");
        view.CloseFieldModal();
        Require(!view.IsFieldModalOpen, "FieldChoiceModal did not close.");
    }

    private static void VerifyDragReleaseRefusesWithoutNavigationOrRulesMutation(Room3View view, Room3GameController controller)
    {
        Room3ViewSurface surfaceBefore = view.CurrentSurface;
        bool boardCompleteBefore = controller.Rules.IsBoardComplete;
        bool cabinetBefore = controller.Rules.IsCabinetUnlocked;
        bool drawerBefore = controller.Rules.IsDrawerUnlocked;
        bool exitBefore = controller.Rules.IsExitOpen;
        ItemUseResult result = view.HandleInventoryReleaseForTesting(InventoryItemType.Phone, new Vector2(20f, 20f));
        Require(result == ItemUseResult.WrongItem, "ROOM3 shell drag release did not report neutral WrongItem.");
        Require(!view.HasAnyHighlightVisible, "ROOM3 shell drag release did not clear highlights.");
        Require(view.MessageText == "그 물건으로는 맞지 않는다.", "ROOM3 shell drag release did not show neutral refusal text.");
        Require(view.CurrentSurface == surfaceBefore, "ROOM3 shell drag release navigated behind inventory.");
        Require(controller.Rules.IsBoardComplete == boardCompleteBefore && controller.Rules.IsCabinetUnlocked == cabinetBefore &&
                controller.Rules.IsDrawerUnlocked == drawerBefore && controller.Rules.IsExitOpen == exitBefore,
            "ROOM3 shell drag release mutated Rules.");
    }

    private static void VerifyStandaloneSeed()
    {
        FakeInventoryAccess empty = new FakeInventoryAccess();
        Room3Bootstrap.SeedRoom2CarryoverForStandaloneStart(empty, Resources.Load<Room1ImageLibrary>("Room1ImageLibrary"));
        Require(empty.HasItem(InventoryItemType.Phone) && empty.HasItem(InventoryItemType.Newspaper) &&
                empty.HasItem(InventoryItemType.PhotoFragment) && empty.HasItem(InventoryItemType.RightOldPhotoFragment),
            "ROOM3 standalone seed did not include actual continuity items and left/right old-photo pieces.");
        Require(!empty.HasItem(InventoryItemType.USB) && !empty.HasItem(InventoryItemType.CombinedOldPhoto) &&
                !empty.HasItem(InventoryItemType.Room3LetterL) && !empty.HasItem(InventoryItemType.CleanTissue) &&
                !empty.HasItem(InventoryItemType.StudentInterviewNotice),
            "ROOM3 standalone seed fabricated USB, combined photo, or ROOM3 puzzle items.");

        FakeInventoryAccess nonEmpty = new FakeInventoryAccess();
        nonEmpty.AddItemOnce(InventoryItemType.Phone, null);
        Room3Bootstrap.SeedRoom2CarryoverForStandaloneStart(nonEmpty, Resources.Load<Room1ImageLibrary>("Room1ImageLibrary"));
        Require(nonEmpty.Count == 1 && nonEmpty.HasItem(InventoryItemType.Phone),
            "ROOM3 standalone seed silently filled a non-empty inventory.");
    }

    private static Rect PixelRect(RectTransform rect)
    {
        if (rect == null)
            return Rect.zero;
        return new Rect(rect.anchorMin.x * 1536f, (1f - rect.anchorMax.y) * 1024f,
            (rect.anchorMax.x - rect.anchorMin.x) * 1536f, (rect.anchorMax.y - rect.anchorMin.y) * 1024f);
    }

    private static void RequireRectClose(Rect actual, Rect expected, string label)
    {
        Require(Mathf.Abs(actual.x - expected.x) <= .5f && Mathf.Abs(actual.y - expected.y) <= .5f &&
                Mathf.Abs(actual.width - expected.width) <= .5f && Mathf.Abs(actual.height - expected.height) <= .5f,
            label + " expected " + expected + " but was " + actual + ".");
    }

    private static int CountNamed(string name)
    {
        int count = 0;
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go.name == name && go.hideFlags == HideFlags.None)
                count++;
        return count;
    }

    private static void CleanupTransientObjects()
    {
        foreach (Room3View view in UnityEngine.Object.FindObjectsByType<Room3View>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(view.gameObject);
        foreach (EventSystem eventSystem in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(eventSystem.gameObject);
    }

    private sealed class FakeInventoryAccess : IInventoryAccess
    {
        private readonly HashSet<InventoryItemType> items = new HashSet<InventoryItemType>();
        public int Count => items.Count;
        public bool HasItem(InventoryItemType type) => items.Contains(type);
        public bool AddItemOnce(InventoryItemType type, Sprite sprite) => items.Add(type);
        public bool TryRemoveItem(InventoryItemType type) => items.Remove(type);
        public bool TryReplacePair(InventoryItemType first, InventoryItemType second, InventoryItemType replacement, Sprite replacementSprite) => false;
        public bool TrySelectItem(InventoryItemType type) => HasItem(type);
        public bool TryGetSelectedItem(out InventoryItemType type)
        {
            type = default(InventoryItemType);
            return false;
        }
        public void ClearSelection() { }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
