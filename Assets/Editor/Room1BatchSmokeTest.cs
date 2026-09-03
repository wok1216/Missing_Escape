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
            TestFieldItemAcquisitionContract();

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
            TestCompactInventoryPresentation(inventoryManager, inventory);
            TestOutsideInventoryPointerConsumption(imageUI, inventoryManager, inventory);
            TestPhoneAndNewspaperFieldItems(controller, imageUI, inventoryManager, inventory);
            TestDeskDrawerObjects(controller, imageUI, inventoryManager, inventory);
            TestOwnedInventoryActions(controller, imageUI, inventoryManager, inventory);
            TestTornNewspaperCombination(inventoryManager, inventory);

            controller.OpenPhone();
            Require(inventory.HasItem(InventoryItemType.Phone),
                "Phone was not retained in the inventory.");

            Require(!controller.SubmitPhonePassword("1234"), "Wrong phone password was accepted.");
            Require(controller.SubmitPhonePassword("0004"), "Correct phone password was rejected.");
            Require(controller.PhoneUnlocked, "Phone did not unlock.");

            controller.ReadNewspaper();
            Require(controller.NewspaperRead, "Newspaper clue was not recorded.");
            Require(inventory.HasItem(InventoryItemType.Newspaper),
                "Newspaper was not added to the inventory.");

            controller.UnlockDoorFromPhone();
            Require(controller.DoorUnlocked, "Door did not unlock.");

            Require(inventory.HasItem(InventoryItemType.PhotoFragment),
                "Photo fragment acquired through the field UI was not retained in inventory.");
            Require(controller.PhotoFragmentCollected,
                "Photo fragment field UI acquisition was not observable on the controller.");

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

    private static void TestCompactInventoryPresentation(
        InventoryManager inventoryManager,
        IInventoryAccess inventory)
    {
        Require(inventoryManager.SlotCapacity == 16 && inventoryManager.SlotColumns == 8 &&
                inventoryManager.SlotRows == 2,
            "Inventory was not sized as a compact 8x2 continuity inventory.");
        Require(inventoryManager.ReferenceResolution == new Vector2(1536f, 1024f) &&
                inventoryManager.IsBottomAnchored &&
                inventoryManager.PanelSize.y < inventoryManager.ReferenceResolution.y * 0.4f &&
                inventoryManager.PanelSize.x > inventoryManager.PanelSize.y,
            "Inventory did not use compact bottom landscape geometry.");
        Require(inventoryManager.SlotIconsPreserveAspect,
            "Inventory slot icons did not preserve aspect.");

        InventoryItemPresentation phone = InventoryItemPresentationCatalog.Get(InventoryItemType.Phone);
        Require(phone.DisplayName == "휴대전화" && phone.ShortDescription.Contains("잠금") &&
                phone.Action == InventoryCardAction.Use,
            "Phone metadata did not expose the expected Korean identity, description, and Use action.");
        InventoryItemPresentation usb = InventoryItemPresentationCatalog.Get(InventoryItemType.USB);
        Require(usb.DisplayName == "USB" && usb.ShortDescription.Contains("컴퓨터") &&
                usb.Action == InventoryCardAction.Inspect,
            "USB metadata did not describe inspect-only computer use.");
        InventoryItemPresentation photo = InventoryItemPresentationCatalog.Get(InventoryItemType.PhotoFragment);
        Require(photo.DisplayName == "사진 조각" && photo.ShortDescription.Contains("다음 방") &&
                photo.Action == InventoryCardAction.Inspect,
            "Photo fragment metadata did not describe retained later-room inspection.");
        InventoryItemPresentation fallback = InventoryItemPresentationCatalog.Get((InventoryItemType)999);
        Require(fallback.DisplayName == "999" && fallback.ShortDescription.Length > 0 &&
                fallback.DetailDescription.Length > 0 && fallback.Action == InventoryCardAction.Inspect,
            "Unknown inventory metadata did not fall back safely from the enum value.");

        int usedCount = 0;
        Action<InventoryItemType> countUsed = _ => usedCount++;
        inventoryManager.ItemUsed += countUsed;
        int itemCount = inventoryManager.ItemCount;
        inventoryManager.Open();
        Require(inventoryManager.IsOpen && inventoryManager.OpenCardForOwnedItem(InventoryItemType.TornPiece),
            "Owned slot did not open its card.");
        Require(inventoryManager.IsCardOpen && !inventoryManager.IsDetailOpen &&
                inventoryManager.CurrentCardType == InventoryItemType.TornPiece &&
                inventoryManager.CurrentCardPresentation.DisplayName == "신문 조각",
            "Item card did not expose the selected item metadata.");
        Require(inventory.TryGetSelectedItem(out InventoryItemType selected) &&
                selected == InventoryItemType.TornPiece,
            "Opening an item card did not preserve the IInventoryAccess selection.");
        inventoryManager.OpenCardForOwnedItem(InventoryItemType.TornPiece);
        Require(usedCount == 0,
            "Clicking the same selected slot emitted ItemUsed.");
        inventoryManager.CancelCard();
        Require(inventoryManager.IsOpen && !inventoryManager.IsCardOpen &&
                inventoryManager.ItemCount == itemCount && usedCount == 0 &&
                inventory.TryGetSelectedItem(out selected) && selected == InventoryItemType.TornPiece,
            "Card cancel mutated ownership/events or arbitrarily cleared selection.");
        inventoryManager.Close();
        Require(!inventoryManager.IsOpen && !inventoryManager.IsCardOpen &&
                !inventoryManager.IsDetailOpen && inventoryManager.ItemCount == itemCount &&
                usedCount == 0 && inventory.TryGetSelectedItem(out selected) &&
                selected == InventoryItemType.TornPiece,
            "Bag close mutated ownership/events/selection or left transient UI open.");
        inventoryManager.ItemUsed -= countUsed;
        inventory.ClearSelection();
    }

    private static void TestOutsideInventoryPointerConsumption(
        Room1ImageNavigationUI imageUI,
        InventoryManager inventoryManager,
        IInventoryAccess inventory)
    {
        Require(inventory.TrySelectItem(InventoryItemType.TornPiece),
            "Outside-click setup could not select an owned inventory item.");

        int itemCount = inventoryManager.ItemCount;
        int eventCount = 0;
        Action<InventoryItemType> countEvent = _ => eventCount++;
        inventoryManager.ItemAdded += countEvent;
        inventoryManager.ItemCombined += countEvent;
        inventoryManager.ItemUsed += countEvent;

        inventoryManager.Open();
        Vector2 outsidePoint = new Vector2(1f, Mathf.Max(1f, Screen.height - 1f));
        Require(!inventoryManager.IsPointerOverInventory(outsidePoint),
            "Outside-click test point unexpectedly overlapped inventory chrome.");
        Require(inventoryManager.ProcessPointerDown(outsidePoint),
            "Open inventory did not consume an outside pointer-down.");
        Require(!inventoryManager.IsOpen && inventoryManager.ConsumedPointerDownThisFrame,
            "Outside pointer-down did not close inventory and mark the input consumed.");
        Require(imageUI.IsPointerBlockedByInventory(outsidePoint),
            "ROOM1 did not block the consumed outside pointer-down from reaching room hotspots.");
        Require(inventoryManager.ItemCount == itemCount && eventCount == 0 &&
                inventory.TryGetSelectedItem(out InventoryItemType selected) &&
                selected == InventoryItemType.TornPiece,
            "Outside inventory close mutated ownership, events, or selection.");

        inventoryManager.ItemAdded -= countEvent;
        inventoryManager.ItemCombined -= countEvent;
        inventoryManager.ItemUsed -= countEvent;
        inventory.ClearSelection();
    }

    private static void TestPhoneAndNewspaperFieldItems(
        Room1GameController controller,
        Room1ImageNavigationUI imageUI,
        InventoryManager inventoryManager,
        IInventoryAccess inventory)
    {
        Require(imageUI.IsOverviewView && imageUI.PhoneLayerVisible && imageUI.PhoneHotspotEnabled,
            "Overview did not initially show the unowned phone field object and hotspot.");

        int itemCountBeforePhone = inventoryManager.ItemCount;
        imageUI.OpenPhoneChoice();
        Require(imageUI.PhoneChoiceOpen && inventoryManager.ItemCount == itemCountBeforePhone &&
                !inventory.HasItem(InventoryItemType.Phone),
            "Opening the phone choice acquired or used the phone.");
        imageUI.ChoosePhoneInspect();
        Require(imageUI.PhoneInspectOpen && imageUI.PhoneInspectUsesLibrarySprite &&
                inventoryManager.ItemCount == itemCountBeforePhone,
            "Inspecting the phone acquired it or did not bind library.phoneItem.");
        imageUI.ClosePhoneFieldOverlay();
        imageUI.OpenPhoneChoice();
        imageUI.CancelPhoneChoice();
        Require(!imageUI.PhoneChoiceOpen && !imageUI.PhoneInspectOpen &&
                inventoryManager.ItemCount == itemCountBeforePhone,
            "Cancelling the phone interaction mutated ownership.");

        int phoneAddedCount = 0;
        Action<InventoryItemType> countPhoneAdded = type =>
        {
            if (type == InventoryItemType.Phone)
                phoneAddedCount++;
        };
        inventoryManager.ItemAdded += countPhoneAdded;
        imageUI.OpenPhoneChoice();
        imageUI.ChoosePhoneInspect();
        Require(imageUI.ChoosePhoneAcquire() == Room1FieldItemAcquisitionResult.Acquired,
            "Phone UI acquisition did not return Acquired.");
        Require(imageUI.IsOverviewView && !imageUI.PhoneLayerVisible && !imageUI.PhoneHotspotEnabled &&
                inventoryManager.ItemCount == itemCountBeforePhone + 1 && phoneAddedCount == 1,
            "Phone acquisition did not stay in Overview and add exactly one item/event.");
        imageUI.ShowPhone(false);
        imageUI.NavigateBack();
        Require(imageUI.IsOverviewView && !imageUI.PhoneLayerVisible && !imageUI.PhoneHotspotEnabled,
            "An Overview view roundtrip restored the owned phone field object.");

        int itemCountAfterPhone = inventoryManager.ItemCount;
        Require(imageUI.ChoosePhoneAcquire() == Room1FieldItemAcquisitionResult.AlreadyOwned,
            "Repeated phone acquisition did not return AlreadyOwned.");
        int phoneUsedCount = 0;
        Action<InventoryItemType> countPhoneUsed = type =>
        {
            if (type == InventoryItemType.Phone)
                phoneUsedCount++;
        };
        inventoryManager.ItemUsed += countPhoneUsed;
        inventoryManager.Open();
        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.Phone),
            "Owned Phone did not open an inventory card.");
        inventoryManager.UseCardItem();
        Require(imageUI.IsPhoneView && inventoryManager.ItemCount == itemCountAfterPhone &&
                phoneAddedCount == 1 && phoneUsedCount == 1 &&
                !inventoryManager.IsOpen && !inventoryManager.IsCardOpen,
            "Explicit Phone Use did not emit once, retain the Phone, close inventory/card, and open phone UI.");
        inventoryManager.ItemUsed -= countPhoneUsed;
        imageUI.NavigateBack();
        inventoryManager.ItemAdded -= countPhoneAdded;

        imageUI.OpenDesk();
        Require(imageUI.IsDeskView && imageUI.NewspaperLayerVisible && imageUI.NewspaperHotspotEnabled,
            "Desk did not initially show the unowned newspaper field object and hotspot.");

        int itemCountBeforeNewspaper = inventoryManager.ItemCount;
        imageUI.OpenNewspaperChoice();
        Require(imageUI.NewspaperChoiceOpen && !controller.NewspaperRead &&
                inventoryManager.ItemCount == itemCountBeforeNewspaper,
            "Opening the newspaper choice acquired or read it.");
        imageUI.ChooseNewspaperInspect();
        Require(imageUI.NewspaperInspectOpen && imageUI.NewspaperInspectUsesLibrarySprite &&
                !controller.NewspaperRead && inventoryManager.ItemCount == itemCountBeforeNewspaper,
            "Inspecting the newspaper acquired/read it or did not bind library.newspaperItem.");
        imageUI.CloseNewspaperFieldOverlay();
        imageUI.OpenNewspaperChoice();
        imageUI.CancelNewspaperChoice();
        Require(!imageUI.NewspaperChoiceOpen && !imageUI.NewspaperInspectOpen &&
                !controller.NewspaperRead && inventoryManager.ItemCount == itemCountBeforeNewspaper,
            "Cancelling the newspaper interaction mutated ownership or read state.");

        int newspaperAddedCount = 0;
        Action<InventoryItemType> countNewspaperAdded = type =>
        {
            if (type == InventoryItemType.Newspaper)
                newspaperAddedCount++;
        };
        inventoryManager.ItemAdded += countNewspaperAdded;
        imageUI.OpenNewspaperChoice();
        imageUI.ChooseNewspaperInspect();
        Require(imageUI.ChooseNewspaperAcquire() == Room1FieldItemAcquisitionResult.Acquired,
            "Newspaper UI acquisition did not return Acquired.");
        Require(imageUI.IsDeskView && !imageUI.NewspaperLayerVisible &&
                !imageUI.NewspaperHotspotEnabled && !controller.NewspaperRead &&
                inventoryManager.ItemCount == itemCountBeforeNewspaper + 1 && newspaperAddedCount == 1,
            "Newspaper acquisition changed view/read state or did not add exactly one item/event.");
        imageUI.ShowPhone(false);
        imageUI.NavigateBack();
        Require(imageUI.IsDeskView && !imageUI.NewspaperLayerVisible &&
                !imageUI.NewspaperHotspotEnabled && !controller.NewspaperRead,
            "A Desk view roundtrip restored the owned newspaper or marked it read.");

        int itemCountAfterNewspaper = inventoryManager.ItemCount;
        Require(imageUI.ChooseNewspaperAcquire() == Room1FieldItemAcquisitionResult.AlreadyOwned,
            "Repeated newspaper acquisition did not return AlreadyOwned.");
        int newspaperUsedCount = 0;
        Action<InventoryItemType> countNewspaperUsed = type =>
        {
            if (type == InventoryItemType.Newspaper)
                newspaperUsedCount++;
        };
        inventoryManager.ItemUsed += countNewspaperUsed;
        inventoryManager.Open();
        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.Newspaper),
            "Owned Newspaper did not reopen an inventory card.");
        inventoryManager.ConfirmCard();
        Require(controller.NewspaperRead && imageUI.IsNewspaperView &&
                inventoryManager.ItemCount == itemCountAfterNewspaper && newspaperAddedCount == 1 &&
                newspaperUsedCount == 1 && inventory.HasItem(InventoryItemType.Newspaper),
            "Newspaper confirm did not read once and retain the reopenable item.");
        imageUI.NavigateBack();
        inventoryManager.Open();
        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.Newspaper),
            "Read Newspaper could not be reopened.");
        inventoryManager.CancelCard();
        inventoryManager.Close();
        inventoryManager.ItemUsed -= countNewspaperUsed;
        imageUI.NavigateBack();
        inventoryManager.ItemAdded -= countNewspaperAdded;
    }

    private static void TestDeskDrawerObjects(
        Room1GameController controller,
        Room1ImageNavigationUI imageUI,
        InventoryManager inventoryManager,
        IInventoryAccess inventory)
    {
        Require(!controller.LeftDrawerOpen && !controller.RightDrawerOpen,
            "Desk drawers did not start independently closed.");
        Require(!imageUI.LeftDrawerLayerVisible && !imageUI.RightDrawerLayerVisible &&
                !imageUI.PhotoFragmentLayerVisible && !imageUI.UsbLayerVisible,
            "A drawer or item layer was visible before Desk entry.");

        imageUI.OpenDesk();
        Require(imageUI.IsDeskView, "Desk navigation seam did not enter Desk.");
        Require(!imageUI.LeftDrawerLayerVisible && !imageUI.RightDrawerLayerVisible &&
                !imageUI.PhotoFragmentLayerVisible && !imageUI.UsbLayerVisible,
            "Closed Desk showed an open drawer or item layer.");

        imageUI.ToggleLeftDrawer();
        Require(controller.LeftDrawerOpen && !controller.RightDrawerOpen,
            "Opening the left drawer changed the right drawer state.");
        Require(imageUI.LeftDrawerLayerVisible && !imageUI.RightDrawerLayerVisible &&
                imageUI.PhotoFragmentLayerVisible && imageUI.PhotoFragmentHotspotEnabled,
            "Opening the left drawer did not show only its photo-fragment object.");

        imageUI.ToggleRightDrawer();
        Require(controller.LeftDrawerOpen && controller.RightDrawerOpen,
            "Both Desk drawers could not remain open together.");
        Require(imageUI.LeftDrawerLayerVisible && imageUI.RightDrawerLayerVisible &&
                imageUI.PhotoFragmentLayerVisible && imageUI.UsbLayerVisible &&
                imageUI.UsbHotspotEnabled,
            "Opening the right drawer did not reconstruct both open drawer layers and items.");

        imageUI.ToggleLeftDrawer();
        Require(!controller.LeftDrawerOpen && controller.RightDrawerOpen,
            "Closing the left drawer changed the right drawer state.");
        Require(!imageUI.LeftDrawerLayerVisible && imageUI.RightDrawerLayerVisible &&
                !imageUI.PhotoFragmentLayerVisible && !imageUI.PhotoFragmentHotspotEnabled,
            "Closing the left drawer left its photo object available.");

        imageUI.ToggleLeftDrawer();
        imageUI.ShowPhone(false);
        Require(controller.LeftDrawerOpen && controller.RightDrawerOpen,
            "Changing viewpoint mutated a drawer state.");
        Require(!imageUI.LeftDrawerLayerVisible && !imageUI.RightDrawerLayerVisible,
            "Drawer layers remained visible away from Desk.");
        imageUI.NavigateBack();
        Require(imageUI.IsDeskView && imageUI.LeftDrawerLayerVisible && imageUI.RightDrawerLayerVisible &&
                imageUI.PhotoFragmentLayerVisible && imageUI.UsbLayerVisible,
            "Returning to Desk did not reconstruct persistent drawer and item layers.");

        controller.TryExitRoom();
        Require(!controller.RoomCleared,
            "Room cleared before all required field items were acquired.");

        int itemCountBeforeChoice = inventoryManager.ItemCount;
        imageUI.OpenPhotoFragmentChoice();
        imageUI.ChoosePhotoFragmentInspect();
        Require(imageUI.PhotoFragmentInspectOpen && inventoryManager.ItemCount == itemCountBeforeChoice,
            "Inspecting the photo fragment acquired it.");
        imageUI.ClosePhotoFragmentFieldOverlay();
        imageUI.OpenPhotoFragmentChoice();
        imageUI.CancelPhotoFragmentChoice();
        Require(!imageUI.PhotoFragmentChoiceOpen && !imageUI.PhotoFragmentInspectOpen &&
                inventoryManager.ItemCount == itemCountBeforeChoice,
            "Cancelling the photo fragment interaction mutated ownership.");

        int photoAddedCount = 0;
        Action<InventoryItemType> countPhotoAdded = type =>
        {
            if (type == InventoryItemType.PhotoFragment)
                photoAddedCount++;
        };
        inventoryManager.ItemAdded += countPhotoAdded;
        imageUI.OpenPhotoFragmentChoice();
        imageUI.ChoosePhotoFragmentInspect();
        Require(imageUI.ChoosePhotoFragmentAcquire() == Room1FieldItemAcquisitionResult.Acquired,
            "Photo fragment UI acquisition did not return Acquired.");
        Require(controller.LeftDrawerOpen && controller.RightDrawerOpen &&
                !imageUI.PhotoFragmentLayerVisible && !imageUI.PhotoFragmentHotspotEnabled &&
                imageUI.UsbLayerVisible,
            "Photo acquisition changed drawer state or the right drawer item.");
        Require(inventoryManager.ItemCount == itemCountBeforeChoice + 1 && photoAddedCount == 1,
            "Photo fragment acquisition did not add exactly one item/event.");
        imageUI.ToggleLeftDrawer();
        imageUI.ToggleLeftDrawer();
        Require(controller.LeftDrawerOpen && !imageUI.PhotoFragmentLayerVisible,
            "Closing and reopening the left drawer restored an owned photo fragment.");
        int itemCountAfterPhoto = inventoryManager.ItemCount;
        Require(imageUI.ChoosePhotoFragmentAcquire() == Room1FieldItemAcquisitionResult.AlreadyOwned,
            "Repeated photo fragment acquisition did not return AlreadyOwned.");
        Require(inventoryManager.ItemCount == itemCountAfterPhoto && photoAddedCount == 1,
            "Repeated photo fragment acquisition duplicated the item or ItemAdded event.");

        int itemCountBeforeUsbChoice = inventoryManager.ItemCount;
        imageUI.OpenUsbChoice();
        Require(imageUI.UsbChoiceOpen && imageUI.IsDeskView &&
                inventoryManager.ItemCount == itemCountBeforeUsbChoice &&
                !inventory.HasItem(InventoryItemType.USB),
            "Opening the USB choice acquired it or navigated away from Desk.");
        imageUI.ChooseUsbInspect();
        Require(imageUI.UsbInspectOpen && imageUI.UsbInspectUsesLibrarySprite &&
                inventoryManager.ItemCount == itemCountBeforeUsbChoice,
            "Inspecting the USB acquired it or did not use library.usbItem.");
        imageUI.CloseUsbFieldOverlay();
        Require(!imageUI.UsbChoiceOpen && !imageUI.UsbInspectOpen &&
                inventoryManager.ItemCount == itemCountBeforeUsbChoice,
            "Closing USB inspect mutated ownership.");
        imageUI.OpenUsbChoice();
        imageUI.CancelUsbChoice();
        Require(!imageUI.UsbChoiceOpen && !imageUI.UsbInspectOpen &&
                inventoryManager.ItemCount == itemCountBeforeUsbChoice,
            "Cancelling the USB choice mutated ownership.");

        imageUI.OpenUsbChoice();
        imageUI.ShowPhone(false);
        Require(!imageUI.UsbChoiceOpen && !imageUI.UsbInspectOpen &&
                controller.LeftDrawerOpen && controller.RightDrawerOpen,
            "A viewpoint change did not close the USB overlay or mutated drawer state.");
        imageUI.NavigateBack();
        Require(imageUI.IsDeskView && imageUI.UsbLayerVisible && imageUI.UsbHotspotEnabled,
            "Returning to Desk after closing the USB overlay did not restore the unowned USB.");

        int usbAddedCount = 0;
        Action<InventoryItemType> countUsbAdded = type =>
        {
            if (type == InventoryItemType.USB)
                usbAddedCount++;
        };
        inventoryManager.ItemAdded += countUsbAdded;
        imageUI.OpenUsbChoice();
        imageUI.ChooseUsbInspect();
        Require(imageUI.ChooseUsbAcquire() == Room1FieldItemAcquisitionResult.Acquired,
            "USB detail acquisition did not return Acquired.");
        Require(imageUI.IsDeskView && controller.LeftDrawerOpen && controller.RightDrawerOpen &&
                imageUI.LeftDrawerLayerVisible && imageUI.RightDrawerLayerVisible &&
                !imageUI.UsbLayerVisible && !imageUI.UsbHotspotEnabled,
            "USB acquisition navigated away, changed drawer state, or left its field object available.");
        Require(inventoryManager.ItemCount == itemCountBeforeUsbChoice + 1 && usbAddedCount == 1 &&
                inventory.HasItem(InventoryItemType.USB),
            "USB acquisition did not add exactly one item/event.");
        int itemCountAfterUsb = inventoryManager.ItemCount;
        Require(imageUI.ChooseUsbAcquire() == Room1FieldItemAcquisitionResult.AlreadyOwned,
            "Repeated USB acquisition did not return AlreadyOwned.");
        Require(inventoryManager.ItemCount == itemCountAfterUsb && usbAddedCount == 1,
            "Repeated USB acquisition duplicated the item or ItemAdded event.");
        inventoryManager.ItemAdded -= countUsbAdded;

        imageUI.ToggleRightDrawer();
        Require(controller.LeftDrawerOpen && !controller.RightDrawerOpen,
            "Closing the right drawer changed the left drawer state.");
        Require(imageUI.LeftDrawerLayerVisible && !imageUI.RightDrawerLayerVisible,
            "Closing the right drawer changed the left drawer presentation.");
        imageUI.ToggleRightDrawer();
        Require(controller.LeftDrawerOpen && controller.RightDrawerOpen &&
                !imageUI.UsbLayerVisible && !imageUI.UsbHotspotEnabled,
            "Closing and reopening the right drawer restored an owned USB.");

        controller.OpenDrawer();
        Require(controller.DrawerOpened && controller.RightDrawerOpen && controller.LeftDrawerOpen,
            "OpenDrawer compatibility did not represent only the right/USB drawer.");
        Require(imageUI.RightDrawerLayerVisible && !imageUI.UsbLayerVisible,
            "SetDrawerOpened compatibility did not refresh the owned USB drawer layer.");

        inventoryManager.ItemAdded -= countPhotoAdded;
    }

    private static void TestOwnedInventoryActions(
        Room1GameController controller,
        Room1ImageNavigationUI imageUI,
        InventoryManager inventoryManager,
        IInventoryAccess inventory)
    {
        Require(inventoryManager.GetSlotDisplayName(InventoryItemType.PhotoFragment) == "사진 조각",
            "Null-sprite PhotoFragment slot did not retain its short display name fallback.");

        int usedCount = 0;
        Action<InventoryItemType> countUsed = _ => usedCount++;
        inventoryManager.ItemUsed += countUsed;
        int itemCount = inventoryManager.ItemCount;

        inventoryManager.Open();
        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.USB),
            "Owned USB card did not open.");
        inventoryManager.ConfirmCard();
        Require(inventoryManager.IsDetailOpen && !inventoryManager.IsCardOpen && usedCount == 0 &&
                !controller.RoomCleared && inventoryManager.ItemCount == itemCount,
            "USB confirm emitted ItemUsed, fabricated progress, or mutated ownership.");
        inventoryManager.BackFromDetail();
        Require(inventoryManager.IsCardOpen && inventoryManager.CurrentCardType == InventoryItemType.USB,
            "Detail back did not return to the USB card.");
        inventoryManager.CancelCard();

        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.PhotoFragment),
            "Owned PhotoFragment card did not open.");
        InventoryItemPresentation hover = inventoryManager.ShowHover(InventoryItemType.PhotoFragment);
        Require(inventoryManager.IsHoverVisible && hover.DisplayName == "사진 조각" &&
                hover.ShortDescription.Contains("다음 방"),
            "Occupied-slot hover did not expose known name and one-line description.");
        inventoryManager.ClearHover();
        Require(!inventoryManager.IsHoverVisible,
            "Leaving an occupied slot did not clear hover metadata.");
        inventoryManager.ConfirmCard();
        Require(inventoryManager.IsDetailOpen && usedCount == 0 && !controller.RoomCleared &&
                inventoryManager.ItemCount == itemCount,
            "PhotoFragment confirm emitted ItemUsed, fabricated progress, or mutated ownership.");
        inventoryManager.Close();
        Require(inventory.HasItem(InventoryItemType.USB) &&
                inventory.HasItem(InventoryItemType.PhotoFragment),
            "Inspect-only inventory actions removed an owned item.");
        inventoryManager.ItemUsed -= countUsed;
    }

    private static void TestTornNewspaperCombination(
        InventoryManager inventoryManager,
        IInventoryAccess inventory)
    {
        Require(inventory.AddItemOnce(InventoryItemType.TornNewspaper, null),
            "Torn newspaper setup item was not added.");
        int combinedCount = 0;
        Action<InventoryItemType> countCombined = type =>
        {
            if (type == InventoryItemType.WholeNewspaper)
                combinedCount++;
        };
        inventoryManager.ItemCombined += countCombined;
        inventoryManager.Open();
        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.TornPiece),
            "Torn piece could not be selected for combination.");
        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.TornNewspaper),
            "Torn newspaper could not be clicked for combination.");
        Require(combinedCount == 1 && inventory.HasItem(InventoryItemType.WholeNewspaper) &&
                !inventory.HasItem(InventoryItemType.TornPiece) &&
                !inventory.HasItem(InventoryItemType.TornNewspaper),
            "Torn newspaper pieces did not combine exactly once into WholeNewspaper.");
        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.WholeNewspaper),
            "Combined newspaper card could not be opened.");
        Require(combinedCount == 1,
            "Opening the combined newspaper duplicated combination.");
        int wholeNewspaperUsedCount = 0;
        Action<InventoryItemType> countWholeNewspaperUsed = type =>
        {
            if (type == InventoryItemType.WholeNewspaper)
                wholeNewspaperUsedCount++;
        };
        inventoryManager.ItemUsed += countWholeNewspaperUsed;
        inventoryManager.ConfirmCard();
        Require(wholeNewspaperUsedCount == 1 && inventory.HasItem(InventoryItemType.WholeNewspaper),
            "WholeNewspaper confirm did not read once and retain the item.");
        Require(inventoryManager.OpenCardForOwnedItem(InventoryItemType.WholeNewspaper),
            "Read WholeNewspaper could not be reopened.");
        inventoryManager.Close();
        inventoryManager.ItemUsed -= countWholeNewspaperUsed;
        inventoryManager.ItemCombined -= countCombined;
    }

    private static void TestFieldItemAcquisitionContract()
    {
        FakeInventoryAccess acquiredInventory = new FakeInventoryAccess();
        Room1FieldItemAcquisitionResult acquired = Room1FieldItemAcquisition.Acquire(
            acquiredInventory, InventoryItemType.USB, null);
        Require(acquired == Room1FieldItemAcquisitionResult.Acquired,
            "An absent item accepted by inventory did not return Acquired.");
        Require(acquiredInventory.AddItemOnceCallCount == 1,
            "Successful acquisition did not call AddItemOnce exactly once.");
        Require(acquiredInventory.MutationCount == 1 &&
                acquiredInventory.HasItem(InventoryItemType.USB),
            "Successful acquisition did not create exactly one ownership mutation.");

        Room1FieldItemAcquisitionResult repeated = Room1FieldItemAcquisition.Acquire(
            acquiredInventory, InventoryItemType.USB, null);
        Require(repeated == Room1FieldItemAcquisitionResult.AlreadyOwned,
            "Repeated acquisition did not return AlreadyOwned.");
        Require(acquiredInventory.AddItemOnceCallCount == 1,
            "Repeated acquisition called AddItemOnce.");
        Require(acquiredInventory.MutationCount == 1,
            "Repeated acquisition created a duplicate event-equivalent mutation.");

        FakeInventoryAccess ownedInventory = new FakeInventoryAccess(InventoryItemType.Phone);
        Room1FieldItemAcquisitionResult owned = Room1FieldItemAcquisition.Acquire(
            ownedInventory, InventoryItemType.Phone, null);
        Require(owned == Room1FieldItemAcquisitionResult.AlreadyOwned,
            "Pre-owned item did not return AlreadyOwned.");
        Require(ownedInventory.AddItemOnceCallCount == 0 && ownedInventory.MutationCount == 0,
            "Pre-owned item attempted or fabricated an inventory mutation.");

        FakeInventoryAccess rejectedInventory = new FakeInventoryAccess
        {
            AddSucceeds = false
        };
        Room1FieldItemAcquisitionResult rejected = Room1FieldItemAcquisition.Acquire(
            rejectedInventory, InventoryItemType.Newspaper, null);
        Require(rejected == Room1FieldItemAcquisitionResult.Rejected,
            "Failed add without ownership did not return Rejected.");
        Require(rejectedInventory.AddItemOnceCallCount == 1 &&
                rejectedInventory.MutationCount == 0 &&
                !rejectedInventory.HasItem(InventoryItemType.Newspaper),
            "Rejected acquisition changed or fabricated ownership.");

        FakeInventoryAccess reconciledInventory = new FakeInventoryAccess
        {
            AddSucceeds = false,
            OwnOnFailedAdd = true
        };
        Room1FieldItemAcquisitionResult reconciled = Room1FieldItemAcquisition.Acquire(
            reconciledInventory, InventoryItemType.PhotoFragment, null);
        Require(reconciled == Room1FieldItemAcquisitionResult.AlreadyOwned,
            "Ownership established during a failed add was not reconciled as AlreadyOwned.");
        Require(reconciledInventory.AddItemOnceCallCount == 1 &&
                reconciledInventory.MutationCount == 1 &&
                reconciledInventory.HasItem(InventoryItemType.PhotoFragment),
            "Failed-add ownership reconciliation did not preserve the real inventory state.");

        Room1FieldItemAcquisitionResult nullInventory = Room1FieldItemAcquisition.Acquire(
            null, InventoryItemType.USB, null);
        Require(nullInventory == Room1FieldItemAcquisitionResult.Rejected,
            "Null inventory did not return Rejected.");
    }

    private sealed class FakeInventoryAccess : IInventoryAccess
    {
        private bool ownsItem;
        private InventoryItemType ownedType;

        public FakeInventoryAccess()
        {
        }

        public FakeInventoryAccess(InventoryItemType initiallyOwnedType)
        {
            ownsItem = true;
            ownedType = initiallyOwnedType;
        }

        public bool AddSucceeds { get; set; } = true;
        public bool OwnOnFailedAdd { get; set; }
        public int AddItemOnceCallCount { get; private set; }
        public int MutationCount { get; private set; }

        public bool HasItem(InventoryItemType type)
        {
            return ownsItem && ownedType == type;
        }

        public bool AddItemOnce(InventoryItemType type, Sprite sprite)
        {
            AddItemOnceCallCount++;

            if (AddSucceeds || OwnOnFailedAdd)
            {
                ownsItem = true;
                ownedType = type;
                MutationCount++;
            }

            return AddSucceeds;
        }

        public bool TryRemoveItem(InventoryItemType type)
        {
            if (!HasItem(type))
                return false;

            ownsItem = false;
            MutationCount++;
            return true;
        }

        public bool TryReplacePair(
            InventoryItemType first,
            InventoryItemType second,
            InventoryItemType replacement,
            Sprite replacementSprite)
        {
            return false;
        }

        public bool TrySelectItem(InventoryItemType type)
        {
            return false;
        }

        public bool TryGetSelectedItem(out InventoryItemType type)
        {
            type = default(InventoryItemType);
            return false;
        }

        public void ClearSelection()
        {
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
