#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class InventoryDragBatchTest
{
    [MenuItem("Tools/Inventory/Run Drag Lifecycle Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            TestGenericDragLifecycle();
            TestGenericRemovalSeam();
            TestOutsideNavigationPassthrough();
            TestRoom2AdapterIsOnlyReleaseRoute();
            Debug.Log("[InventoryDragBatchTest] PASS - generic inventory item drag lifecycle and ROOM2 adapter route verified.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestGenericDragLifecycle()
    {
        InventoryManager existing = UnityEngine.Object.FindFirstObjectByType<InventoryManager>();
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);

        GameObject root = new GameObject("InventoryDragBatchTest_Manager");
        InventoryManager inventory = root.AddComponent<InventoryManager>();
        inventory.Open();
        Vector2 panelSize = inventory.PanelSize;
        bool bottomAnchored = inventory.IsBottomAnchored;
        Require(inventory.AddItemOnce(InventoryItemType.USB, null), "Setup could not add occupied slot item.");

        int releaseCount = 0;
        InventoryItemType releasedItem = default(InventoryItemType);
        Vector2 releasedPosition = Vector2.zero;
        inventory.ItemDragReleased += (item, position) =>
        {
            releaseCount++;
            releasedItem = item;
            releasedPosition = position;
        };

        Require(inventory.BeginItemDragFromSlot(5, new Vector2(100f, 100f)) == false,
            "Empty inventory slot started a drag.");
        Require(!inventory.IsDraggingItem && !inventory.DragGhostVisible,
            "Empty slot/no item left a drag ghost active.");
        Require(inventory.BeginItemDragFromSlot(0, new Vector2(100f, 100f)),
            "Occupied slot did not start a drag.");
        Require(inventory.IsDraggingItem && inventory.DragGhostVisible && inventory.DraggedItemType == InventoryItemType.USB,
            "Occupied-slot drag did not expose item identity and visible ghost feedback.");
        Require(inventory.CancelItemDrag() && releaseCount == 0 && inventory.HasItem(InventoryItemType.USB),
            "Cancel emitted a release or lost the carried item.");
        Require(inventory.PanelSize == panelSize && inventory.IsBottomAnchored == bottomAnchored,
            "Inventory panel moved during item drag lifecycle.");

        Require(inventory.BeginItemDragFromSlot(0, new Vector2(120f, 120f)),
            "Occupied slot could not start a second drag.");
        Require(inventory.ReleaseItemDrag(new Vector2(600f, 500f)),
            "Release outside inventory did not complete drag.");
        Require(releaseCount == 1 && inventory.DragReleaseCount == 1 && releasedItem == InventoryItemType.USB && releasedPosition == new Vector2(600f, 500f),
            "Release did not emit exactly one item/release-position event.");
        Require(!inventory.IsDraggingItem && !inventory.DragGhostVisible && inventory.HasItem(InventoryItemType.USB),
            "Released item was consumed or drag ghost stayed visible.");

        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void TestOutsideNavigationPassthrough()
    {
        GameObject root = new GameObject("InventoryBackNavigationTest");
        InventoryManager inventory = root.AddComponent<InventoryManager>();
        try
        {
            inventory.Open();
            Canvas.ForceUpdateCanvases();
            object owner = new object();
            Vector2 outside = new Vector2(-1000f, -1000f);
            inventory.RegisterOutsideNavigation(owner, point => point == outside);
            Require(!inventory.ProcessPointerDown(outside) && inventory.IsOpen && !inventory.ConsumedPointerDownThisFrame,
                "Available outside navigation must retain inventory and leave the pointer-down for the room.");
            inventory.UnregisterOutsideNavigation(owner);
            Require(inventory.ProcessPointerDown(outside) && !inventory.IsOpen && inventory.ConsumedPointerDownThisFrame,
                "Unregistered outside clicks must still dismiss inventory and consume the click.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }

        root = new GameObject("InventoryCoveredNavigationTest");
        inventory = root.AddComponent<InventoryManager>();
        try
        {
            inventory.Open();
            Canvas.ForceUpdateCanvases();
            bool navigationChecked = false;
            inventory.RegisterOutsideNavigation(new object(), point => { navigationChecked = true; return true; });
            RectTransform button = GameObject.Find("InventoryButton").GetComponent<RectTransform>();
            Vector2 covered = RectTransformUtility.WorldToScreenPoint(null, button.TransformPoint(button.rect.center));
            Require(inventory.ProcessPointerDown(covered) && !navigationChecked,
                "Inventory controls must win over navigation behind them.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void TestGenericRemovalSeam()
    {
        InventoryManager existing = UnityEngine.Object.FindFirstObjectByType<InventoryManager>();
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);

        GameObject root = new GameObject("InventoryDragBatchTest_RemoveManager");
        InventoryManager inventory = root.AddComponent<InventoryManager>();
        inventory.Open();
        Require(inventory.AddItemOnce(InventoryItemType.Phone, null), "Setup could not add phone.");
        Require(inventory.AddItemOnce(InventoryItemType.USB, null), "Setup could not add USB.");
        Require(inventory.AddItemOnce(InventoryItemType.Newspaper, null), "Setup could not add newspaper.");

        Require(inventory.OpenCardForOwnedItem(InventoryItemType.USB) &&
                inventory.TryGetSelectedItem(out InventoryItemType selected) && selected == InventoryItemType.USB,
            "Setup could not select/open the USB card before removal.");
        Require(inventory.TryRemoveItem(InventoryItemType.USB), "Present item removal was refused.");
        Require(!inventory.HasItem(InventoryItemType.USB) && inventory.ItemCount == 2,
            "Present item removal did not remove exactly one entry.");
        Require(!inventory.TryGetSelectedItem(out _) && !inventory.IsCardOpen && !inventory.IsDetailOpen,
            "Removing a selected/open card left invalid selection or card state.");
        Require(inventory.TrySelectItem(InventoryItemType.Newspaper),
            "Selection did not repair to surviving shifted entries after removal.");
        Require(!inventory.TryRemoveItem(InventoryItemType.USB), "Absent item removal reported success.");
        Require(inventory.ItemCount == 2 && inventory.HasItem(InventoryItemType.Phone) && inventory.HasItem(InventoryItemType.Newspaper),
            "Absent item removal changed inventory contents.");

        Require(inventory.AddItem(InventoryItemType.USB, null) && inventory.AddItem(InventoryItemType.USB, null),
            "Setup could not create duplicate USB entries for refusal coverage.");
        Require(!inventory.TryRemoveItem(InventoryItemType.USB), "Duplicate item removal was not refused.");
        Require(inventory.ItemCount == 4 && inventory.HasItem(InventoryItemType.USB),
            "Duplicate refusal mutated inventory contents.");

        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void TestRoom2AdapterIsOnlyReleaseRoute()
    {
        InventoryManager existing = UnityEngine.Object.FindFirstObjectByType<InventoryManager>();
        if (existing != null)
            UnityEngine.Object.DestroyImmediate(existing.gameObject);

        Room2ImageLibraryBuilder.Rebuild();
        Room2ImageLibrary library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
        GameObject inventoryRoot = new GameObject("InventoryDragBatchTest_Room2Inventory");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Require(inventory.AddItemOnce(InventoryItemType.USB, null), "Setup could not add the carried USB.");
        Room2GameController controller = new Room2GameController(inventory);
        GameObject viewRoot = new GameObject("InventoryDragBatchTest_Room2View");
        Room2View view = viewRoot.AddComponent<Room2View>();
        view.Initialize(controller, inventory, library);

        Require(view.ActivateHotspot("ComputerArea") && view.ActivateHotspot("ComputerCloseup"),
            "Setup could not reach the computer closeup target.");
        Require(inventory.BeginItemDragFromSlot(0, new Vector2(100f, 100f)) &&
                inventory.ReleaseItemDrag(Vector2.zero) && !controller.Rules.IsMemoAvailable,
            "Invalid real drag release changed ROOM2 state.");

        Vector2 computerDrop = CenterOf(viewRoot.transform, "Hotspot_ComputerCloseup_ComputerUsbTarget");
        SetRoomPointerGestureBlocked(view, true);
        Require(inventory.BeginItemDragFromSlot(0, new Vector2(120f, 120f)) &&
                inventory.ReleaseItemDrag(computerDrop) && controller.Rules.IsMemoAvailable,
            "Inventory release event did not reach the contextual ROOM2 controller request while room clicks were blocked.");
        Require(!inventory.HasItem(InventoryItemType.USB) && inventory.DragReleaseCount == 2,
            "ROOM2 drag did not consume the USB exactly once or emitted the wrong release count.");
        Require(!IsControlActive(viewRoot.transform, "Hotspot_ComputerCloseup_ComputerUsbTarget"),
            "Completed computer USB target remained active after successful consumption.");

        Require(controller.UseItemOnTarget(InventoryItemType.USB, Room2ItemUseTarget.Computer) == ItemUseResult.AlreadyComplete &&
                !inventory.HasItem(InventoryItemType.USB),
            "Repeated completed controller request required or consumed another USB.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(inventoryRoot);
    }

    private static void SetRoomPointerGestureBlocked(Room2View view, bool value)
    {
        typeof(Room2View).GetField("roomPointerGestureBlocked",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(view, value);
    }

    private static bool IsControlActive(Transform root, string objectName)
    {
        Transform control = FindByName(root, objectName);
        return control != null && control.gameObject.activeSelf;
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
