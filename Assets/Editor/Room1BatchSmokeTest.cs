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

            InventoryManager inventoryManager = InventoryManager.Instance;
            Require(inventoryManager is IInventoryAccess,
                "InventoryManager did not implement IInventoryAccess.");
            IInventoryAccess inventory = inventoryManager;

            int itemCountBeforeSeamCheck = inventoryManager.ItemCount;
            int seamItemAddedCount = 0;
            Action<InventoryItemType> countSeamItemAdded = _ => seamItemAddedCount++;
            inventoryManager.ItemAdded += countSeamItemAdded;

            Require(inventory.AddItemOnce(InventoryItemType.TornPiece, null),
                "AddItemOnce did not add an absent item.");
            Require(inventoryManager.ItemCount == itemCountBeforeSeamCheck + 1,
                "AddItemOnce did not increase ItemCount for an absent item.");
            Require(seamItemAddedCount == 1,
                "AddItemOnce did not emit ItemAdded for an absent item.");
            Require(!inventory.AddItemOnce(InventoryItemType.TornPiece, null),
                "AddItemOnce added a duplicate item.");
            Require(inventoryManager.ItemCount == itemCountBeforeSeamCheck + 1,
                "Duplicate AddItemOnce changed ItemCount.");
            Require(seamItemAddedCount == 1,
                "Duplicate AddItemOnce emitted ItemAdded.");

            inventoryManager.ItemAdded -= countSeamItemAdded;

            Require(inventory.TrySelectItem(InventoryItemType.TornPiece),
                "TrySelectItem did not select an existing item.");
            Require(inventory.TryGetSelectedItem(out InventoryItemType selectedType) &&
                    selectedType == InventoryItemType.TornPiece,
                "TryGetSelectedItem did not return the selected item.");

            inventory.ClearSelection();
            Require(!inventory.TryGetSelectedItem(out selectedType),
                "ClearSelection did not clear the selected item.");
            Require(selectedType == default(InventoryItemType),
                "TryGetSelectedItem did not return a safe default without a selection.");
            inventory.ClearSelection();
            Require(!inventory.TryGetSelectedItem(out _),
                "ClearSelection was not idempotent.");

            Require(inventory.TrySelectItem(InventoryItemType.TornPiece),
                "TrySelectItem could not restore the seam-check selection.");
            Require(!inventory.TrySelectItem(InventoryItemType.TornNewspaper),
                "TrySelectItem selected an absent item.");
            Require(inventory.TryGetSelectedItem(out selectedType) &&
                    selectedType == InventoryItemType.TornPiece,
                "Selecting an absent item corrupted the current selection.");
            inventory.ClearSelection();

            Room1ImageNavigationUI imageUI = UnityEngine.Object.FindFirstObjectByType<Room1ImageNavigationUI>();
            Require(imageUI != null,
                "Room1ImageNavigationUI was not created.");
            Require(imageUI.HasMagnifier, "Magnifier UI was not created.");

            controller.OpenDrawer();
            Require(controller.DrawerOpened, "Drawer did not open.");
            controller.CollectUsb();
            Require(inventory.HasItem(InventoryItemType.USB),
                "USB was not added to the inventory.");

            controller.OpenPhone();
            Require(inventory.HasItem(InventoryItemType.Phone),
                "Phone was not added to the inventory.");

            Require(!controller.SubmitPhonePassword("1234"), "Wrong phone password was accepted.");
            Require(controller.SubmitPhonePassword("0004"), "Correct phone password was rejected.");
            Require(controller.PhoneUnlocked, "Phone did not unlock.");

            controller.ReadNewspaper();
            Require(controller.NewspaperRead, "Newspaper clue was not recorded.");
            Require(inventory.HasItem(InventoryItemType.Newspaper),
                "Newspaper was not added to the inventory.");

            controller.UnlockDoorFromPhone();
            Require(controller.DoorUnlocked, "Door did not unlock.");

            controller.TryExitRoom();
            Require(!controller.RoomCleared,
                "Room cleared without the required photo fragment.");

            controller.CollectPhotoFragment();
            Require(inventory.HasItem(InventoryItemType.PhotoFragment),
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
