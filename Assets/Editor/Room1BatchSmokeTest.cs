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
            Require(InventoryManager.Instance.SlotColumns == 7 && InventoryManager.Instance.SlotRows == 9 &&
                    InventoryManager.Instance.SlotCapacity == 63,
                "ROOM1 baseline 7x9 / 63-slot inventory surface was not created.");
            Require(InventoryManager.Instance.HasDraggableHeader && InventoryManager.Instance.HasCloseButton,
                "ROOM1 baseline draggable header and close button were not created.");
            Require(!InventoryManager.Instance.IsBottomAnchored,
                "Inventory window should use the centered movable ROOM1 baseline layout, not bottom anchoring.");
            InventoryManager.Instance.OpenInventory();
            Require(InventoryManager.Instance.IsOpen,
                "Inventory window could not be opened.");
            InventoryManager.Instance.CloseInventory();
            Require(!InventoryManager.Instance.IsOpen,
                "Inventory window could not be closed.");
            Room1ImageNavigationUI imageUI = UnityEngine.Object.FindFirstObjectByType<Room1ImageNavigationUI>();
            Require(imageUI != null,
                "Room1ImageNavigationUI was not created.");
            Require(imageUI.HasMagnifier, "Magnifier UI was not created.");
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
            controller.CollectUsb();
            Require(InventoryManager.Instance.HasItem(InventoryItemType.USB),
                "USB was not added to the inventory.");
            Require(InventoryManager.Instance.PreviewItem(InventoryItemType.USB),
                "USB inventory preview could not be opened.");
            Require(InventoryManager.Instance.IsItemPreviewOpen,
                "Inventory item preview overlay was not shown.");
            InventoryManager.Instance.CloseItemPreview();
            Require(!InventoryManager.Instance.IsItemPreviewOpen,
                "Inventory item preview overlay did not close.");

            controller.OpenPhone();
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

            controller.ReadNewspaper();
            Require(controller.NewspaperRead, "Newspaper clue was not recorded.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.Newspaper),
                "Newspaper was not added to the inventory.");

            controller.CollectPhotoFragment();
            Require(InventoryManager.Instance.HasItem(InventoryItemType.PhotoFragment),
                "Photo fragment was not added to the inventory.");

            Require(!controller.SubmitDoorPassword("123"), "Wrong door password was accepted.");
            Require(controller.SubmitDoorPassword("736"), "Correct door password was rejected.");
            Require(controller.DoorUnlocked, "Door did not unlock.");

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
