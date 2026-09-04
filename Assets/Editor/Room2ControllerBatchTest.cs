#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class Room2ControllerBatchTest
{
    [MenuItem("Tools/Room 2/Run Controller Test")]
    public static void Run()
    {
        int exitCode = 0;

        try
        {
            TestRejectsMissingInventory();
            TestSinkPhotoInventoryPresentation();
            TestComputerConsumesUsbAndReopensMemo();
            TestItemTargetsAndRetainedItems();
            TestOneTimeCollectionsAndMappings();
            TestEnlargerWorkspaceState();
            TestKeypadAndOnwardEligibility();
            Debug.Log("[Room2ControllerBatchTest] PASS - ROOM2 controller behaviors completed.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestRejectsMissingInventory()
    {
        bool threw = false;
        try
        {
            _ = new Room2GameController(null);
        }
        catch (ArgumentNullException)
        {
            threw = true;
        }

        Require(threw, "ROOM2 controller silently accepted a missing inventory dependency.");
    }

    private static void TestSinkPhotoInventoryPresentation()
    {
        AssertSinkPhotoPresentation(InventoryItemType.SinkPhoto1, "사진 1");
        AssertSinkPhotoPresentation(InventoryItemType.SinkPhoto2, "사진 2");
        AssertSinkPhotoPresentation(InventoryItemType.SinkPhoto3, "사진 3");
        AssertSinkPhotoPresentation(InventoryItemType.SinkPhoto4, "사진 4");
    }

    private static void TestComputerConsumesUsbAndReopensMemo()
    {
        FakeInventoryAccess inventory = new FakeInventoryAccess();
        Room2GameController controller = new Room2GameController(inventory);

        Require(controller.UseItemOnTarget(InventoryItemType.Phone, Room2ItemUseTarget.Computer) ==
                    ItemUseResult.WrongItem,
            "Computer accepted an unrelated item.");
        Require(controller.UseItemOnTarget(InventoryItemType.USB, Room2ItemUseTarget.Computer) ==
                    ItemUseResult.MissingPrerequisite && !controller.Rules.IsMemoAvailable,
            "Computer accepted a USB that was not actually carried.");
        inventory.AddItemOnce(InventoryItemType.USB, null);
        inventory.AddItemOnce(InventoryItemType.Phone, null);
        inventory.AllowRemoval = false;
        Require(controller.UseItemOnTarget(InventoryItemType.USB, Room2ItemUseTarget.Computer) ==
                    ItemUseResult.MissingPrerequisite && !controller.Rules.IsMemoAvailable &&
                    inventory.HasItem(InventoryItemType.USB),
            "Failed inventory removal left partial memo progress or lost the USB.");
        inventory.AllowRemoval = true;
        Require(controller.UseItemOnTarget(InventoryItemType.USB, Room2ItemUseTarget.Computer) ==
                    ItemUseResult.Success && controller.Rules.IsMemoAvailable,
            "Carried USB did not reveal the computer memo.");
        Require(!inventory.HasItem(InventoryItemType.USB) && inventory.RemoveCount == 1,
            "Successful computer use did not consume exactly one USB inventory entry.");
        Require(inventory.HasItem(InventoryItemType.Phone),
            "Computer USB consumption removed an unrelated inventory item.");
        Require(controller.UseItemOnTarget(InventoryItemType.USB, Room2ItemUseTarget.Computer) ==
                    ItemUseResult.AlreadyComplete && inventory.RemoveCount == 1 && inventory.HasItem(InventoryItemType.Phone),
            "Repeated completed computer request consumed another item or stopped reopening the memo.");
    }

    private static void TestItemTargetsAndRetainedItems()
    {
        FakeInventoryAccess inventory = new FakeInventoryAccess();
        Room2GameController controller = new Room2GameController(inventory);

        Require(controller.TryDrainSinkByHand() == Room2ActionResult.IncorrectInput,
            "Hand use drained the sink.");
        Require(controller.UseItemOnTarget(InventoryItemType.OldMetalHook, Room2ItemUseTarget.Sink) ==
                    ItemUseResult.MissingPrerequisite,
            "Uncarried hook drained the sink.");
        Require(controller.CollectHook() == Room2ActionResult.Success &&
                    inventory.HasItem(InventoryItemType.OldMetalHook),
            "Hook collection did not add the hook once.");
        Require(controller.CollectHook() == Room2ActionResult.AlreadyComplete && inventory.AddCount == 1,
            "Repeated hook collection duplicated the hook.");
        Require(controller.UseItemOnTarget(InventoryItemType.OldMetalHook, Room2ItemUseTarget.Sink) ==
                    ItemUseResult.Success && controller.Rules.IsSinkDrained,
            "Carried hook did not drain the sink.");
        Require(inventory.HasItem(InventoryItemType.OldMetalHook), "Hook was consumed by sink use.");
    }

    private static void TestOneTimeCollectionsAndMappings()
    {
        FakeInventoryAccess inventory = new FakeInventoryAccess();
        Room2GameController controller = new Room2GameController(inventory);

        Require(controller.CollectSinkPhotos() == Room2ActionResult.MissingPrerequisite,
            "Photos were collected before the sink drained.");
        Require(controller.CollectHook() == Room2ActionResult.Success,
            "Photo setup could not collect hook.");
        Require(controller.UseItemOnTarget(InventoryItemType.OldMetalHook, Room2ItemUseTarget.Sink) ==
                    ItemUseResult.Success,
            "Photo setup could not drain sink.");
        Require(controller.CollectSinkPhotos() == Room2ActionResult.Success,
            "Drained sink did not add its photos.");
        Require(inventory.AddCount == 5 && inventory.HasItem(InventoryItemType.SinkPhoto1) &&
                    inventory.HasItem(InventoryItemType.SinkPhoto2) &&
                    inventory.HasItem(InventoryItemType.SinkPhoto3) &&
                    inventory.HasItem(InventoryItemType.SinkPhoto4),
            "Sink collection did not add four distinct photos exactly once.");
        Require(controller.CollectSinkPhotos() == Room2ActionResult.AlreadyComplete && inventory.AddCount == 5,
            "Repeated photo collection duplicated an inventory item.");
        Require(controller.UseItemOnTarget(InventoryItemType.PhotoFragment, Room2ItemUseTarget.Enlarger) ==
                    ItemUseResult.WrongItem,
            "Enlarger accepted an old-photo fragment.");
        AssertPhotoMapping(controller, inventory, InventoryItemType.SinkPhoto1, Room2HiddenMark.X, 1, "X=1");
        AssertPhotoMapping(controller, inventory, InventoryItemType.SinkPhoto2, Room2HiddenMark.Y, 2, "Y=2");
        AssertPhotoMapping(controller, inventory, InventoryItemType.SinkPhoto3, Room2HiddenMark.Z, 3, "Z=3");
        AssertPhotoMapping(controller, inventory, InventoryItemType.SinkPhoto4, Room2HiddenMark.W, 4, "W=4");
        Require(controller.UseItemOnTarget(InventoryItemType.SinkPhoto1, Room2ItemUseTarget.Enlarger) ==
                    ItemUseResult.Success && !controller.EnlargerWorkspace.IsMagnified &&
                    controller.EnlargeLoadedPhoto() == Room2ActionResult.AlreadyComplete,
            "Repeated photo 1 insertion did not reset presentation while preserving idempotent reveal truth.");
        Require(controller.CollectRightOldPhotoPiece() == Room2ActionResult.Success &&
                    inventory.HasItem(InventoryItemType.RightOldPhotoFragment),
            "Right old-photo fragment was not added.");
        Require(controller.CollectRightOldPhotoPiece() == Room2ActionResult.AlreadyComplete,
            "Repeated right fragment collection was not idempotent.");
    }

    private static void TestEnlargerWorkspaceState()
    {
        FakeInventoryAccess inventory = new FakeInventoryAccess();
        Room2GameController controller = new Room2GameController(inventory);

        Require(controller.EnlargerWorkspace.Kind == Room2EnlargerWorkspaceKind.Closed,
            "Enlarger workspace did not begin closed under controller ownership.");
        controller.OpenEnlargerBaseWorkspace();
        Require(controller.EnlargerWorkspace.Kind == Room2EnlargerWorkspaceKind.BaseFloor,
            "Use choice did not enter the controller-owned base floor workspace.");
        Require(!controller.OpenEnlargerPhotoWorkspace(Room2SinkPhoto.Photo1),
            "Controller reopened an unrevealed photo result without Rules reveal truth.");
        controller.CloseEnlargerWorkspace();
        Require(controller.EnlargerWorkspace.Kind == Room2EnlargerWorkspaceKind.Closed,
            "Closing the enlarger workspace was not controller-owned.");

        inventory.AddItemOnce(InventoryItemType.OldMetalHook, null);
        Require(controller.CollectHook() == Room2ActionResult.Success, "Setup could not collect hook.");
        Require(controller.UseItemOnTarget(InventoryItemType.OldMetalHook, Room2ItemUseTarget.Sink) == ItemUseResult.Success,
            "Setup could not drain sink.");
        Require(controller.CollectSinkPhotos() == Room2ActionResult.Success, "Setup could not collect numbered photos.");
        Require(controller.UseItemOnTarget(InventoryItemType.SinkPhoto2, Room2ItemUseTarget.Enlarger) == ItemUseResult.Success &&
                controller.EnlargerWorkspace.Kind == Room2EnlargerWorkspaceKind.Photo2 &&
                controller.EnlargerWorkspace.IsPhotoLoaded && !controller.EnlargerWorkspace.IsMagnified &&
                !controller.Rules.IsPhotoRevealed(Room2SinkPhoto.Photo2),
            "Direct photo drop did not open the matching controller-owned loaded photo workspace without reveal.");
        Require(!controller.TryGetPhotoMapping(InventoryItemType.SinkPhoto2, out _),
            "Photo mapping leaked before the explicit enlarge action.");
        Require(controller.EnlargeLoadedPhoto() == Room2ActionResult.Success &&
                controller.EnlargerWorkspace.IsMagnified && controller.Rules.IsPhotoRevealed(Room2SinkPhoto.Photo2),
            "Explicit enlarge did not reveal the loaded photo through Rules.");
        Require(controller.UseItemOnTarget(InventoryItemType.SinkPhoto3, Room2ItemUseTarget.Enlarger) == ItemUseResult.Success &&
                controller.EnlargerWorkspace.Kind == Room2EnlargerWorkspaceKind.Photo3 && !controller.EnlargerWorkspace.IsMagnified,
            "Workspace replacement did not reset to the controller-owned loaded photo state.");
        Require(controller.UseItemOnTarget(InventoryItemType.SinkPhoto2, Room2ItemUseTarget.Enlarger) == ItemUseResult.Success &&
                controller.EnlargerWorkspace.Kind == Room2EnlargerWorkspaceKind.Photo2 && !controller.EnlargerWorkspace.IsMagnified,
            "Re-dropping an already revealed numbered photo did not require enlargement again.");
        Require(controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto active) && active == Room2SinkPhoto.Photo2,
            "Typed enlarger workspace state did not expose its numbered loaded photo.");
    }

    private static void TestKeypadAndOnwardEligibility()
    {
        FakeInventoryAccess inventory = new FakeInventoryAccess();
        Room2GameController controller = new Room2GameController(inventory);

        Require(controller.SubmitKeypad("0000") == Room2ActionResult.IncorrectInput,
            "Wrong keypad code unlocked the exit.");
        Require(controller.SubmitKeypad("3412") == Room2ActionResult.Success && controller.Rules.IsExitUnlocked,
            "Keypad 3412 did not unlock the exit.");
        Require(controller.CheckOnwardEligibility() == Room2OnwardResult.MissingLeftPiece,
            "Onward gate did not require the real carried left fragment.");
        inventory.AddItemOnce(InventoryItemType.PhotoFragment, null);
        Require(controller.CheckOnwardEligibility() == Room2OnwardResult.MissingRightPiece,
            "Onward gate did not require the real carried right fragment.");
        Require(controller.CollectRightOldPhotoPiece() == Room2ActionResult.Success &&
                    controller.CheckOnwardEligibility() == Room2OnwardResult.Eligible,
            "Both separately carried old-photo fragments did not allow onward eligibility.");
    }

    private static void AssertPhotoMapping(
        Room2GameController controller,
        FakeInventoryAccess inventory,
        InventoryItemType photo,
        Room2HiddenMark expectedHiddenMark,
        int expectedMapping,
        string expectedLabel)
    {
        Require(controller.UseItemOnTarget(photo, Room2ItemUseTarget.Enlarger) == ItemUseResult.Success,
            "Enlarger did not load carried photo " + photo + ".");
        Require(inventory.HasItem(photo), "Enlarger consumed photo " + photo + ".");
        Require(!controller.TryGetPhotoMapping(photo, out _),
            "Enlarger revealed mapping before explicit enlargement for " + photo + ".");
        Require(controller.EnlargeLoadedPhoto() == Room2ActionResult.Success,
            "Explicit enlarge did not reveal carried photo " + photo + ".");
        Require(controller.TryGetPhotoMapping(photo, out int mapping) && mapping == expectedMapping,
            "Revealed visible number was unavailable for reinspection on " + photo + ".");
        Require(controller.TryGetPhotoReveal(photo, out Room2PhotoReveal reveal) &&
                reveal.HiddenMark == expectedHiddenMark && reveal.VisibleNumber == expectedMapping &&
                reveal.HiddenMark + "=" + reveal.VisibleNumber == expectedLabel,
            "Revealed hidden mark and visible number were conflated or mislabeled on " + photo + ".");
    }

    private static void AssertSinkPhotoPresentation(InventoryItemType item, string expectedDisplayName)
    {
        InventoryItemPresentation presentation = InventoryItemPresentationCatalog.Get(item);
        string combined = presentation.DisplayName + "\n" + presentation.ShortDescription + "\n" + presentation.DetailDescription;
        Require(presentation.DisplayName == expectedDisplayName,
            item + " inventory identity did not render as the numbered photo name.");
        Require(!combined.Contains("X") && !combined.Contains("Y") && !combined.Contains("Z") && !combined.Contains("W"),
            item + " inventory presentation leaked hidden enlarger mark text.");
    }

    private sealed class FakeInventoryAccess : IInventoryAccess
    {
        private readonly HashSet<InventoryItemType> items = new HashSet<InventoryItemType>();

        public int AddCount { get; private set; }
        public int RemoveCount { get; private set; }
        public bool AllowRemoval { get; set; } = true;

        public bool HasItem(InventoryItemType type) => items.Contains(type);

        public bool AddItemOnce(InventoryItemType type, Sprite sprite)
        {
            if (!items.Add(type))
                return false;

            AddCount++;
            return true;
        }

        public bool TryRemoveItem(InventoryItemType type)
        {
            if (!AllowRemoval || !items.Remove(type))
                return false;

            RemoveCount++;
            return true;
        }

        public bool TryReplacePair(
            InventoryItemType first,
            InventoryItemType second,
            InventoryItemType replacement,
            Sprite replacementSprite) => false;
        public bool TrySelectItem(InventoryItemType type) => HasItem(type);
        public bool TryGetSelectedItem(out InventoryItemType type)
        {
            type = default(InventoryItemType);
            return false;
        }
        public void ClearSelection() { }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
