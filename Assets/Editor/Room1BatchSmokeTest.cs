#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Room1BatchSmokeTest
{
    private static int updateCount;
    private static bool exitEditorWhenFinished;

    [MenuItem("Tools/Room 1/Run Smoke Test")]
    public static void Run()
    {
        exitEditorWhenFinished = Application.isBatchMode;
        EditorSceneManager.OpenScene("Assets/Scenes/HorrorRoom.unity");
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
        if (updateCount < 5 || SceneEntryInputGuard.IsBlocked)
            return;

        EditorApplication.update -= ValidateAfterStartup;

        try
        {
            Room1GameController controller = UnityEngine.Object.FindFirstObjectByType<Room1GameController>();
            Require(controller != null, "Room1GameController was not created.");
            Require(GameObject.Find("Room1Canvas") != null, "Room1Canvas was not created.");
            Require(InventoryManager.Instance != null, "InventoryManager was not created.");
            Require(InventoryManager.Instance.SlotColumns == 2 && InventoryManager.Instance.SlotRows == 6 &&
                    InventoryManager.Instance.SlotCapacity == 12,
                "Shared 2x6 / 12-slot inventory surface was not created.");
            Require(InventoryManager.Instance.HasDraggableHeader && InventoryManager.Instance.HasCloseButton,
                "ROOM1 baseline draggable header and close button were not created.");
            Require(!InventoryManager.Instance.IsBottomAnchored,
                "Inventory window should use the centered movable ROOM1 baseline layout, not bottom anchoring.");
            InventoryManager.Instance.OpenInventory();
            Require(InventoryManager.Instance.IsOpen,
                "Inventory window could not be opened.");
            RectTransform panel = GetPrivate<RectTransform>(InventoryManager.Instance, "inventoryPanelRect");
            Require(panel.anchoredPosition.x > 0f && panel.anchoredPosition.y < 0f,
                "First inventory opening was not lower-right.");
            panel.anchoredPosition = Vector2.zero;
            InventoryManager.Instance.CloseInventory();
            InventoryManager.Instance.OpenInventory();
            Require(panel.anchoredPosition == Vector2.zero, "Reopening inventory reset its moved position.");
            Require(InventoryManager.Instance.ProcessPointerDown(new Vector2(-10000f, -10000f)),
                "Outside dismissal did not consume pointer-down.");
            Require(!InventoryManager.Instance.IsOpen && InventoryManager.Instance.ConsumedPointerDownThisFrame,
                "Outside click must close inventory and block underlying hotspots.");
            Room1ImageNavigationUI imageUI = UnityEngine.Object.FindFirstObjectByType<Room1ImageNavigationUI>();
            Require(imageUI != null,
                "Room1ImageNavigationUI was not created.");
            Require(!imageUI.HasMagnifier, "Magnifier UI should not be created.");
            Require(!imageUI.IsScreenTitleVisible,
                "Room 1 screen title UI should be disabled.");
            RoomCountdownTimer roomTimer = UnityEngine.Object.FindFirstObjectByType<RoomCountdownTimer>();
            Require(roomTimer != null && GameObject.Find("RoomTimerCanvas") != null,
                "Shared one-hour timer was not created in Room 1.");
            Require(Mathf.Abs(roomTimer.TotalSeconds - 3600f) < 0.1f,
                "Shared timer duration is not one hour.");
            Require(RoomCountdownTimer.HasSharedSession,
                "Shared timer session was not initialized.");

            controller.OpenDrawer();
            Require(controller.DrawerOpened, "Drawer did not open.");
            imageUI.OpenItemChoice(InventoryItemType.USB);
            Require(controller.UsbCollected && !imageUI.IsFieldChoiceOpen, "USB click must acquire directly without choices.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.USB),
                "USB was not added to the inventory.");
            Require(InventoryManager.Instance.PreviewItem(InventoryItemType.USB),
                "USB inventory preview could not be opened.");
            Require(InventoryManager.Instance.IsItemPreviewOpen,
                "Inventory item preview overlay was not shown.");
            InventoryManager.Instance.CloseItemPreview();
            Require(!InventoryManager.Instance.IsItemPreviewOpen,
                "Inventory item preview overlay did not close.");

            imageUI.OpenItemChoice(InventoryItemType.Phone);
            Require(!controller.PhoneCollected && imageUI.IsPhoneInterfaceOpen && !imageUI.IsFieldChoiceOpen,
                "Phone click must open field use without acquisition or choices.");
            imageUI.ProcessPhonePointer(new Vector2(-10000f, -10000f));
            Require(!imageUI.IsPhoneInterfaceOpen, "Outside click did not dismiss phone.");
            controller.OpenPhone();
            Require(!controller.PhoneCollected && imageUI.IsPhoneInterfaceOpen && !imageUI.UsesPhoneFreeOverview,
                "Legacy phone entry must remain field use and keep the phone in the overview.");

            RectTransform phone = GetPrivate<RectTransform>(imageUI, "phoneBounds");
            RectTransform input = GetPrivate<GameObject>(imageUI, "passwordDisplayObject").GetComponent<RectTransform>();
            Require(Mathf.Abs(input.TransformPoint(input.rect.center).x - phone.TransformPoint(phone.rect.center).x) < .1f,
                "Phone password input is not horizontally centered on the phone.");
            var addDigit = typeof(Room1ImageNavigationUI).GetMethod("AddPasswordDigit", PrivateFlags);
            foreach (int digit in new[] { 1, 2, 3 }) addDigit.Invoke(imageUI, new object[] { digit });
            Require(!controller.PhoneUnlocked && GetPrivate<string>(imageUI, "enteredPassword") == "123",
                "Phone submitted before the fourth digit.");
            InvokePrivate(imageUI, "SubmitPassword");
            Require(GetPrivate<string>(imageUI, "enteredPassword") == "123", "Partial # submission cleared input.");
            addDigit.Invoke(imageUI, new object[] { 4 });
            Require(!controller.PhoneUnlocked && GetPrivate<string>(imageUI, "enteredPassword") == string.Empty &&
                GetPrivate<UnityEngine.UI.Text>(imageUI, "passwordDisplayText").text == "입력 오류",
                "Fourth wrong digit must automatically show failure and clear stored input.");
            foreach (int digit in new[] { 5, 7, 1, 1 }) addDigit.Invoke(imageUI, new object[] { digit });
            Require(controller.PhoneUnlocked, "Four correct digits did not unlock without #.");
            Require(imageUI.IsPhoneHomeButtonVisible,
                "Unlocked phone must expose a visible home button.");

            imageUI.ClosePhone();
            controller.ReadNewspaper();
            Require(controller.NewspaperRead, "Newspaper clue was not recorded.");
            Require(!InventoryManager.Instance.HasItem(InventoryItemType.Newspaper),
                "Field-only newspaper was added to inventory.");

            RectTransform frame = GetPrivate<RectTransform>(imageUI, "imageFrame");
            imageUI.ProcessNewspaperPointer(RectTransformUtility.WorldToScreenPoint(null, frame.position));
            Require(GetPrivate<object>(imageUI, "currentView").ToString() == "Newspaper", "Inside-paper click closed it.");
            Require(!GetPrivate<RectTransform>(imageUI, "backButton").gameObject.activeSelf, "Newspaper Back is still visible.");
            imageUI.ProcessNewspaperPointer(new Vector2(-10000f, -10000f));
            Require(GetPrivate<object>(imageUI, "currentView").ToString() == "Desk", "Outside-paper click did not return to desk.");
            typeof(Room1ImageNavigationUI).GetMethod("UpdateHotspotHighlight", PrivateFlags).Invoke(imageUI,
                new object[] { RectTransformUtility.WorldToScreenPoint(null, frame.position) });
            foreach (object hotspot in GetPrivate<System.Collections.IEnumerable>(imageUI, "hotspots"))
            {
                var highlight = (UnityEngine.UI.Image)hotspot.GetType().GetField("highlight").GetValue(hotspot);
                Require(highlight == null || highlight.color.a == 0f, "ROOM1 hotspot highlight is not transparent.");
            }
            controller.ToggleRightDrawer();
            Require(controller.RightDrawerCompleted && !controller.RightDrawerOpen, "Empty USB drawer must close.");
            controller.ToggleRightDrawer();
            Require(controller.RightDrawerOpen && imageUI.IsRightDrawerCloseVisible, "Empty USB drawer must reopen with close control.");
            controller.ToggleLeftDrawer();
            controller.ToggleLeftDrawer();
            Require(!controller.LeftDrawerOpen && controller.RightDrawerOpen,
                "Uncollected left drawer should still close independently.");
            controller.ToggleLeftDrawer();
            Require(controller.LeftDrawerOpen && controller.RightDrawerOpen,
                "Drawer states must be independent.");
            imageUI.OpenItemChoice(InventoryItemType.PhotoFragment);
            Require(controller.PhotoFragmentCollected && !imageUI.IsFieldChoiceOpen, "Photo click must acquire directly.");
            int ownedCount = InventoryManager.Instance.ItemCount;
            imageUI.OpenItemChoice(InventoryItemType.PhotoFragment);
            Require(!imageUI.IsFieldChoiceOpen && InventoryManager.Instance.ItemCount == ownedCount,
                "Owned field item reopened or duplicated.");
            controller.ToggleLeftDrawer();
            Require(controller.LeftDrawerCompleted && !controller.LeftDrawerOpen && controller.RightDrawerOpen,
                "Empty photo drawer must close without changing right drawer.");
            controller.ToggleLeftDrawer();
            Require(controller.LeftDrawerOpen && imageUI.IsLeftDrawerCloseVisible, "Empty photo drawer must reopen.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.PhotoFragment),
                "Photo fragment was not added to the inventory.");

            Require(!controller.SubmitDoorPassword("123"), "Wrong door password was accepted.");
            imageUI.ShowMessage("QA message must stay hidden");
            Require(!GetPrivate<GameObject>(imageUI, "messageBar").activeSelf &&
                !GetPrivate<UnityEngine.UI.Text>(imageUI, "hintText").transform.parent.gameObject.activeSelf,
                "ROOM1 guidance bars remain visible.");
            InvokePrivate(imageUI, "InspectDoorKeypad");
            Require(!GetPrivate<GameObject>(imageUI, "doorStatusObject").activeSelf, "Door status text remains visible.");
            typeof(Room1ImageNavigationUI).GetField("enteredDoorPassword", PrivateFlags).SetValue(imageUI, "736");
            InvokePrivate(imageUI, "SubmitDoorPassword");
            Require(controller.DoorUnlocked && !controller.RoomCleared && GetPrivate<bool>(imageUI, "doorUnlockFeedbackPending"),
                "Unlock must wait before showing completion.");
            imageUI.StartCoroutine(ValidateDelayedClear(controller));
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Exit(1);
        }
    }

    private const System.Reflection.BindingFlags PrivateFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    private static T GetPrivate<T>(object target, string name) => (T)target.GetType().GetField(name, PrivateFlags).GetValue(target);
    private static void InvokePrivate(object target, string name) => target.GetType().GetMethod(name, PrivateFlags).Invoke(target, null);

    private static System.Collections.IEnumerator ValidateDelayedClear(Room1GameController controller)
    {
        yield return new WaitForSecondsRealtime(InteractionTimingSettings.Current.UnlockDelay + .2f);
        try
        {
            Require(controller.RoomCleared, "Unlock delay did not automatically open completion.");
            Require(GameObject.Find("ContinueToRoom2Button") != null, "Completion must retain the ROOM2 button.");
            Require(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "HorrorRoom", "Unlock skipped completion and loaded ROOM2 directly.");
            Debug.Log("[Room1SmokeTest] PASS - direct pickup, field phone, newspaper return, empty drawers, inventory placement and delayed completion.");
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
