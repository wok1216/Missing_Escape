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
            Room1ImageNavigationUI imageUI = UnityEngine.Object.FindFirstObjectByType<Room1ImageNavigationUI>();
            Require(imageUI != null,
                "Room1ImageNavigationUI was not created.");
            Require(imageUI.HasMagnifier, "Magnifier UI was not created.");

            controller.OpenDrawer();
            Require(controller.DrawerOpened, "Drawer did not open.");
            controller.CollectUsb();
            Require(InventoryManager.Instance.HasItem(InventoryItemType.USB),
                "USB was not added to the inventory.");

            controller.OpenPhone();
            Require(InventoryManager.Instance.HasItem(InventoryItemType.Phone),
                "Phone was not added to the inventory.");

            Require(!controller.SubmitPhonePassword("1234"), "Wrong phone password was accepted.");
            Require(controller.SubmitPhonePassword("0004"), "Correct phone password was rejected.");
            Require(controller.PhoneUnlocked, "Phone did not unlock.");

            controller.ReadNewspaper();
            Require(controller.NewspaperRead, "Newspaper clue was not recorded.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.Newspaper),
                "Newspaper was not added to the inventory.");

            controller.UnlockDoorFromPhone();
            Require(controller.DoorUnlocked, "Door did not unlock.");

            controller.TryExitRoom();
            Require(!controller.RoomCleared,
                "Room cleared without the required photo fragment.");

            controller.CollectPhotoFragment();
            Require(InventoryManager.Instance.HasItem(InventoryItemType.PhotoFragment),
                "Photo fragment was not added to the inventory.");
            Require(controller.PhotoFragmentCollected,
                "Photo fragment collection state was not observable on the controller.");

            int itemCountAfterPhotoCollection = InventoryManager.Instance.ItemCount;
            controller.CollectPhotoFragment();
            Require(InventoryManager.Instance.ItemCount == itemCountAfterPhotoCollection,
                "Collecting the photo fragment twice duplicated the inventory item.");

            controller.TryExitRoom();
            Require(controller.RoomCleared, "Room clear state was not reached with all required items.");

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
