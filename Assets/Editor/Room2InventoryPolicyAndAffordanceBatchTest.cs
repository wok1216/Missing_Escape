#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class Room2InventoryPolicyAndAffordanceBatchTest
{
    [MenuItem("Tools/Room 2/Run Inventory Policy And Affordance Test")]
    public static void Run()
    {
        int exitCode = 0;
        GameObject inventoryRoot = null;
        try
        {
            CleanupManagers();
            InventoryManager inventory = InventoryManager.GetOrCreate();
            inventoryRoot = inventory.gameObject;
            inventoryRoot.name = "Room2InventoryPolicyAndAffordanceBatchTest_Inventory";
            inventory.Open();
            TestOwnerScopedPresentationPolicy(inventory);
            TestRoom2ViewClearsPhonePolicyOnDestroy(inventory);
            TestRoom2DragTargetAffordancesAndUsbRelease(inventory);
            Debug.Log("[Room2InventoryPolicyAndAffordanceBatchTest] PASS - ROOM2 phone policy and contextual drag affordances verified.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }
        finally
        {
            if (inventoryRoot != null)
                UnityEngine.Object.DestroyImmediate(inventoryRoot);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestOwnerScopedPresentationPolicy(InventoryManager inventory)
    {
        object owner = new object();
        object otherOwner = new object();
        try
        {
            InventoryItemPresentation basePhone = InventoryItemPresentationCatalog.Get(InventoryItemType.Phone);
            Require(basePhone.Action == InventoryCardAction.Use,
                "Base catalog Phone action changed; ROOM1 phone must remain Use.");
            Require(inventory.GetItemPresentation(InventoryItemType.Phone).Action == InventoryCardAction.Use,
                "Inventory policy did not begin from the base Phone action.");

            InventoryItemPresentation room2Phone = new InventoryItemPresentation(
                basePhone.DisplayName, basePhone.ShortDescription, basePhone.DetailDescription, InventoryCardAction.Inspect);
            inventory.SetPresentationOverride(owner, InventoryItemType.Phone, room2Phone);
            Require(InventoryItemPresentationCatalog.Get(InventoryItemType.Phone).Action == InventoryCardAction.Use,
                "Installing an owner policy mutated the global Phone catalog.");
            Require(inventory.GetItemPresentation(InventoryItemType.Phone).Action == InventoryCardAction.Inspect,
                "Owner override did not change the resolved Phone presentation.");
            Require(!inventory.ClearPresentationOverride(otherOwner, InventoryItemType.Phone) &&
                    inventory.GetItemPresentation(InventoryItemType.Phone).Action == InventoryCardAction.Inspect,
                "An unauthorized owner cleared another owner's presentation override.");
            Require(inventory.ClearPresentationOverride(owner, InventoryItemType.Phone) &&
                    inventory.GetItemPresentation(InventoryItemType.Phone).Action == InventoryCardAction.Use,
                "Matching owner clear did not restore the base Phone presentation.");
        }
        finally
        {
            inventory.ClearPresentationOverride(owner, InventoryItemType.Phone);
        }
    }

    private static void TestRoom2ViewClearsPhonePolicyOnDestroy(InventoryManager inventory)
    {
        Room2ImageLibrary library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
        GameObject viewRoot = new GameObject("Room2InventoryPolicyTest_View");
        try
        {
            Require(inventory.AddItemOnce(InventoryItemType.Phone, null), "Setup could not add Phone.");
            Room2GameController controller = new Room2GameController(inventory);
            Room2View view = viewRoot.AddComponent<Room2View>();
            view.Initialize(controller, inventory, library);
            inventory.Open();
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.Phone), "ROOM2 setup could not open owned Phone card.");
            Require(inventory.CurrentCardPresentation.Action == InventoryCardAction.Inspect,
                "ROOM2 Phone card still exposed the ROOM1-only Use action.");
            int usedCount = 0;
            Action<InventoryItemType> countUsed = type => { if (type == InventoryItemType.Phone) usedCount++; };
            inventory.ItemUsed += countUsed;
            inventory.UseCardItem();
            inventory.ItemUsed -= countUsed;
            Require(usedCount == 0, "ROOM2 Phone card executed Use despite the room-owned presentation policy.");
        }
        finally
        {
            InvokeViewOnDestroy(viewRoot.GetComponent<Room2View>());
            UnityEngine.Object.DestroyImmediate(viewRoot);
            Require(inventory.GetItemPresentation(InventoryItemType.Phone).Action == InventoryCardAction.Use,
                "Destroying ROOM2 View did not clear its Phone presentation policy.");
        }
    }

    private static void TestRoom2DragTargetAffordancesAndUsbRelease(InventoryManager inventory)
    {
        Room2ImageLibrary library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
        GameObject viewRoot = new GameObject("Room2AffordanceTest_View");
        try
        {
            Require(inventory.AddItemOnce(InventoryItemType.USB, null), "Setup could not add USB.");
            Require(inventory.AddItemOnce(InventoryItemType.OldMetalHook, null), "Setup could not add hook.");
            Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto1, null), "Setup could not add numbered photo 1.");
            Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto2, null), "Setup could not add numbered photo 2.");
            Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto3, null), "Setup could not add numbered photo 3.");
            Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto4, null), "Setup could not add numbered photo 4.");
            Room2GameController controller = new Room2GameController(inventory);
            Room2View view = viewRoot.AddComponent<Room2View>();
            view.Initialize(controller, inventory, library);

            Require(view.ActivateHotspot("ComputerArea") && view.ActivateHotspot("ComputerCloseup"),
                "Setup could not reach computer closeup.");
            Require(inventory.BeginItemDragFromSlot(1, new Vector2(100f, 100f)), "Real USB drag did not start.");
            view.RefreshDragTargetAffordancesForTesting(inventory.DraggedItemType);
            Require(view.IsDragTargetAffordanceVisible("ComputerUsbTarget"),
                "Active USB drag did not visibly advertise the compatible computer target.");
            Require(!view.IsDragTargetAffordanceVisible("SinkDrainTarget") && !view.IsDragTargetAffordanceVisible("EnlargerPhotoTarget"),
                "USB drag advertised an incompatible or inactive target.");
            Vector2 computerDrop = CenterOf(viewRoot.transform, "Hotspot_ComputerCloseup_ComputerUsbTarget");
            SetRoomPointerGestureBlocked(view, true);
            Require(inventory.ReleaseItemDrag(computerDrop) && controller.Rules.IsMemoAvailable,
                "Releasing on the highlighted USB target did not use the existing drag adapter/controller route.");
            SetRoomPointerGestureBlocked(view, false);
            Require(!inventory.HasItem(InventoryItemType.USB), "USB was not consumed by ROOM2 computer use.");
            Require(!IsControlActive(viewRoot.transform, "Hotspot_ComputerCloseup_ComputerUsbTarget") &&
                    !view.IsDragTargetAffordanceVisible("ComputerUsbTarget"),
                "Successful computer use did not immediately remove the USB target/control/affordance.");
            Require(IsControlActive(viewRoot.transform, "Hotspot_ComputerCloseup_ComputerMemo") &&
                    view.ActivateHotspot("ComputerMemo") && view.MessageText.Contains("X가 죽었을 때"),
                "Computer memo did not remain reopenable after USB consumption.");
            Require(controller.UseItemOnTarget(InventoryItemType.USB, Room2ItemUseTarget.Computer) == ItemUseResult.AlreadyComplete,
                "Completed computer controller request did not report already complete without another USB.");

            view.NavigateBack();
            view.NavigateBack();
            Require(view.ActivateHotspot("SinkArea") && view.ActivateHotspot("SinkCloseup"),
                "Setup could not reach sink closeup.");
            Require(inventory.BeginItemDragFromSlot(1, new Vector2(100f, 100f)), "Real hook drag did not start.");
            view.RefreshDragTargetAffordancesForTesting(inventory.DraggedItemType);
            Require(view.IsDragTargetAffordanceVisible("SinkDrainTarget") && !view.IsDragTargetAffordanceVisible("ComputerUsbTarget"),
                "Hook drag did not advertise only the active sink drain target.");
            Require(inventory.CancelItemDrag(), "Hook drag cleanup failed.");

            Vector2 sinkDrop = CenterOf(viewRoot.transform, "Hotspot_SinkCloseup_SinkDrainTarget");
            SetRoomPointerGestureBlocked(view, true);
            Require(inventory.BeginItemDragFromSlot(0, new Vector2(120f, 120f)) && inventory.ReleaseItemDrag(sinkDrop) &&
                    !controller.Rules.IsSinkDrained && inventory.HasItem(InventoryItemType.Phone) &&
                    view.MessageText == "그 물건으로는 맞지 않는다.",
                "Invalid phone release on sink changed state, consumed the wrong item, or lost the wrong-item refusal message.");
            SetRoomPointerGestureBlocked(view, false);

            Require(controller.CollectHook() == Room2ActionResult.Success, "Setup could not mark the carried hook acquired.");
            SetRoomPointerGestureBlocked(view, true);
            Require(inventory.BeginItemDragFromSlot(1, new Vector2(120f, 120f)) && inventory.ReleaseItemDrag(sinkDrop) &&
                    controller.Rules.IsSinkDrained && inventory.HasItem(InventoryItemType.OldMetalHook),
                "Real carried hook drag did not drain the current sink surface while retaining the hook.");
            SetRoomPointerGestureBlocked(view, false);
            Require(HasExactly(view.ActiveHotspotIds, "SinkPhotos") &&
                    IsControlActive(viewRoot.transform, "Hotspot_SinkCloseup_SinkPhotos") &&
                    !IsControlActive(viewRoot.transform, "Hotspot_SinkCloseup_SinkDrainTarget"),
                "Successful hook drop did not immediately disable the drain control and enable the photo control.");
            Require(inventory.BeginItemDragFromSlot(1, new Vector2(120f, 120f)), "Repeated hook drag did not start.");
            view.RefreshDragTargetAffordancesForTesting(inventory.DraggedItemType);
            Require(!view.IsDragTargetAffordanceVisible("SinkDrainTarget"),
                "Completed sink drain target remained advertised to hook drag.");
            Require(inventory.CancelItemDrag(), "Repeated hook drag cleanup failed.");

            view.NavigateBack();
            Require(view.ActivateHotspot("EnlargerCloseup"), "Setup could not reach enlarger closeup.");
            Require(controller.CollectSinkPhotos() == Room2ActionResult.Success,
                "Setup could not bind carried numbered photos to ROOM2 photo availability.");
            Require(inventory.BeginItemDragFromSlot(2, new Vector2(100f, 100f)), "Real numbered-photo drag did not start.");
            view.RefreshDragTargetAffordancesForTesting(inventory.DraggedItemType);
            Require(view.IsDragTargetAffordanceVisible("EnlargerPhotoTarget") && !view.IsDragTargetAffordanceVisible("SinkDrainTarget"),
                "Numbered photo drag did not advertise only the active enlarger object target.");
            Vector2 enlargerDrop = CenterOf(viewRoot.transform, "Hotspot_EnlargerCloseup_EnlargerPhotoTarget");
            SetRoomPointerGestureBlocked(view, true);
            Require(inventory.ReleaseItemDrag(enlargerDrop) && view.CurrentSurface == Room2ViewSurface.EnlargerReveal &&
                    view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo1 && view.ActiveMappingLabel == string.Empty &&
                    !view.IsEnlargerMagnified && view.IsEnlargeButtonVisible,
                "Real slot drag of Photo1 did not enter the loaded enlarger workspace without reveal.");
            Require(view.ClickEnlargeButtonForTesting() == Room2ActionResult.Success && view.ActiveMappingLabel == "Z=3" &&
                    view.IsEnlargerMagnified,
                "Photo1 mapping appeared without, or failed after, explicit enlargement.");
            SetRoomPointerGestureBlocked(view, false);
            Require(inventory.HasItem(InventoryItemType.SinkPhoto1), "Direct enlarger drop consumed Photo1.");

            Require(inventory.BeginItemDragFromSlot(3, new Vector2(100f, 100f)), "Real Photo2 workspace drag did not start.");
            view.RefreshDragTargetAffordancesForTesting(inventory.DraggedItemType);
            Require(view.IsDragTargetAffordanceVisible("EnlargerWorkspacePhotoTarget") && view.HasBackControl,
                "Workspace did not advertise a live photo target while retaining Back.");
            Vector2 workspaceDrop = CenterOf(viewRoot.transform, "Hotspot_EnlargerReveal_EnlargerWorkspacePhotoTarget");
            int historyDepth = HistoryDepth(view);
            SetRoomPointerGestureBlocked(view, true);
            Require(inventory.ReleaseItemDrag(workspaceDrop) && view.ActiveMappingLabel == string.Empty &&
                    !view.IsEnlargerMagnified && view.IsEnlargeButtonVisible &&
                    view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo2 && HistoryDepth(view) == historyDepth,
                "Real Photo2 workspace drop did not replace the result with loaded state without pushing history.");
            Require(view.ClickEnlargeButtonForTesting() == Room2ActionResult.Success && view.ActiveMappingLabel == "W=4",
                "Photo2 mapping did not wait for explicit enlargement.");
            SetRoomPointerGestureBlocked(view, false);
            Require(inventory.BeginItemDragFromSlot(4, new Vector2(100f, 100f)), "Real Photo3 workspace drag did not start.");
            SetRoomPointerGestureBlocked(view, true);
            bool photo3Released = inventory.ReleaseItemDrag(workspaceDrop);
            SetRoomPointerGestureBlocked(view, false);
            Require(photo3Released && view.ActiveMappingLabel == string.Empty && !view.IsEnlargerMagnified &&
                    view.IsEnlargeButtonVisible && view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo3 &&
                    view.HasBackControl && IsControlActive(viewRoot.transform, "Hotspot_EnlargerReveal_EnlargerWorkspacePhotoTarget"),
                "Real Photo3 workspace drop did not keep the continuous target and Back active in loaded state.");
        }
        finally
        {
            InvokeViewOnDestroy(viewRoot.GetComponent<Room2View>());
            UnityEngine.Object.DestroyImmediate(viewRoot);
        }
    }

    private static void InvokeViewOnDestroy(Room2View view)
    {
        if (view == null)
            return;
        typeof(Room2View).GetMethod("OnDestroy",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(view, null);
    }

    private static void CleanupManagers()
    {
        InventoryManager[] managers = UnityEngine.Object.FindObjectsByType<InventoryManager>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (InventoryManager manager in managers)
            if (manager != null)
                UnityEngine.Object.DestroyImmediate(manager.gameObject);
    }

    private static void SetRoomPointerGestureBlocked(Room2View view, bool value)
    {
        const System.Reflection.BindingFlags flags =
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(Room2View).GetField("roomPointerGestureBlocked", flags).SetValue(view, value);
        if (!value)
            typeof(Room2View).GetMethod("RefreshHotspots", flags).Invoke(view, null);
    }

    private static int HistoryDepth(Room2View view)
    {
        return view.HistoryDepth;
    }

    private static bool IsControlActive(Transform root, string objectName)
    {
        Transform control = FindByName(root, objectName);
        return control != null && control.gameObject.activeSelf;
    }

    private static bool HasExactly(IReadOnlyList<string> actual, params string[] expected)
    {
        if (actual.Count != expected.Length)
            return false;
        HashSet<string> set = new HashSet<string>(actual);
        foreach (string value in expected)
            if (!set.Contains(value))
                return false;
        return true;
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
        if (root.name == objectName)
            return root;
        foreach (Transform child in root)
        {
            Transform found = FindByName(child, objectName);
            if (found != null)
                return found;
        }
        return null;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
