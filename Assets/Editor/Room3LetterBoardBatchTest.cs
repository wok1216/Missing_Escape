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
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "움직인다" && view.GetFieldModalActionLabel(2) == "취소",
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

        Require(view.ActivateHotspot(sourceHotspot), "Source hotspot did not open modal: " + sourceHotspot);
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == actionLabel && view.GetFieldModalActionLabel(2) == "취소",
            "Source modal labels were wrong for " + sourceHotspot);
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsSourceOpened(source) && controller.Rules.IsLetterRevealed(letter),
            "Source action did not persist source and reveal mapped letter " + letter + ".");
        Require(view.IsLetterLayerVisible(letter), "Revealed letter layer was not visible for " + letter + ".");
        Require(!inventory.HasItem(item), "Source action auto-acquired letter " + letter + ".");

        Require(view.ActivateHotspot(letterHotspot), "Letter hotspot did not open acquisition modal: " + letterHotspot);
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "획득한다" && view.GetFieldModalActionLabel(2) == "취소",
            "Letter modal labels were wrong for " + letter + ".");
        view.InvokeFieldModalAction(0);
        Require(!controller.Rules.WasLetterAcquired(letter) && !inventory.HasItem(item) && view.IsLetterLayerVisible(letter),
            "Letter inspect-only acquired or hid letter " + letter + ".");
        Require(view.ActivateHotspot(letterHotspot), "Letter hotspot did not reopen after inspect-only: " + letter + ".");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.WasLetterAcquired(letter) && inventory.HasItem(item), "Letter acquisition failed for " + letter + ".");
        Require(!view.IsLetterLayerVisible(letter), "Acquired letter content layer remained visible for " + letter + ".");
        Require(view.IsSourceLayerVisible(source),
            "Acquisition hid the source object layer for " + source + ".");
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

        Require(view.ActivateHotspot("GoCenterWall"), "CenterWall navigation hotspot failed.");
        Require(view.ActivateHotspot("GoLetterBoard"), "LetterBoard navigation hotspot failed.");
        Require(view.CurrentSurface == Room3ViewSurface.LetterBoard && view.HistoryDepth == 2, "LetterBoard navigation/history failed.");
        Require(view.CurrentBackgroundSprite == library.letterBoardA && view.CurrentLetterBoardSprite == library.letterBoardA && view.BoardProgressText == "A",
            "LetterBoard did not start with supplied A art/progress.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.CenterWall, "Back did not return from LetterBoard to CenterWall.");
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
