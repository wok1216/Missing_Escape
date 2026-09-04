#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class Room3LetterBoardBatchTest
{
    [MenuItem("Tools/Room 3/Run Letter Board Test")]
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
        EnsureEventSystem();
        VerifySourcesModalAcquisitionAndNullPlaceholders();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyLetterGeometryAndSameSurfaceFlow();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyBoardNavigationDragAndNoLossPath();
        Debug.Log("[Room3LetterBoardBatchTest] PASS - ROOM3 letter sources, modal acquisition, LetterBoard navigation, and strict inventory drag/drop verified.");
    }

    private static void VerifySourcesModalAcquisitionAndNullPlaceholders()
    {
        GameObject viewRoot = new GameObject("Room3LetterSources_View");
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, null, null);

        Require(view.RequestNavigate(Room3ViewSurface.LeftWall), "Could not navigate to LeftWall with null art.");
        Require(view.IsSourceLayerVisible(Room3LetterSource.PictureFrame) && view.IsSourceLayerVisible(Room3LetterSource.SofaCushion),
            "LeftWall did not keep independent object-local source placeholders playable under null art.");
        Require(!view.IsLetterLayerVisible(Room3BoardLetter.L) && !view.IsLetterLayerVisible(Room3BoardLetter.U),
            "Letters were visible before source actions.");

        Require(view.ActivateHotspot("PictureFrameSource"), "Picture frame source hotspot did not open modal.");
        Require(view.IsFieldModalOpen && view.FieldModalBlocksRaycasts, "Source modal did not block raycasts.");
        Require(view.VisibleFieldModalActionCount == 3 && view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "움직인다" && view.GetFieldModalActionLabel(2) == "취소",
            "Picture frame source modal labels were not exact.");
        Require(!view.ActivateHotspot("SofaCushionSource"), "Modal allowed unrelated source hotspot behind it.");
        view.InvokeFieldModalAction(0);
        Require(!controller.Rules.IsSourceOpened(Room3LetterSource.PictureFrame) && !view.IsLetterLayerVisible(Room3BoardLetter.L) && !inventory.HasItem(InventoryItemType.Room3LetterL),
            "Inspect-only mutated source, revealed a letter, or acquired an item.");

        Require(view.ActivateHotspot("PictureFrameSource"), "Picture frame source modal did not reopen.");
        view.InvokeFieldModalAction(2);
        Require(!controller.Rules.IsSourceOpened(Room3LetterSource.PictureFrame) && !view.IsLetterLayerVisible(Room3BoardLetter.L),
            "Cancel mutated picture frame source state.");

        ExerciseSource(view, controller, inventory, "CoffeeToOverview", Room3ViewSurface.CoffeeTable, "MagazineSource", "LetterMHotspot",
            Room3LetterSource.CoffeeTableMagazine, Room3BoardLetter.M, InventoryItemType.Room3LetterM, "움직인다");
        ExerciseSource(view, controller, inventory, "RightToOverview", Room3ViewSurface.RightWall, "TvCabinetSource", "LetterBHotspot",
            Room3LetterSource.TvCabinetCompartment, Room3BoardLetter.B, InventoryItemType.Room3LetterB, "연다");
        ExerciseSource(view, controller, inventory, "LeftToOverview", Room3ViewSurface.LeftWall, "SofaCushionSource", "LetterUHotspot",
            Room3LetterSource.SofaCushion, Room3BoardLetter.U, InventoryItemType.Room3LetterU, "움직인다");
        ExerciseSource(view, controller, inventory, "LeftToOverview", Room3ViewSurface.LeftWall, "PictureFrameSource", "LetterLHotspot",
            Room3LetterSource.PictureFrame, Room3BoardLetter.L, InventoryItemType.Room3LetterL, "움직인다");

        Require(controller.Rules.IsSourceOpened(Room3LetterSource.PictureFrame) && controller.Rules.IsSourceOpened(Room3LetterSource.SofaCushion) &&
                controller.Rules.IsSourceOpened(Room3LetterSource.TvCabinetCompartment) && controller.Rules.IsSourceOpened(Room3LetterSource.CoffeeTableMagazine),
            "Source opened/moved states did not persist independently after acquisition.");
        Require(inventory.HasItem(InventoryItemType.Room3LetterL) && inventory.HasItem(InventoryItemType.Room3LetterB) &&
                inventory.HasItem(InventoryItemType.Room3LetterU) && inventory.HasItem(InventoryItemType.Room3LetterM),
            "Explicit letter acquisition did not add each distinct letter once.");

        GameObject revisitRoot = new GameObject("Room3LetterSources_RevisitView");
        Room3View revisit = revisitRoot.AddComponent<Room3View>();
        revisit.Initialize(controller, null, null);
        Require(revisit.RequestNavigate(Room3ViewSurface.LeftWall), "Could not revisit left wall.");
        RequireRectClose(revisit.GetSourceLayerPixelRect(Room3LetterSource.SofaCushion), new Rect(752f, 550f, 204f, 183f), "Stable revisited cushion pose");
        Require(Mathf.Abs(revisit.GetSourceLayerRotationZ(Room3LetterSource.SofaCushion) - 352f) <= .5f,
            "Stable revisited cushion rotation did not preserve -8 degrees.");
        ReturnToOverview(revisit);
        Require(revisit.RequestNavigate(Room3ViewSurface.CoffeeTable), "Could not revisit coffee table.");
        RequireRectClose(revisit.GetSourceLayerPixelRect(Room3LetterSource.CoffeeTableMagazine), new Rect(1014f, 434f, 258f, 305f), "Stable revisited magazine pose");
        Require(Mathf.Abs(revisit.GetSourceLayerRotationZ(Room3LetterSource.CoffeeTableMagazine) - 8f) <= .5f,
            "Stable revisited magazine rotation did not preserve 8 degrees.");
        UnityEngine.Object.DestroyImmediate(revisitRoot);

        UnityEngine.Object.DestroyImmediate(viewRoot);
    }

    private static void ExerciseSource(Room3View view, Room3GameController controller, FakeInventory inventory,
        string backHotspot, Room3ViewSurface surface, string sourceHotspot, string letterHotspot,
        Room3LetterSource source, Room3BoardLetter letter, InventoryItemType item, string actionLabel)
    {
        if (view.CurrentSurface != surface)
        {
            while (view.CurrentSurface != Room3ViewSurface.Overview && view.HistoryDepth > 0)
                view.NavigateBack();
            Require(view.RequestNavigate(surface), "Could not navigate to " + surface + ".");
        }

        Room3ViewSurface sourceSurfaceBefore = view.CurrentSurface;
        int sourceHistoryBefore = view.HistoryDepth;
        Require(view.ActivateHotspot(sourceHotspot), "Source hotspot did not open modal: " + sourceHotspot);
        Require(view.CurrentSurface == sourceSurfaceBefore && view.HistoryDepth == sourceHistoryBefore,
            "Source click navigated or changed history for " + sourceHotspot + ".");
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == actionLabel && view.GetFieldModalActionLabel(2) == "취소",
            "Source modal labels were wrong for " + sourceHotspot);
        view.InvokeFieldModalAction(1);
        Require(view.CurrentSurface == sourceSurfaceBefore && view.HistoryDepth == sourceHistoryBefore,
            "Source action navigated or changed history for " + sourceHotspot + ".");
        Require(controller.Rules.IsSourceOpened(source) && controller.Rules.IsLetterRevealed(letter),
            "Source action did not persist source and reveal mapped letter " + letter + ".");
        Require(view.IsLetterLayerVisible(letter), "Revealed letter layer was not visible for " + letter + ".");
        Require(!inventory.HasItem(item), "Source action auto-acquired letter " + letter + ".");

        Require(view.ActivateHotspot(sourceHotspot), "Opened source modal did not reopen as inspect/cancel only: " + sourceHotspot);
        Require(view.VisibleFieldModalActionCount == 2 && view.IsFieldModalActionVisible(0) && view.IsFieldModalActionVisible(1) && !view.IsFieldModalActionVisible(2) &&
                view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "취소" && view.GetFieldModalActionLabel(2) == string.Empty,
            "Opened source modal left a one-shot action or blank clickable button for " + sourceHotspot + ".");
        view.InvokeFieldModalAction(2);
        Require(view.IsFieldModalOpen && controller.Rules.IsSourceOpened(source), "Hidden source action/cancel control was still actionable for " + sourceHotspot + ".");
        view.InvokeFieldModalAction(1);
        Require(!view.IsFieldModalOpen && view.CurrentSurface == sourceSurfaceBefore && view.HistoryDepth == sourceHistoryBefore,
            "Two-action opened source cancel changed surface/history for " + sourceHotspot + ".");

        Room3ViewSurface letterSurfaceBefore = view.CurrentSurface;
        int letterHistoryBefore = view.HistoryDepth;
        Require(view.ActivateHotspot(letterHotspot), "Letter hotspot did not open acquisition modal: " + letterHotspot);
        Require(view.CurrentSurface == letterSurfaceBefore && view.HistoryDepth == letterHistoryBefore,
            "Letter click navigated or changed history for " + letter + ".");
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "획득한다" && view.GetFieldModalActionLabel(2) == "취소",
            "Letter modal labels were wrong for " + letter + ".");
        view.InvokeFieldModalAction(0);
        Require(!controller.Rules.WasLetterAcquired(letter) && !inventory.HasItem(item) && view.IsLetterLayerVisible(letter),
            "Letter inspect-only acquired or hid letter " + letter + ".");
        Require(view.ActivateHotspot(letterHotspot), "Letter hotspot did not reopen after inspect-only: " + letter + ".");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.WasLetterAcquired(letter) && inventory.HasItem(item), "Letter acquisition failed for " + letter + ".");
        Require(!view.IsLetterLayerVisible(letter), "Acquired letter content layer remained visible for " + letter + ".");
        if (source == Room3LetterSource.PictureFrame)
        {
            Require(view.IsSourceLayerVisible(source), "Opened picture frame did not remain visible.");
            Require(Mathf.Abs(view.GetSourceLayerTargetRotationZ(source) - 12f) <= .5f,
                "Opened picture frame target angle was not approximately 12 degrees.");
            Require(controller.Rules.IsSourceOpened(source) && controller.Rules.IsLetterRevealed(letter),
                "Picture frame presentation check changed Rules authority.");
        }
        else if (source == Room3LetterSource.SofaCushion)
        {
            Require(view.IsSourceLayerVisible(source), "Opened cushion was hidden instead of moved.");
            RequireRectClose(view.GetSourceLayerTargetPixelRect(source), new Rect(752f, 550f, 204f, 183f), "Opened cushion target pose");
            Require(Mathf.Abs(view.GetSourceLayerTargetRotationZ(source) - (-8f)) <= .5f,
                "Opened cushion target angle was not approximately -8 degrees.");
        }
        else if (source == Room3LetterSource.CoffeeTableMagazine)
        {
            Require(view.IsSourceLayerVisible(source), "Opened magazine was hidden instead of moved.");
            RequireRectClose(view.GetSourceLayerTargetPixelRect(source), new Rect(1014f, 434f, 258f, 305f), "Opened magazine target pose");
            Require(Mathf.Abs(view.GetSourceLayerTargetRotationZ(source) - 8f) <= .5f,
                "Opened magazine target angle was not approximately 8 degrees.");
        }
        else
        {
            Require(controller.Rules.IsSourceOpened(source),
                "Acquisition changed source-open Rules authority for " + source + ".");
        }
    }

    private static void VerifyLetterGeometryAndSameSurfaceFlow()
    {
        GameObject viewRoot = new GameObject("Room3LetterGeometry_View");
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, null, null);

        VerifyGeometryPair(view, Room3ViewSurface.LeftWall, "PictureFrameSource", new Rect(585f, 85f, 366f, 297f),
            Room3LetterSource.PictureFrame, new Rect(605f, 105f, 326f, 257f));
        VerifyGeometryPair(view, Room3ViewSurface.LeftWall, "SofaCushionSource", new Rect(882f, 530f, 244f, 223f),
            Room3LetterSource.SofaCushion, new Rect(902f, 550f, 204f, 183f));
        VerifyGeometryPair(view, Room3ViewSurface.RightWall, "TvCabinetSource", new Rect(410f, 648f, 225f, 230f),
            Room3LetterSource.TvCabinetCompartment, new Rect(430f, 668f, 185f, 190f));
        VerifyGeometryPair(view, Room3ViewSurface.CoffeeTable, "MagazineSource", new Rect(994f, 244f, 298f, 345f),
            Room3LetterSource.CoffeeTableMagazine, new Rect(1014f, 264f, 258f, 305f));
        NavigateDirect(view, Room3ViewSurface.CoffeeTable);
        RequireRectClose(PixelRect(view.GetHotspotRect("GoLetterBoard")), new Rect(455f, 300f, 520f, 430f), "GoLetterBoard hotspot geometry");

        OpenAndVerifyLetterGeometry(view, controller, Room3ViewSurface.LeftWall, "PictureFrameSource", "LetterLHotspot",
            Room3LetterSource.PictureFrame, Room3BoardLetter.L, new Rect(780f, 175f, 150f, 165f), new Rect(800f, 195f, 110f, 125f));
        OpenAndVerifyLetterGeometry(view, controller, Room3ViewSurface.RightWall, "TvCabinetSource", "LetterBHotspot",
            Room3LetterSource.TvCabinetCompartment, Room3BoardLetter.B, new Rect(440f, 705f, 152f, 145f), new Rect(460f, 725f, 112f, 105f));
        OpenAndVerifyLetterGeometry(view, controller, Room3ViewSurface.LeftWall, "SofaCushionSource", "LetterUHotspot",
            Room3LetterSource.SofaCushion, Room3BoardLetter.U, new Rect(955f, 590f, 152f, 155f), new Rect(975f, 610f, 112f, 115f));
        OpenAndVerifyLetterGeometry(view, controller, Room3ViewSurface.CoffeeTable, "MagazineSource", "LetterMHotspot",
            Room3LetterSource.CoffeeTableMagazine, Room3BoardLetter.M, new Rect(1062f, 318f, 152f, 144f), new Rect(1082f, 338f, 112f, 104f));

        UnityEngine.Object.DestroyImmediate(viewRoot);
    }

    private static void VerifyGeometryPair(Room3View view, Room3ViewSurface surface, string hotspotId,
        Rect expectedHotspot, Room3LetterSource source, Rect expectedLayer)
    {
        NavigateDirect(view, surface);
        RequireRectClose(PixelRect(view.GetHotspotRect(hotspotId)), expectedHotspot, hotspotId + " hotspot geometry");
        RequireRectClose(view.GetSourceLayerPixelRect(source), expectedLayer, source + " layer geometry");
        Require(CenterInside(expectedLayer, expectedHotspot), hotspotId + " did not contain visible source center.");
    }

    private static void OpenAndVerifyLetterGeometry(Room3View view, Room3GameController controller, Room3ViewSurface surface,
        string sourceHotspot, string letterHotspot, Room3LetterSource source, Room3BoardLetter letter, Rect expectedHotspot, Rect expectedLayer)
    {
        NavigateDirect(view, surface);
        Room3ViewSurface beforeSurface = view.CurrentSurface;
        int beforeHistory = view.HistoryDepth;
        Require(view.ActivateHotspot(sourceHotspot), "Could not open source for geometry: " + sourceHotspot);
        view.InvokeFieldModalAction(1);
        Require(view.CurrentSurface == beforeSurface && view.HistoryDepth == beforeHistory,
            "Source action changed surface/history for geometry source " + sourceHotspot + ".");
        Require(controller.Rules.IsSourceOpened(source) && controller.Rules.IsLetterRevealed(letter),
            "Source action did not keep Rules as letter authority for " + letter + ".");
        RequireRectClose(PixelRect(view.GetHotspotRect(letterHotspot)), expectedHotspot, letterHotspot + " hotspot geometry");
        RequireRectClose(view.GetLetterLayerPixelRect(letter), expectedLayer, letter + " layer geometry");
        Require(CenterInside(expectedLayer, expectedHotspot), letterHotspot + " did not contain visible letter center.");
        Require(view.ActivateHotspot(letterHotspot), "Could not open letter modal for geometry: " + letterHotspot);
        Require(view.CurrentSurface == beforeSurface && view.HistoryDepth == beforeHistory,
            "Letter modal changed surface/history for " + letter + ".");
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "획득한다" && view.GetFieldModalActionLabel(2) == "취소",
            "Letter modal did not expose exact three-choice same-surface actions for " + letter + ".");
        view.InvokeFieldModalAction(2);
    }

    private static void NavigateDirect(Room3View view, Room3ViewSurface surface)
    {
        ReturnToOverview(view);
        if (surface != Room3ViewSurface.Overview)
            Require(view.RequestNavigate(surface), "Could not navigate direct to " + surface + ".");
    }

    private static void ReturnToOverview(Room3View view)
    {
        while (view.CurrentSurface != Room3ViewSurface.Overview && view.HistoryDepth > 0)
            Require(view.NavigateBack(), "Could not navigate back from " + view.CurrentSurface + ".");
        Require(view.CurrentSurface == Room3ViewSurface.Overview, "View did not return to Overview.");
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

    private static bool CenterInside(Rect inner, Rect outer)
    {
        return outer.Contains(new Vector2(inner.center.x, inner.center.y));
    }

    private static void VerifyBoardNavigationDragAndNoLossPath()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.overview = MakeSprite("overview", Color.gray);
        library.centerWall = MakeSprite("center", Color.blue);
        library.letterBoardA = MakeSprite("A", Color.red);
        library.letterBoardAL = MakeSprite("AL", Color.green);
        library.letterBoardALB = MakeSprite("ALB", Color.cyan);
        library.letterBoardALBU = MakeSprite("ALBU", Color.magenta);
        library.letterBoardALBUM = MakeSprite("ALBUM", Color.yellow);

        GameObject inventoryRoot = new GameObject("Room3LetterBoard_Inventory");
        GameObject viewRoot = new GameObject("Room3LetterBoard_View");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Room3GameController controller = new Room3GameController(inventory, null, library.InventorySpriteFor);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, inventory, library);

        Require(view.ActivateHotspot("GoCoffeeTable"), "CoffeeTable navigation hotspot failed.");
        Require(view.ActivateHotspot("GoLetterBoard"), "LetterBoard navigation hotspot failed.");
        Require(view.CurrentSurface == Room3ViewSurface.LetterBoard && view.HistoryDepth == 2, "LetterBoard navigation/history failed.");
        Require(view.CurrentBackgroundSprite == library.letterBoardA && view.CurrentLetterBoardSprite == library.letterBoardA && view.BoardProgressText == "A",
            "LetterBoard did not start with supplied A art/progress.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.CoffeeTable, "Back did not return from LetterBoard to CoffeeTable.");
        Require(view.ActivateHotspot("GoLetterBoard"), "Could not re-enter LetterBoard.");

        Vector2 boardDrop = CenterOf(viewRoot.transform, "Hotspot_LetterBoard_LetterBoardDropTarget");
        Vector2 outsideDrop = new Vector2(8f, 8f);
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.Room3LetterL, boardDrop) == ItemUseResult.MissingPrerequisite && !controller.Rules.IsLetterFixed(Room3BoardLetter.L),
            "Unowned expected letter advanced the board.");
        Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto1, null), "Could not add sink photo.");
        Require(inventory.AddItemOnce(InventoryItemType.Room3LetterM, null), "Could not add M.");
        controller.Rules.OpenLetterSource(Room3LetterSource.CoffeeTableMagazine);
        controller.Rules.CommitLetterAcquired(Room3LetterSource.CoffeeTableMagazine);
        int countBeforeWrong = inventory.ItemCount;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.SinkPhoto1, boardDrop) == ItemUseResult.WrongItem && inventory.HasItem(InventoryItemType.SinkPhoto1) && inventory.ItemCount == countBeforeWrong,
            "Sink photo was consumed or accepted by LetterBoard.");
        view.RefreshDragTargetAffordancesForTesting(InventoryItemType.Room3LetterM);
        Require(!view.IsDragTargetAffordanceVisible("LetterBoardDropTarget"), "Out-of-order M highlighted the board before L was fixed.");
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.Room3LetterM, boardDrop) == ItemUseResult.WrongItem && inventory.HasItem(InventoryItemType.Room3LetterM) && view.BoardProgressText == "A",
            "Out-of-order M caused loss/progress or leaked board progress.");

        controller.Rules.OpenLetterSource(Room3LetterSource.PictureFrame);
        controller.Rules.OpenLetterSource(Room3LetterSource.TvCabinetCompartment);
        controller.Rules.OpenLetterSource(Room3LetterSource.SofaCushion);
        controller.AcquireLetter(Room3LetterSource.PictureFrame);
        controller.AcquireLetter(Room3LetterSource.TvCabinetCompartment);
        controller.AcquireLetter(Room3LetterSource.SofaCushion);
        Require(inventory.HasItem(InventoryItemType.Room3LetterL) && inventory.HasItem(InventoryItemType.Room3LetterB) && inventory.HasItem(InventoryItemType.Room3LetterU),
            "Setup did not own L/B/U.");

        Require(inventory.BeginItemDragFromSlot(IndexOf(inventory, InventoryItemType.Room3LetterL), new Vector2(100f, 100f)), "Could not start L drag.");
        view.RefreshDragTargetAffordancesForTesting(inventory.DraggedItemType);
        Require(view.IsDragTargetAffordanceVisible("LetterBoardDropTarget"), "Expected L did not highlight board target.");
        Require(inventory.ReleaseItemDrag(outsideDrop) && inventory.HasItem(InventoryItemType.Room3LetterL) && view.BoardProgressText == "A",
            "Outside target release consumed L or advanced progress.");

        DropExpected(inventory, view, controller, InventoryItemType.Room3LetterL, Room3BoardLetter.L, boardDrop, library.letterBoardAL, "AL");
        Require(view.IsDragTargetAffordanceVisible("LetterBoardDropTarget") == false, "Highlight was not cleared after L drop refresh.");
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.Room3LetterL, boardDrop) == ItemUseResult.WrongItem && view.BoardProgressText == "AL",
            "Already-fixed L drag release changed progress or was accepted again.");
        DropExpected(inventory, view, controller, InventoryItemType.Room3LetterB, Room3BoardLetter.B, boardDrop, library.letterBoardALB, "ALB");
        DropExpected(inventory, view, controller, InventoryItemType.Room3LetterU, Room3BoardLetter.U, boardDrop, library.letterBoardALBU, "ALBU");
        DropExpected(inventory, view, controller, InventoryItemType.Room3LetterM, Room3BoardLetter.M, boardDrop, library.letterBoardALBUM, "ALBUM");

        Require(controller.Rules.IsBoardComplete && !controller.Rules.IsCabinetUnlocked,
            "Board completion did not complete board or incorrectly unlocked cabinet.");
        Require(!view.IsLetterBoardTargetActive, "Completed ALBUM board did not retire LetterBoard target.");
        view.RefreshDragTargetAffordancesForTesting(InventoryItemType.Room3LetterM);
        Require(!view.IsDragTargetAffordanceVisible("LetterBoardDropTarget"), "Completed board target still highlighted.");
        Room3ViewSurface beforeReleaseSurface = view.CurrentSurface;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.Phone, boardDrop) == ItemUseResult.WrongItem && view.CurrentSurface == beforeReleaseSurface,
            "Drag release navigated or invoked hotspot behind completed board target.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void DropExpected(InventoryManager inventory, Room3View view, Room3GameController controller,
        InventoryItemType item, Room3BoardLetter letter, Vector2 boardDrop, Sprite expectedSprite, string expectedProgress)
    {
        int slot = IndexOf(inventory, item);
        Require(slot >= 0 && inventory.BeginItemDragFromSlot(slot, new Vector2(120f, 120f)), "Could not start drag for " + item + ".");
        view.RefreshDragTargetAffordancesForTesting(inventory.DraggedItemType);
        Require(view.IsDragTargetAffordanceVisible("LetterBoardDropTarget"), item + " did not highlight as exact expected letter.");
        Require(inventory.ReleaseItemDrag(boardDrop), "Inventory release failed for " + item + ".");
        Require(!inventory.HasItem(item) && controller.Rules.IsLetterFixed(letter), item + " was not consumed once and fixed on board.");
        Require(view.CurrentLetterBoardSprite == expectedSprite && view.CurrentBackgroundSprite == expectedSprite && view.BoardProgressText == expectedProgress,
            "Board art/progress did not advance to " + expectedProgress + ".");
    }

    private static int IndexOf(InventoryManager inventory, InventoryItemType item)
    {
        for (int i = 0; i < inventory.ItemCount; i++)
        {
            if (!inventory.BeginItemDragFromSlot(i, new Vector2(1f, 1f)))
                continue;
            bool match = inventory.DraggedItemType == item;
            inventory.CancelItemDrag();
            if (match)
                return i;
        }
        return -1;
    }

    private sealed class FakeInventory : IInventoryAccess
    {
        private readonly HashSet<InventoryItemType> items = new HashSet<InventoryItemType>();
        public int ItemCount => items.Count;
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

    private static Sprite MakeSprite(string name, Color color)
    {
        Texture2D texture = new Texture2D(2, 2);
        texture.SetPixels(new[] { color, color, color, color });
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(.5f, .5f));
        sprite.name = name;
        return sprite;
    }

    private static Vector2 CenterOf(Transform root, string objectName)
    {
        Transform found = FindByName(root, objectName);
        Require(found != null, "Could not find " + objectName + ".");
        RectTransform rect = found.GetComponent<RectTransform>();
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f);
    }

    private static Transform FindByName(Transform root, string objectName)
    {
        if (root.name == objectName)
            return root;
        foreach (Transform child in root)
        {
            Transform found = FindByName(child, objectName);
            if (found != null)
                return found;
        }
        return null;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            if (EventSystem.current.GetComponent<InputSystemUIInputModule>() == null)
                EventSystem.current.gameObject.AddComponent<InputSystemUIInputModule>();
            return;
        }
        GameObject eventSystemObject = new GameObject("Room3LetterBoardEventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static void CleanupTransientObjects()
    {
        foreach (Room3View view in UnityEngine.Object.FindObjectsByType<Room3View>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(view.gameObject);
        foreach (InventoryManager manager in UnityEngine.Object.FindObjectsByType<InventoryManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(manager.gameObject);
        foreach (EventSystem eventSystem in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(eventSystem.gameObject);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
