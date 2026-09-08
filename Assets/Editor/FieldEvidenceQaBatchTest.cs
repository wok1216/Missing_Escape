#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class FieldEvidenceQaBatchTest
{
    private sealed class FullInventory : IInventoryAccess
    {
        public int AddAttempts;
        public bool HasItem(InventoryItemType type) => false;
        public bool AddItemOnce(InventoryItemType type, Sprite sprite) { AddAttempts++; return false; }
        public bool TryRemoveItem(InventoryItemType type) => false;
        public bool TryReplacePair(InventoryItemType a, InventoryItemType b, InventoryItemType c, Sprite sprite) => false;
        public bool TrySelectItem(InventoryItemType type) => false;
        public bool TryGetSelectedItem(out InventoryItemType type) { type = default; return false; }
        public void ClearSelection() { }
    }
    public static void Run()
    {
        int code = 0;
        try
        {
            var inventory = new FullInventory();
            var rules = new Room3Rules();
            var state = rules.CaptureSaveState(); state.drawerUnlocked = true; state.drawerOpen = true;
            rules.RestoreSaveState(state);
            using (var controller = new Room3GameController(inventory, rules))
            {
                Require(!controller.HasRequiredCarryover, "Unread notice must not satisfy the existing exit prerequisite.");
                Require(controller.InspectNotice() == Room3ActionResult.Success && rules.IsNoticeInspected,
                    "Notice could not be read directly from the open drawer.");
                Require(controller.HasRequiredCarryover && inventory.AddAttempts == 0,
                    "Reading should satisfy the prerequisite without requiring inventory space.");
                Require(controller.AcquireNotice() == Room3ControllerActionResult.AlreadyComplete && inventory.AddAttempts == 0,
                    "Legacy entry point still tried to acquire the field-only notice.");
                rules.CloseDrawer();
                Require(controller.InspectNotice() == Room3ActionResult.MissingPrerequisite, "Closed drawer allowed field reading.");
                rules.OpenDrawer();
                Require(controller.InspectNotice() == Room3ActionResult.Success, "Read notice disappeared after drawer reopening.");
                var restored = new Room3Rules(); restored.RestoreSaveState(rules.CaptureSaveState());
                Require(restored.IsNoticeInspected && restored.InspectNotice() == Room3ActionResult.Success,
                    "Save round trip lost the field-reading state.");
            }
            var second = new Room2GameController(inventory);
            var library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
            var presentation = new Room2SurfacePresentation(second, library);
            Require(presentation.GetBackground(Room2ViewSurface.ComputerArea) == library.computerAreaDrawerClosed, "Closed drawer background changed.");
            second.ToggleDrawer();
            Require(presentation.GetBackground(Room2ViewSurface.ComputerArea) == library.computerAreaDrawerOpen,
                "Open drawer must use complete artwork rather than a rectangular overlay.");
            second.ToggleDrawer();
            Require(presentation.GetBackground(Room2ViewSurface.ComputerArea) == library.computerAreaDrawerClosed, "Drawer background did not close.");
            var photoObject = new GameObject("PhotoContentCropTest");
            var photoInventory = photoObject.AddComponent<InventoryManager>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            try
            {
                var normalize = typeof(InventoryManager).GetMethod("NormalizeInventoryPhoto", flags);
                var original = library.rightOldPhotoFragmentInventoryInspection;
                var cropped = (Sprite)normalize.Invoke(photoInventory, new object[] { InventoryItemType.RightOldPhotoFragment, original });
                Require(cropped != original && cropped.rect.width < cropped.rect.height && original.rect.width > original.rect.height,
                    "Right-fragment transparent canvas was not removed non-destructively.");
                var left = Resources.Load<Room1ImageLibrary>("Room1ImageLibrary").photoFragmentItem;
                Require(ReferenceEquals(normalize.Invoke(photoInventory, new object[] { InventoryItemType.PhotoFragment, left }), left),
                    "Already-sliced left fragment was cropped again.");
            }
            finally
            {
                typeof(InventoryManager).GetMethod("DisposeInventoryPhotoSprites", flags).Invoke(photoInventory, null);
                UnityEngine.Object.DestroyImmediate(photoObject);
            }
            Debug.Log("[FieldEvidenceQaBatchTest] PASS - field-only repeatable notice, capacity independence, read prerequisite/save state and full drawer background switching. Not visual/input QA.");
        }
        catch (Exception ex) { Debug.LogException(ex); code = 1; }
        EditorApplication.Exit(code);
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
#endif
