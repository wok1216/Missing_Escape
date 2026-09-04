#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public static class Room3DirectionNoticeBatchTest
{
    [MenuItem("Tools/Room 3/Run Direction Notice Test")]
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
        VerifyDirectionLockAndNoticePath();
        CleanupTransientObjects();
        Debug.Log("[Room3DirectionNoticeBatchTest] PASS - ROOM3 direction lock, drawer notice acquisition, inventory re-read, and cleanup verified.");
    }

    private static void VerifyDirectionLockAndNoticePath()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.centerWall = MakeSprite("center-wall", Color.blue);
        library.drawerOpen = MakeSprite("center-wall-drawer-open", Color.green);
        library.drawerCloseupWithNotice = MakeSprite("drawer-closeup-with-notice", Color.yellow);
        library.drawerCloseupEmpty = MakeSprite("drawer-closeup-empty", Color.cyan);
        library.directionLockBlank = MakeSprite("direction-lock-blank", Color.gray);

        GameObject inventoryRoot = new GameObject("Room3DirectionNotice_Inventory");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();

        GameObject viewRoot = new GameObject("Room3DirectionNotice_View");
        Room3GameController controller = new Room3GameController(inventory, null, library.InventorySpriteFor);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, inventory, library);

        InventoryItemPresentation overridePresentation = inventory.GetItemPresentation(InventoryItemType.StudentInterviewNotice);
        Require(overridePresentation.Action == InventoryCardAction.Read && overridePresentation.DetailDescription.Contains("실제 면담일: 2015-05-20"),
            "ROOM3 notice presentation override was not installed with a Read action and date detail.");

        Require(view.ActivateHotspot("GoCenterWall"), "CenterWall navigation failed.");
        Require(!view.IsDirectionNoticeHotspotAvailable, "Notice hotspot was active before drawer unlock.");
        Require(view.ActivateHotspot("GoDirectionLock"), "Direction lock hotspot was not inspectable before its clue was earned.");
        Require(view.CurrentSurface == Room3ViewSurface.DirectionLock && view.HistoryDepth == 2, "DirectionLock navigation/history failed.");
        Require(view.CurrentBackgroundSprite == library.directionLockBlank, "DirectionLock did not use supplied blank art.");
        Require(RenderedDirectionLock(view) == "↑↑↑↑↑", "Initial direction lock values were not exactly five up arrows.");
        Require(view.IsDirectionLockPositionControlActive(0), "Initial direction lock controls were not active.");
        Require(!controller.Rules.IsCompletedPhotoInspected && !controller.Rules.IsGazeAvailable, "Gaze clue unexpectedly earned before early direction attempt.");

        view.GetDirectionLockNextButton(0).onClick.Invoke();
        Require(RenderedDirectionLock(view) == "→↑↑↑↑" && !controller.Rules.IsDrawerUnlocked,
            "Next button did not cycle direction position 0 independently.");
        Require(!view.IsDrawerReleaseFeedbackVisible && !view.MessageText.Contains("↑ ↓ ← ↓ →") && !view.MessageText.Contains("실제 면담일"),
            "Wrong early direction attempt showed success, solution, or date leakage.");
        view.GetDirectionLockPreviousButton(0).onClick.Invoke();
        Require(RenderedDirectionLock(view) == "↑↑↑↑↑", "Previous button did not return position 0 independently.");
        view.GetDirectionLockPreviousButton(0).onClick.Invoke();
        Require(RenderedDirectionLock(view) == "←↑↑↑↑", "Previous button did not wrap Up to Left.");
        view.GetDirectionLockNextButton(2).onClick.Invoke();
        view.GetDirectionLockNextButton(2).onClick.Invoke();
        Require(RenderedDirectionLock(view) == "←↑↓↑↑", "Position 2 did not cycle independently to Down.");
        view.GetDirectionLockNextButton(0).onClick.Invoke();
        Require(RenderedDirectionLock(view) == "↑↑↓↑↑" && !controller.Rules.IsDrawerUnlocked,
            "Wrong arrangement unlocked or stopped being adjustable.");

        // Establish the earned clue in domain state without opening any calendar/exit UI.
        SolveCabinetRules(controller);
        Require(controller.InspectAlbum() == Room3ActionResult.Success, "Album inspect prerequisite setup failed.");
        Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Could not add left old-photo piece.");
        Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Could not add right old-photo piece.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.PhotoFragment), "Could not open left photo card.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.RightOldPhotoFragment), "Could not combine old-photo pair through real inventory cards.");
        Require(inventory.HasItem(InventoryItemType.CombinedOldPhoto), "Old-photo pair did not become a combined photo.");
        Require(controller.UseItemOnTarget(InventoryItemType.CombinedOldPhoto, Room3ItemUseTarget.AlbumCutout) == ItemUseResult.Success,
            "Combined photo placement setup failed.");
        Require(controller.InspectCompletedPhoto() == Room3ActionResult.Success && controller.Rules.IsGazeAvailable,
            "Completed-photo gaze clue setup failed.");

        SolveDirectionWithActualButtons(view);
        Require(controller.Rules.IsDrawerUnlocked && controller.Rules.IsDirectionLockRetired, "Actual direction buttons did not auto-unlock and retire.");
        Require(view.IsDrawerReleaseFeedbackVisible && view.MessageText.Contains("풀렸다"), "Drawer unlock feedback was not observable.");
        Require(view.CurrentBackgroundSprite == library.drawerCloseupWithNotice,
            "Solved direction lock did not switch to the open-drawer notice closeup.");
        Require(RenderedDirectionLock(view) == "↑↓←↓→", "Solved direction lock did not retain exact final arrows in state.");
        for (int i = 0; i < 5; i++)
            Require(!view.IsDirectionLockPositionControlActive(i), "Retired direction controls remained active at position " + i + ".");

        string solved = RenderedDirectionLock(view);
        view.GetDirectionLockNextButton(0).onClick.Invoke();
        Require(RenderedDirectionLock(view) == solved && controller.Rules.IsDrawerUnlocked,
            "Post-unlock direction button mutation relocked or changed values.");

        Require(controller.Rules.IsSourceOpened(Room3LetterSource.TvCabinetCompartment) == false,
            "Drawer art/domain check setup unexpectedly mutated TV-letter source state.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.CenterWall, "Back did not return DirectionLock to CenterWall.");
        Require(view.CurrentBackgroundSprite == library.centerWall && view.IsCenterWallDrawerOpenLayerVisible,
            "CenterWall did not retain its base while showing the drawer-open layer.");
        Require(!view.ActivateHotspot("GoDirectionLock"), "Retired direction lock hotspot remained manipulable.");
        Require(view.IsDirectionNoticeHotspotAvailable, "Notice field hotspot was not active after drawer unlock.");
        Require(!controller.Rules.IsNoticeAcquired && !inventory.HasItem(InventoryItemType.StudentInterviewNotice), "Notice was acquired before choosing acquire.");

        Require(view.ActivateHotspot("DirectionNoticeHotspot"), "Notice field hotspot did not open modal.");
        Require(view.IsFieldModalOpen && view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "획득한다" && view.GetFieldModalActionLabel(2) == "취소",
            "Notice modal labels were not exact.");
        view.InvokeFieldModalAction(0);
        Require(!controller.Rules.IsNoticeAcquired && !inventory.HasItem(InventoryItemType.StudentInterviewNotice),
            "Notice confirm-only acquired or mutated inventory.");
        Require(!view.MessageText.Contains("2015-05-20") && !view.IsInterviewNoticeDateTextVisible,
            "Notice confirm-only leaked the actual interview date.");
        Require(view.ActivateHotspot("DirectionNoticeHotspot"), "Notice modal did not reopen after confirm-only.");
        view.InvokeFieldModalAction(2);
        Require(!controller.Rules.IsNoticeAcquired && !inventory.HasItem(InventoryItemType.StudentInterviewNotice) && !view.MessageText.Contains("2015-05-20"),
            "Notice cancel acquired state or leaked actual date.");

        int noticeItemUsedCount = 0;
        int unrelatedItemUsedCount = 0;
        inventory.ItemUsed += type =>
        {
            if (type == InventoryItemType.StudentInterviewNotice) noticeItemUsedCount++;
            if (type == InventoryItemType.WholeNewspaper) unrelatedItemUsedCount++;
        };

        Require(view.ActivateHotspot("DirectionNoticeHotspot"), "Notice modal did not open for acquire.");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsNoticeAcquired && inventory.HasItem(InventoryItemType.StudentInterviewNotice) && inventory.ItemCount >= 1,
            "Acquire did not add exactly the owned StudentInterviewNotice state.");
        Require(!view.IsDirectionNoticeHotspotAvailable, "Notice field content hotspot did not hide after acquisition.");
        Require(controller.Rules.IsDrawerUnlocked && view.CurrentSurface == Room3ViewSurface.CenterWall &&
                view.CurrentBackgroundSprite == library.centerWall && view.IsCenterWallDrawerOpenLayerVisible,
            "Drawer did not remain visibly open on CenterWall after notice acquisition.");
        int countAfterAcquire = inventory.ItemCount;
        Require(controller.AcquireNotice() == Room3ControllerActionResult.AlreadyComplete && inventory.ItemCount == countAfterAcquire,
            "Repeat notice acquire duplicated inventory or state.");

        Require(view.ActivateHotspot("InterviewNoticeReinspect"), "Room reinspection hotspot did not open acquired notice.");
        Require(view.CurrentSurface == Room3ViewSurface.InterviewNotice && view.IsBackgroundPlaceholderVisible,
            "InterviewNotice surface/null-art placeholder did not open from room reinspection.");
        Require(view.IsInterviewNoticeDateTextVisible && view.InterviewNoticeText.Contains("작성일: 2015-05-17") && view.InterviewNoticeText.Contains("실제 면담일: 2015-05-20"),
            "InterviewNotice surface did not show exact distinct creation/interview dates.");
        Require(!view.InterviewNoticeText.Contains("ROOM4"), "Notice surface introduced forbidden ROOM4 implication.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.CenterWall, "Back from notice surface failed.");

        Require(inventory.AddItemOnce(InventoryItemType.WholeNewspaper, null), "Could not add unrelated read item.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.WholeNewspaper), "Could not open unrelated item card.");
        inventory.ConfirmCard();
        Require(unrelatedItemUsedCount == 1 && view.CurrentSurface == Room3ViewSurface.CenterWall,
            "Unrelated ItemUsed was not normal or affected ROOM3 notice surface.");

        Require(inventory.OpenCardForOwnedItem(InventoryItemType.StudentInterviewNotice), "Could not open owned notice inventory card.");
        InventoryItemPresentation card = inventory.CurrentCardPresentation;
        Require(card.Action == InventoryCardAction.Read && card.DetailDescription.Contains("작성일: 2015-05-17") && card.DetailDescription.Contains("실제 면담일: 2015-05-20"),
            "Owned notice inventory card did not expose the ROOM3 Read presentation with distinct dates.");
        inventory.ConfirmCard();
        Require(noticeItemUsedCount == 1 && view.CurrentSurface == Room3ViewSurface.InterviewNotice && inventory.HasItem(InventoryItemType.StudentInterviewNotice),
            "Notice inventory Read did not emit ItemUsed, open surface, or preserve ownership.");
        Require(view.IsInterviewNoticeDateTextVisible, "Notice inventory Read opened without date text.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.CenterWall, "Back after inventory notice read failed.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.StudentInterviewNotice), "Could not reopen notice card for repeated read.");
        inventory.ConfirmCard();
        Require(noticeItemUsedCount == 2 && view.CurrentSurface == Room3ViewSurface.InterviewNotice && inventory.HasItem(InventoryItemType.StudentInterviewNotice) && inventory.ItemCount == countAfterAcquire + 1,
            "Repeated notice read duplicated/consumed inventory or failed to emit normal ItemUsed.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        InventoryItemPresentation restored = inventory.GetItemPresentation(InventoryItemType.StudentInterviewNotice);
        Require(restored.DetailDescription == InventoryItemPresentationCatalog.Get(InventoryItemType.StudentInterviewNotice).DetailDescription,
            "Destroy did not clear ROOM3 notice presentation override.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.StudentInterviewNotice), "Owned notice card could not open after view destroy.");
        inventory.ConfirmCard();
        Require(noticeItemUsedCount == 3, "ItemUsed subscription did not remain normal for external subscribers after view destroy.");

        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void SolveCabinetRules(Room3GameController controller)
    {
        for (int i = 0; i < 4; i++) controller.CycleCabinetLock(0, 1);
        for (int i = 0; i < 4; i++) controller.CycleCabinetLock(1, 1);
        for (int i = 0; i < 4; i++) controller.CycleCabinetLock(2, 1);
        for (int i = 0; i < 4; i++) controller.CycleCabinetLock(3, 1);
        controller.CycleCabinetLock(4, -1);
    }

    private static void SolveDirectionWithActualButtons(Room3View view)
    {
        view.GetDirectionLockNextButton(1).onClick.Invoke();
        view.GetDirectionLockNextButton(1).onClick.Invoke();
        view.GetDirectionLockNextButton(2).onClick.Invoke();
        view.GetDirectionLockNextButton(3).onClick.Invoke();
        view.GetDirectionLockNextButton(3).onClick.Invoke();
        view.GetDirectionLockNextButton(4).onClick.Invoke();
    }

    private static string RenderedDirectionLock(Room3View view)
    {
        return view.GetDirectionLockRenderedValue(0) + view.GetDirectionLockRenderedValue(1) +
            view.GetDirectionLockRenderedValue(2) + view.GetDirectionLockRenderedValue(3) +
            view.GetDirectionLockRenderedValue(4);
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

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            if (EventSystem.current.GetComponent<InputSystemUIInputModule>() == null)
                EventSystem.current.gameObject.AddComponent<InputSystemUIInputModule>();
            return;
        }
        GameObject eventSystemObject = new GameObject("Room3DirectionNoticeEventSystem");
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
