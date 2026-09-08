#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public static class Room3PlayablePathBatchTest
{
    [MenuItem("Tools/Room 3/Run Playable Path Test")]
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

        GameObject inventoryRoot = new GameObject("Room3PlayablePath_Inventory");
        GameObject viewRoot = new GameObject("Room3PlayablePath_View");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Could not seed ROOM1 old-photo entry item.");
        Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Could not seed ROOM2 old-photo entry item.");

        Room3GameController controller = new Room3GameController(inventory);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, inventory, null);

        AcquireLetter(view, "GoLeftWall", "PictureFrameSource", "LetterLHotspot", InventoryItemType.Room3LetterL);
        AcquireLetter(view, "GoRightWall", "TvCabinetSource", "LetterBHotspot", InventoryItemType.Room3LetterB);
        AcquireLetter(view, "GoLeftWall", "SofaCushionSource", "LetterUHotspot", InventoryItemType.Room3LetterU);
        AcquireLetter(view, "GoCoffeeTable", "MagazineSource", "LetterMHotspot", InventoryItemType.Room3LetterM);

        ReturnToOverview(view);
        Require(view.ActivateHotspot("GoCoffeeTable") && view.CurrentSurface == Room3ViewSurface.CoffeeTable,
            "Could not reach the stable coffee-table puzzle surface.");
        Require(view.ActivateHotspot("TissueHotspot") && controller.Rules.IsTissueAcquired && !view.IsFieldModalOpen,
            "Tissue click must acquire directly without opening choices.");
        Vector2 boardDrop = CenterOf(viewRoot.transform, "Hotspot_CoffeeTable_LetterBoardDropTarget");
        DropInventoryItem(view, inventory, InventoryItemType.Room3LetterL, boardDrop);
        DropInventoryItem(view, inventory, InventoryItemType.Room3LetterB, boardDrop);
        DropInventoryItem(view, inventory, InventoryItemType.Room3LetterU, boardDrop);
        DropInventoryItem(view, inventory, InventoryItemType.Room3LetterM, boardDrop);
        Require(controller.Rules.IsBoardComplete && view.BoardProgressText == "ALBUM" && !view.ActivateHotspot("LetterBoardDropTarget"),
            "Actual ordered letter drops did not complete ALBUM or retire its hotspot.");
        Require(view.CurrentSurface == Room3ViewSurface.CoffeeTable && view.IsCoffeeTableBoardProgressLayerVisible,
            "Completed puzzle-board overlay was not reflected on the stable coffee table.");
        var boardLayer = FindByName(viewRoot.transform, "CoffeeTableBoardProgressCrop").GetComponent<UnityEngine.UI.RawImage>();
        var boardRect = boardLayer.rectTransform;
        Require(Mathf.Abs(boardRect.anchorMin.x * 1536f - 469f) < .1f &&
                Mathf.Abs((1f - boardRect.anchorMax.y) * 1024f - 320f) < .1f &&
                Mathf.Abs((boardRect.anchorMax.x - boardRect.anchorMin.x) * 1536f - 517f) < .1f &&
                Mathf.Abs((boardRect.anchorMax.y - boardRect.anchorMin.y) * 1024f - 398f) < .1f,
            "Progress overlay is not registered to the tabletop board bounds.");
        Require(Mathf.Abs(boardLayer.uvRect.width * boardLayer.texture.width - 664f) < .1f &&
                Mathf.Abs(boardLayer.uvRect.height * boardLayer.texture.height - 512f) < .1f,
            "Progress overlay is not cropping the board independently of its destination size.");

        ReturnToOverview(view);
        Require(view.ActivateHotspot("GoCenterWall"), "Could not reach center wall for cabinet lock.");
        Require(view.ActivateHotspot("GoCabinetLock"), "Could not open cabinet lock; active=" + string.Join(",", view.ActiveHotspotIds) + "; retired=" + controller.Rules.IsCabinetLockRetired + "; modal=" + view.IsFieldModalOpen + ".");
        SolveCabinet(view);
        Require(controller.Rules.IsCabinetUnlocked, "Actual cabinet buttons did not unlock ALBUM lock.");
        view.CompletePendingReleaseForTesting();
        Require(view.CurrentSurface == Room3ViewSurface.CenterWall && view.ActivateHotspot("GoActivityAlbum"), "Could not enter unlocked activity album.");
        Require(!controller.Rules.IsCutOutDiscovered && !controller.Rules.IsAlbumInspected,
            "Opening the album must not satisfy the combination prerequisite.");
        Require(view.ActivateHotspot("ActivityAlbumInvestigation") && !view.IsFieldModalOpen,
            "Album area click must investigate directly without a choice window.");
        Require(controller.Rules.IsCutOutDiscovered, "Album investigation did not discover cut-out.");

        Require(inventory.OpenCardForOwnedItem(InventoryItemType.PhotoFragment), "Could not open an old-photo fragment card.");
        Require(inventory.CurrentCardPresentation.Action == InventoryCardAction.Combine, "Old-photo fragment card did not expose the inventory combine action.");
        inventory.UseCardItem();
        Require(inventory.HasItem(InventoryItemType.CombinedOldPhoto) && !inventory.IsCardOpen && !inventory.IsDetailOpen,
            "Explicit inventory combination did not replace both old-photo pieces and close the obsolete card window.");
        Vector2 cutoutDrop = CenterOf(viewRoot.transform, "Hotspot_ActivityAlbum_ActivityAlbumInvestigation");
        DropInventoryItem(view, inventory, InventoryItemType.CombinedOldPhoto, cutoutDrop);
        Require(controller.Rules.IsCombinedPhotoPlaced && !inventory.HasItem(InventoryItemType.CombinedOldPhoto), "Combined photo was not consumed into cut-out.");
        Require(view.ActivateHotspot("CompletedPhotoHotspot") && !view.IsFieldModalOpen,
            "Completed photo should inspect directly without choices.");
        Require(controller.Rules.IsGazeAvailable && !view.IsGazeClueVisible && !view.MessageText.Contains("↑ ↓ ← ↓ →"),
            "Detailed photo inspection exposed the direction answer as text instead of leaving it in the photo art.");

        ReturnToOverview(view);
        Require(view.ActivateHotspot("GoCenterWall") && view.ActivateHotspot("GoDirectionLock"), "Could not reach direction lock on the center-wall drawer.");
        SolveDirection(view);
        Require(controller.Rules.IsDrawerUnlocked, "Actual direction buttons did not unlock drawer.");
        view.CompletePendingReleaseForTesting();
        Require(view.CurrentSurface == Room3ViewSurface.DirectionLock && controller.Rules.IsDrawerOpen,
            "Direction unlock must lead directly to the open drawer without Back or another click.");
        Require(view.ActivateHotspot("DirectionNoticeCloseup") && !view.IsFieldModalOpen,
            "Earned notice click must acquire directly without choices.");
        Require(view.CurrentBackgroundSprite == Resources.Load<Room3ImageLibrary>("Room3ImageLibrary").studentInterviewNotice,
            "Acquired notice must show the mapped drawer-and-notice artwork.");
        Require(controller.Rules.IsNoticeInspected && !inventory.HasItem(InventoryItemType.StudentInterviewNotice) &&
                view.CurrentSurface == Room3ViewSurface.InterviewNotice, "Notice must be read in place without acquisition.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.DirectionLock &&
                view.CurrentBackgroundSprite == Resources.Load<Room3ImageLibrary>("Room3ImageLibrary").drawerCloseupWithNotice,
            "Read notice must remain in the drawer.");
        Require(view.ActivateHotspot("DirectionNoticeCloseup") && view.CurrentSurface == Room3ViewSurface.InterviewNotice,
            "The field notice could not be read again.");

        ReturnToOverview(view);
        Require(view.ActivateHotspot("GoRightWall") && view.ActivateHotspot("GoCalendar"), "Could not reach calendar.");
        Require(view.CurrentCalendarValue == new Room3CalendarValue(0, 0, 0) && !controller.Rules.IsExitOpen,
            "Date device must start at all zeros without unlocking.");
        int[] answer = { 2, 0, 1, 5, 0, 5, 2, 0 };
        for (int digit = 0; digit < answer.Length; digit++)
            for (int step = 0; step < answer[digit]; step++)
                view.GetCalendarPreviousButton(digit).onClick.Invoke();
        Require(controller.Rules.IsExitOpen && view.CurrentCalendarValue == new Room3CalendarValue(2015, 5, 20),
            "Actual calendar buttons did not auto-open exit on interview date.");
        view.CompletePendingReleaseForTesting();
        Require(view.CurrentSurface == Room3ViewSurface.RightWall,
            "Solved calendar did not return to the enlarged RightWall after feedback.");

        ReturnToOverview(view);
        Require(view.ActivateHotspot("GoRightWall") && view.ActivateHotspot("UseExitDoor"), "Could not use the open exit directly on RightWall.");
        Require(controller.Rules.IsExitUsed && view.WasExitCompletionObserved && view.MessageText == "ROOM3 완료. ROOM4 전환 지점입니다.",
            "Playable path did not end at the ROOM4 transition placeholder.");
        int itemCountAfterCompletion = inventory.ItemCount;
        Require(view.ActivateHotspot("UseExitDoor") && controller.Rules.IsExitUsed && inventory.ItemCount == itemCountAfterCompletion,
            "Repeated exit use duplicated completion or changed inventory.");
        Require(!inventory.HasItem(InventoryItemType.StudentInterviewNotice) && !inventory.HasItem(InventoryItemType.PhotoFragment) &&
                !inventory.HasItem(InventoryItemType.RightOldPhotoFragment), "Final inventory retained the field notice or consumed photo pieces.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        CleanupTransientObjects();
        Debug.Log("[Room3PlayablePathBatchTest] PASS - ROOM3 initial-state player path reached idempotent exit completion through public View interactions.");
    }

    private static void AcquireLetter(Room3View view, string surfaceHotspot, string sourceHotspot, string letterHotspot, InventoryItemType item)
    {
        ReturnToOverview(view);
        Require(view.ActivateHotspot(surfaceHotspot), "Could not navigate for " + item + ".");
        Require(view.ActivateHotspot(sourceHotspot) && !view.IsFieldModalOpen,
            "Source click must move/open directly without choices: " + item + ".");
        Require(view.ActivateHotspot(letterHotspot) && !view.IsFieldModalOpen && InventoryManager.Instance.HasItem(item),
            "Revealed letter click did not acquire directly: " + item + ".");
    }

    private static void SolveCabinet(Room3View view)
    {
        for (int i = 0; i < 4; i++) view.GetCabinetLockNextButton(0).onClick.Invoke();
        for (int i = 0; i < 4; i++) view.GetCabinetLockNextButton(1).onClick.Invoke();
        for (int i = 0; i < 4; i++) view.GetCabinetLockNextButton(2).onClick.Invoke();
        for (int i = 0; i < 4; i++) view.GetCabinetLockNextButton(3).onClick.Invoke();
        view.GetCabinetLockPreviousButton(4).onClick.Invoke();
    }

    private static void SolveDirection(Room3View view)
    {
        view.GetDirectionLockNextButton(1).onClick.Invoke();
        view.GetDirectionLockNextButton(1).onClick.Invoke();
        view.GetDirectionLockPreviousButton(2).onClick.Invoke();
        view.GetDirectionLockNextButton(3).onClick.Invoke();
        view.GetDirectionLockNextButton(3).onClick.Invoke();
        view.GetDirectionLockNextButton(4).onClick.Invoke();
    }

    private static void ReturnToOverview(Room3View view)
    {
        int guard = 0;
        while (view.CurrentSurface != Room3ViewSurface.Overview && guard++ < 12)
            Require(view.NavigateBack(), "Could not return to overview from " + view.CurrentSurface + ".");
        Require(view.CurrentSurface == Room3ViewSurface.Overview, "Navigation history did not return to overview.");
    }

    private static void DropInventoryItem(Room3View view, InventoryManager inventory, InventoryItemType item, Vector2 destination)
    {
        Require(inventory.HasItem(item), "Inventory did not own " + item + " before drop.");
        Require(view.HandleInventoryReleaseForTesting(item, destination) == ItemUseResult.Success,
            "Public View drop seam did not accept " + item + ".");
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
        if (root.name == objectName) return root;
        foreach (Transform child in root)
        {
            Transform found = FindByName(child, objectName);
            if (found != null) return found;
        }
        return null;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        GameObject eventSystemObject = new GameObject("Room3PlayablePathEventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static void CleanupTransientObjects()
    {
        foreach (Room3View view in UnityEngine.Object.FindObjectsByType<Room3View>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(view.gameObject);
        foreach (EventSystem eventSystem in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(eventSystem.gameObject);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
