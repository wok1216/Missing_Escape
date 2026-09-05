#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class Room3OldPhotoBatchTest
{
    [MenuItem("Tools/Room 3/Run Old Photo Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            RunAssertionsOnly();
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    public static void RunAssertionsOnly()
    {
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyPreDiscoveryCombinationFallbackBothOrders();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyPostDiscoveryCombinationEventOrderingAndRetention();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyAlbumCutoutDragPlacementAndGazeGate();
        Debug.Log("[Room3OldPhotoBatchTest] PASS - ROOM3 old-photo combination, cut-out placement, and gaze clue path verified.");
    }

    private static void VerifyPreDiscoveryCombinationFallbackBothOrders()
    {
        VerifyPreDiscoveryOrder(InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment);
        VerifyPreDiscoveryOrder(InventoryItemType.RightOldPhotoFragment, InventoryItemType.PhotoFragment);
    }

    private static void VerifyPreDiscoveryOrder(InventoryItemType first, InventoryItemType second)
    {
        GameObject inventoryRoot = new GameObject("Room3OldPhoto_PreDiscoveryInventory");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Room3GameController controller = new Room3GameController(inventory);
        int combinedEvents = 0;
        inventory.ItemCombined += _ => combinedEvents++;

        Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Could not add left photo.");
        Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Could not add right photo.");
        Require(inventory.OpenCardForOwnedItem(first), "Could not select first old-photo piece pre-discovery.");
        Require(inventory.OpenCardForOwnedItem(second), "Could not select second old-photo piece pre-discovery.");
        Require(inventory.HasItem(InventoryItemType.PhotoFragment) && inventory.HasItem(InventoryItemType.RightOldPhotoFragment) &&
                !inventory.HasItem(InventoryItemType.CombinedOldPhoto) && inventory.ItemCount == 2,
            "Pre-discovery selection combined, lost, or fabricated old-photo items.");
        Require(combinedEvents == 0 && !controller.Rules.IsCombinedPhotoCreated && !controller.Rules.IsCutOutDiscovered,
            "Pre-discovery selection emitted combination event or mutated Rules.");
        Require(inventory.IsCardOpen, "Refused pre-discovery pair did not fall back to ordinary second-card selection.");

        UnityEngine.Object.DestroyImmediate(inventoryRoot);
    }

    private static void VerifyPostDiscoveryCombinationEventOrderingAndRetention()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        Sprite replacement = MakeSprite("combined-old-photo", Color.yellow);
        library.combinedOldPhotoItem = replacement;

        GameObject inventoryRoot = new GameObject("Room3OldPhoto_PostDiscoveryInventory");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Room3GameController controller = new Room3GameController(inventory, null, library.InventorySpriteFor);
        UnlockCabinetAndInspectAlbum(controller);

        Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Could not add left photo.");
        Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Could not add right photo.");
        Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto1, null), "Could not add sink photo.");
        Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto4, null), "Could not add sink photo 4.");
        Require(inventory.AddItemOnce(InventoryItemType.Phone, null), "Could not add unrelated item.");

        int combinedEvents = 0;
        bool rulesSyncedAtEvent = false;
        InventoryItemType combinedType = default(InventoryItemType);
        inventory.ItemCombined += type =>
        {
            combinedEvents++;
            combinedType = type;
            rulesSyncedAtEvent = controller.Rules.IsCombinedPhotoCreated;
        };

        Require(inventory.OpenCardForOwnedItem(InventoryItemType.SinkPhoto1), "Could not select sink photo.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.RightOldPhotoFragment), "Could not select right after sink.");
        Require(combinedEvents == 0 && inventory.HasItem(InventoryItemType.SinkPhoto1) && inventory.HasItem(InventoryItemType.RightOldPhotoFragment),
            "Sink photo substituted into old-photo combination.");
        inventory.ClearSelection();

        Require(inventory.OpenCardForOwnedItem(InventoryItemType.PhotoFragment), "Could not select left photo.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.RightOldPhotoFragment), "Could not select right photo for valid combination.");
        Require(combinedEvents == 1 && combinedType == InventoryItemType.CombinedOldPhoto && rulesSyncedAtEvent,
            "Valid combination did not emit exactly once with Rules already synchronized.");
        Require(inventory.ItemCount == 4 && inventory.HasItem(InventoryItemType.CombinedOldPhoto) &&
                !inventory.HasItem(InventoryItemType.PhotoFragment) && !inventory.HasItem(InventoryItemType.RightOldPhotoFragment) &&
                inventory.HasItem(InventoryItemType.SinkPhoto1) && inventory.HasItem(InventoryItemType.SinkPhoto4) && inventory.HasItem(InventoryItemType.Phone),
            "Valid combination did not replace exactly the two actual pieces and retain unrelated/sink items.");
        Require(HasVisibleSprite(inventoryRoot.transform, replacement),
            "CombinedOldPhoto did not receive the controller-supplied replacement sprite in the public inventory UI.");

        Require(!inventory.OpenCardForOwnedItem(InventoryItemType.PhotoFragment), "Removed left photo could still be selected.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.CombinedOldPhoto), "Combined photo could not be selected after combination.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.Phone), "Could not select unrelated item after combination.");
        Require(combinedEvents == 1, "Failure/duplicate selection emitted an extra combination event.");

        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void VerifyAlbumCutoutDragPlacementAndGazeGate()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.activityAlbumEmpty = MakeSprite("activity-album-empty", Color.gray);
        library.activityAlbumPhotoPlaced = MakeSprite("activity-album-photo-placed", Color.green);
        library.combinedOldPhotoItem = MakeSprite("combined-old-photo", Color.yellow);
        library.centerWall = MakeSprite("center", Color.blue);

        GameObject inventoryRoot = new GameObject("Room3OldPhoto_DragInventory");
        GameObject viewRoot = new GameObject("Room3OldPhoto_View");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Room3GameController controller = new Room3GameController(inventory, null, library.InventorySpriteFor);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, inventory, library);

        Require(view.RequestNavigate(Room3ViewSurface.ActivityAlbum), "Could not navigate directly to ActivityAlbum for inactive-target check.");
        Require(!view.IsAlbumCutoutTargetActive && !view.IsCompletedPhotoHotspotAvailable && !view.IsGazeClueVisible,
            "Album cut-out/completed-photo affordances were active before discovery/placement.");

        UnlockCabinetAndInspectAlbum(controller);
        view.Refresh();
        Require(view.CurrentBackgroundSprite == library.activityAlbumEmpty, "Album did not use empty cut-out art before placement.");
        Require(view.IsAlbumCutoutTargetActive && !view.IsCompletedPhotoHotspotAvailable, "Discovered cut-out target inactive or completed photo prematurely active.");
        RectTransform albumArea = view.GetHotspotRect("ActivityAlbumInvestigation");
        RectTransform completedPhotoArea = view.GetHotspotRect("CompletedPhotoHotspot");
        Require(albumArea != null && completedPhotoArea != null && albumArea.anchorMin == completedPhotoArea.anchorMin &&
                albumArea.anchorMax == completedPhotoArea.anchorMax,
            "Album investigation, photo drop, and completed-photo inspection did not share one image-aligned area.");
        view.RefreshDragTargetAffordancesForTesting(InventoryItemType.PhotoFragment);
        Require(!view.IsAlbumCutoutTargetHighlighted, "Separate old-photo piece highlighted the cut-out.");
        view.RefreshDragTargetAffordancesForTesting(InventoryItemType.SinkPhoto2);
        Require(!view.IsAlbumCutoutTargetHighlighted, "Sink photo highlighted the cut-out.");
        view.RefreshDragTargetAffordancesForTesting(InventoryItemType.CombinedOldPhoto);
        Require(!view.IsAlbumCutoutTargetHighlighted,
            "Unowned CombinedOldPhoto highlighted the active cut-out.");

        Vector2 cutoutDrop = CenterOf(viewRoot.transform, "Hotspot_ActivityAlbum_ActivityAlbumInvestigation");
        Vector2 outsideDrop = new Vector2(8f, 8f);
        int countBeforeUnowned = inventory.ItemCount;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.CombinedOldPhoto, cutoutDrop) == ItemUseResult.WrongItem &&
                inventory.ItemCount == countBeforeUnowned && !controller.Rules.IsCombinedPhotoPlaced,
            "Unowned CombinedOldPhoto drop resolved a target, fabricated progress, or changed inventory.");

        Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Could not add left photo for placement setup.");
        Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Could not add right photo for placement setup.");
        Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto2, null), "Could not add sink photo for placement setup.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.PhotoFragment) && inventory.OpenCardForOwnedItem(InventoryItemType.RightOldPhotoFragment),
            "Actual public slot/card gesture did not create CombinedOldPhoto after discovery.");
        Require(inventory.HasItem(InventoryItemType.CombinedOldPhoto), "Combined photo was not owned for drag placement.");
        view.RefreshDragTargetAffordancesForTesting(InventoryItemType.CombinedOldPhoto);
        Require(view.IsAlbumCutoutTargetHighlighted,
            "Owned CombinedOldPhoto did not highlight the active cut-out.");

        int countBeforeWrong = inventory.ItemCount;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.SinkPhoto2, cutoutDrop) == ItemUseResult.WrongItem &&
                inventory.HasItem(InventoryItemType.SinkPhoto2) && inventory.ItemCount == countBeforeWrong && !controller.Rules.IsCombinedPhotoPlaced,
            "Wrong sink drop caused loss or album progress.");
        Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Could not add extra separate left photo for wrong-drop check.");
        countBeforeWrong = inventory.ItemCount;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.PhotoFragment, cutoutDrop) == ItemUseResult.WrongItem &&
                inventory.HasItem(InventoryItemType.PhotoFragment) && inventory.HasItem(InventoryItemType.CombinedOldPhoto) && inventory.ItemCount == countBeforeWrong,
            "Separate old-photo drop caused loss/progress.");
        countBeforeWrong = inventory.ItemCount;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.CombinedOldPhoto, outsideDrop) == ItemUseResult.WrongItem &&
                inventory.HasItem(InventoryItemType.CombinedOldPhoto) && inventory.ItemCount == countBeforeWrong && !controller.Rules.IsCombinedPhotoPlaced,
            "Outside release consumed CombinedOldPhoto or advanced progress.");
        view.Navigate(Room3ViewSurface.CenterWall);
        Require(view.CurrentSurface == Room3ViewSurface.CenterWall, "Could not navigate off album.");
        countBeforeWrong = inventory.ItemCount;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.CombinedOldPhoto, cutoutDrop) == ItemUseResult.WrongItem &&
                inventory.HasItem(InventoryItemType.CombinedOldPhoto) && inventory.ItemCount == countBeforeWrong && !controller.Rules.IsCombinedPhotoPlaced,
            "Off-surface cut-out accepted a drop.");
        view.Navigate(Room3ViewSurface.ActivityAlbum);
        Require(view.CurrentSurface == Room3ViewSurface.ActivityAlbum, "Could not return to ActivityAlbum.");

        int dragReleaseBefore = inventory.DragReleaseCount;
        int slot = IndexOf(inventory, InventoryItemType.CombinedOldPhoto);
        Require(slot >= 0 && inventory.BeginItemDragFromSlot(slot, new Vector2(120f, 120f)), "Could not start actual CombinedOldPhoto drag.");
        Require(inventory.ReleaseItemDrag(cutoutDrop), "Actual inventory drag release to cut-out failed.");
        Require(inventory.DragReleaseCount == dragReleaseBefore + 1 && view.LastResolvedDragTarget == Room3ItemUseTarget.AlbumCutout && view.LastDragReleaseResult == ItemUseResult.Success,
            "Trusted drag release did not resolve through the album cut-out target.");
        Require(!inventory.HasItem(InventoryItemType.CombinedOldPhoto) && controller.Rules.IsCombinedPhotoPlaced,
            "Correct cut-out drop did not consume only CombinedOldPhoto and commit placement.");
        Require(inventory.HasItem(InventoryItemType.SinkPhoto2) && inventory.HasItem(InventoryItemType.PhotoFragment),
            "Correct placement consumed unrelated/sink or separately owned photo items.");
        Require(!view.IsFieldModalOpen && controller.Rules.IsAlbumInspected, "Drag release invoked album hotspot behind the target or lost album state unexpectedly.");
        view.HandleInventoryReleaseForTesting(InventoryItemType.Phone, outsideDrop);
        Require(view.CurrentBackgroundSprite == library.activityAlbumPhotoPlaced && view.IsActivityAlbumUsingPhotoPlacedArt &&
                !view.IsAlbumCutoutTargetActive && view.IsCompletedPhotoHotspotAvailable,
            "Placement did not switch to exact placed sprite, retire target, and expose completed-photo hotspot.");
        Require(!controller.Rules.IsCompletedPhotoInspected && !controller.Rules.IsGazeAvailable && !view.IsGazeClueVisible && !controller.Rules.IsFaceMatchEstablished,
            "Placement alone inspected photo, revealed gaze, or established face match.");

        int countAfterPlacement = inventory.ItemCount;
        Require(view.ActivateHotspot("CompletedPhotoHotspot"), "Completed-photo hotspot did not open modal.");
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "자세히 본다" && view.GetFieldModalActionLabel(2) == "취소",
            "Completed-photo modal labels were not the three-button room grammar.");
        view.InvokeFieldModalAction(0);
        Require(!controller.Rules.IsCompletedPhotoInspected && !view.IsGazeClueVisible && inventory.ItemCount == countAfterPlacement,
            "Inspect-only completed-photo action mutated state or inventory.");
        Require(view.ActivateHotspot("CompletedPhotoHotspot"), "Completed-photo hotspot did not reopen after inspect-only.");
        view.InvokeFieldModalAction(2);
        Require(!controller.Rules.IsCompletedPhotoInspected && !view.IsGazeClueVisible && inventory.ItemCount == countAfterPlacement,
            "Cancel completed-photo action mutated state or inventory.");
        Require(view.ActivateHotspot("CompletedPhotoHotspot"), "Completed-photo hotspot did not reopen for detailed inspection.");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsCompletedPhotoInspected && controller.Rules.IsGazeAvailable && !view.IsGazeClueVisible &&
                string.IsNullOrEmpty(view.GazeClueText) && !view.MessageText.Contains("↑ ↓ ← ↓ →"),
            "Detailed inspection exposed a text answer instead of leaving the gaze clue in the photo art.");
        Require(inventory.ItemCount == countAfterPlacement && !controller.Rules.IsFaceMatchEstablished,
            "Detailed inspection changed inventory or established face match without mirror evidence.");
        Require(view.IsCompletedPhotoHotspotAvailable, "Completed-photo reinspection was not available after detailed inspection.");
        Require(view.ActivateHotspot("CompletedPhotoHotspot"), "Completed-photo reinspection hotspot failed.");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsCompletedPhotoInspected && !view.IsGazeClueVisible && inventory.ItemCount == countAfterPlacement && !controller.Rules.IsFaceMatchEstablished,
            "Completed-photo reinspection was not idempotent or restored the text answer.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void UnlockCabinetAndInspectAlbum(Room3GameController controller)
    {
        for (int position = 0; position < Room3Rules.CabinetSolutionValues.Count; position++)
        {
            int guard = 0;
            while (controller.Rules.CabinetLockValues[position] != Room3Rules.CabinetSolutionValues[position] && guard++ < 20)
                controller.CycleCabinetLock(position, 1);
        }
        Require(controller.Rules.IsCabinetUnlocked, "Cabinet did not unlock for album setup.");
        Require(controller.InspectAlbum() == Room3ActionResult.Success && controller.Rules.IsCutOutDiscovered,
            "Album/cut-out discovery setup failed.");
    }

    private static int IndexOf(InventoryManager inventory, InventoryItemType item)
    {
        for (int i = 0; i < inventory.ItemCount; i++)
        {
            if (!inventory.BeginItemDragFromSlot(i, new Vector2(1f, 1f)))
                continue;
            bool match = inventory.DraggedItemType == item;
            inventory.CancelItemDrag();
            if (match)
                return i;
        }
        return -1;
    }

    private static bool HasVisibleSprite(Transform root, Sprite sprite)
    {
        Image[] images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
            if (images[i].enabled && ReferenceEquals(images[i].sprite, sprite))
                return true;
        return false;
    }

    private static Sprite MakeSprite(string name, Color color)
    {
        Texture2D texture = new Texture2D(2, 2);
        texture.SetPixels(new[] { color, color, color, color });
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(.5f, .5f));
        sprite.name = name;
        return sprite;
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

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            if (EventSystem.current.GetComponent<InputSystemUIInputModule>() == null)
                EventSystem.current.gameObject.AddComponent<InputSystemUIInputModule>();
            return;
        }
        GameObject eventSystemObject = new GameObject("Room3OldPhoto_EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static void CleanupTransientObjects()
    {
        foreach (GameObject go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (go.name.StartsWith("Room3OldPhoto_", StringComparison.Ordinal) || go.name == "Room3EventSystem" ||
                go.name == "Room3OldPhoto_EventSystem")
                UnityEngine.Object.DestroyImmediate(go);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
