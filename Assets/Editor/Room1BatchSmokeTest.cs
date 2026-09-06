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
        if (updateCount < 5)
            return;

        EditorApplication.update -= ValidateAfterStartup;

        try
        {
            Room1GameController controller = UnityEngine.Object.FindFirstObjectByType<Room1GameController>();
            Require(controller != null, "Room1GameController was not created.");
            Require(GameObject.Find("Room1Canvas") != null, "Room1Canvas was not created.");
            Require(InventoryManager.Instance != null, "InventoryManager was not created.");
            Require(InventoryManager.Instance.SlotColumns == 4 && InventoryManager.Instance.SlotRows == 5 &&
                    InventoryManager.Instance.SlotCapacity == 20,
                "ROOM1 4x5 / 20-slot inventory surface was not created.");
            Require(InventoryManager.Instance.HasDraggableHeader && InventoryManager.Instance.HasCloseButton,
                "ROOM1 baseline draggable header and close button were not created.");
            Require(!InventoryManager.Instance.IsBottomAnchored,
                "Inventory window should use the centered movable ROOM1 baseline layout, not bottom anchoring.");
            InventoryManager.Instance.OpenInventory();
            Require(InventoryManager.Instance.IsOpen,
                "Inventory window could not be opened.");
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
            imageUI.InvokeFieldChoiceAction(0);
            Require(!controller.UsbCollected, "Inspect acquired USB.");
            imageUI.InvokeFieldChoiceAction(0);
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
            imageUI.InvokeFieldChoiceAction(2);
            Require(!controller.PhoneCollected, "Cancel acquired phone.");
            imageUI.OpenItemChoice(InventoryItemType.Phone);
            imageUI.InvokeFieldChoiceAction(0);
            Require(!controller.PhoneCollected && imageUI.IsPhoneInterfaceOpen,
                "Use must open phone without acquiring it.");
            imageUI.ProcessPhonePointer(new Vector2(-10000f, -10000f));
            Require(!imageUI.IsPhoneInterfaceOpen, "Outside click did not dismiss phone.");
            imageUI.OpenItemChoice(InventoryItemType.Phone);
            imageUI.InvokeFieldChoiceAction(1);
            Require(!imageUI.IsPhoneInterfaceOpen, "Acquire must not open phone UI.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.Phone),
                "Phone was not added to the inventory.");
            Require(imageUI.UsesPhoneFreeOverview,
                "Phone-free overview image was not selected after collecting the phone.");
            Require(InventoryManager.Instance.OpenItem(InventoryItemType.Phone),
                "Phone could not be opened from the inventory.");
            Require(imageUI.IsPhoneInterfaceOpen,
                "Functional phone interface did not open from the inventory.");

            Require(!controller.SubmitPhonePassword("1234"), "Wrong phone password was accepted.");
            Require(controller.SubmitPhonePassword("5711"), "Correct phone password was rejected.");
            Require(controller.PhoneUnlocked, "Phone did not unlock.");
            Require(imageUI.IsPhoneHomeButtonVisible,
                "Unlocked phone must expose a visible home button.");

            imageUI.ClosePhone();
            controller.ReadNewspaper();
            Require(controller.NewspaperRead, "Newspaper clue was not recorded.");
            Require(!InventoryManager.Instance.HasItem(InventoryItemType.Newspaper),
                "Field-only newspaper was added to inventory.");

            controller.ToggleRightDrawer();
            Require(controller.RightDrawerCompleted && controller.RightDrawerOpen,
                "Collected USB drawer must remain open.");
            controller.ToggleLeftDrawer();
            controller.ToggleLeftDrawer();
            Require(!controller.LeftDrawerOpen && controller.RightDrawerOpen,
                "Uncollected left drawer should still close independently.");
            controller.ToggleLeftDrawer();
            Require(controller.LeftDrawerOpen && controller.RightDrawerOpen,
                "Drawer states must be independent.");
            imageUI.OpenItemChoice(InventoryItemType.PhotoFragment);
            imageUI.InvokeFieldChoiceAction(0);
            Require(!controller.PhotoFragmentCollected, "Inspect acquired photo fragment.");
            imageUI.InvokeFieldChoiceAction(0);
            int ownedCount = InventoryManager.Instance.ItemCount;
            imageUI.OpenItemChoice(InventoryItemType.PhotoFragment);
            Require(!imageUI.IsFieldChoiceOpen && InventoryManager.Instance.ItemCount == ownedCount,
                "Owned field item reopened or duplicated.");
            controller.ToggleLeftDrawer();
            Require(controller.LeftDrawerCompleted && controller.LeftDrawerOpen && controller.RightDrawerOpen,
                "Collected photo drawer must remain open without changing right drawer.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.PhotoFragment),
                "Photo fragment was not added to the inventory.");

            Require(!controller.SubmitDoorPassword("123"), "Wrong door password was accepted.");
            Require(controller.SubmitDoorPassword("736"), "Correct door password was rejected.");
            Require(controller.DoorUnlocked, "Door did not unlock.");

            InventoryManager.Instance.RemoveItem(InventoryItemType.Phone);
            controller.TryExitRoom();
            Require(controller.RoomCleared, "Room clear state was not reached.");
            Require(GameObject.Find("ContinueToRoom2Button") != null,
                "ROOM1 clear overlay did not expose the ROOM2 continuation control.");
            Require(UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Room2.unity") >= 0,
                "Room2 scene is not available in Build Settings for ROOM1 continuation.");

            Debug.Log("[Room1SmokeTest] PASS - Room 1 full state flow completed.");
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
