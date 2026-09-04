#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class Room3MirrorTissueBatchTest
{
    [MenuItem("Tools/Room 3/Run Mirror Tissue Test")]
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
        VerifyTissueAcquisitionAndPresentation();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyMirrorNavigationTargetDragAndEvidence();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyMirrorFirstFaceMatchOrder();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyPhotoFirstFaceMatchOrder();
        Debug.Log("[Room3MirrorTissueBatchTest] PASS - ROOM3 tissue/mirror drag, evidence, and face-match branch orders verified.");
    }

    private static void VerifyTissueAcquisitionAndPresentation()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.tissueRawWhiteBackgroundReference = MakeSprite("tissue-box", Color.white);
        library.coffeeTable = MakeSprite("coffee-table", Color.gray);

        GameObject inventoryRoot = new GameObject("Room3Mirror_TissueInventory");
        GameObject viewRoot = new GameObject("Room3Mirror_TissueView");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Room3GameController controller = new Room3GameController(inventory, null, library.InventorySpriteFor);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, inventory, library);

        view.Navigate(Room3ViewSurface.CoffeeTable);
        Require(view.IsTissueFieldLayerVisible, "Tissue-box field layer was not visible on the coffee table.");
        Require(view.IsTissueUsingMappedSprite && library.InventorySpriteFor(InventoryItemType.CleanTissue) == library.tissueRawWhiteBackgroundReference,
            "Mapped tissue-box sprite was not used for live field/inventory rendering.");
        Require(!controller.Rules.IsSourceOpened(Room3LetterSource.CoffeeTableMagazine) && !view.IsLetterLayerVisible(Room3BoardLetter.M),
            "Initial magazine/M state was unexpectedly advanced.");

        Require(view.ActivateHotspot("TissueHotspot"), "Tissue hotspot did not open modal.");
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "획득한다" && view.GetFieldModalActionLabel(2) == "취소",
            "Tissue modal labels do not match the three-button acquisition grammar.");
        view.InvokeFieldModalAction(0);
        Require(!inventory.HasItem(InventoryItemType.CleanTissue) && !controller.Rules.IsTissueAcquired && view.IsTissueFieldLayerVisible,
            "Tissue confirm-only action acquired or hid the field item.");
        Require(view.ActivateHotspot("TissueHotspot"), "Tissue hotspot did not reopen after confirm-only.");
        view.InvokeFieldModalAction(2);
        Require(!inventory.HasItem(InventoryItemType.CleanTissue) && !controller.Rules.IsTissueAcquired && view.IsTissueFieldLayerVisible,
            "Tissue cancel action acquired or hid the field item.");
        Require(view.ActivateHotspot("TissueHotspot"), "Tissue hotspot did not reopen for acquisition.");
        int addedEvents = 0;
        inventory.ItemAdded += type => { if (type == InventoryItemType.CleanTissue) addedEvents++; };
        view.InvokeFieldModalAction(1);
        Require(inventory.HasItem(InventoryItemType.CleanTissue) && controller.Rules.IsTissueAcquired && addedEvents == 1,
            "Tissue acquisition did not add exactly one CleanTissue.");
        Require(!view.IsTissueFieldLayerVisible && !view.IsLetterLayerVisible(Room3BoardLetter.M) && !controller.Rules.IsSourceOpened(Room3LetterSource.CoffeeTableMagazine),
            "Tissue acquisition hid/changed more than the tissue field content.");
        Require(inventory.GetSlotDisplayName(InventoryItemType.CleanTissue) == "각티슈", "CleanTissue inventory label is not 각티슈.");
        Require(HasVisibleSprite(inventoryRoot.transform, library.tissueRawWhiteBackgroundReference),
            "Mapped tissue-box sprite did not appear in the inventory UI.");
        Require(!view.ActivateHotspot("TissueHotspot"), "Tissue hotspot stayed active after acquisition.");
        Require(controller.AcquireTissue() == Room3ControllerActionResult.AlreadyComplete && addedEvents == 1,
            "Repeat tissue acquisition duplicated inventory/progress.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void VerifyMirrorNavigationTargetDragAndEvidence()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.centerWall = MakeSprite("center-wall", Color.blue);
        GameObject inventoryRoot = new GameObject("Room3Mirror_DragInventory");
        GameObject viewRoot = new GameObject("Room3Mirror_DragView");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Room3GameController controller = new Room3GameController(inventory, null, library.InventorySpriteFor);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, inventory, library);

        Require(view.RequestNavigate(Room3ViewSurface.CenterWall), "Could not navigate to center wall.");
        int historyBeforeMirror = view.HistoryDepth;
        Require(view.ActivateHotspot("GoMirror") && view.CurrentSurface == Room3ViewSurface.Mirror && view.HistoryDepth == historyBeforeMirror + 1,
            "Mirror hotspot did not navigate with contextual history.");
        Require(view.IsMirrorDirtyPlaceholderVisible && view.IsMirrorTargetActive && view.IsMirrorEvidenceHotspotAvailable,
            "Dirty mirror placeholder/target/evidence hotspot state is wrong.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.CenterWall, "Back from mirror did not return to center wall.");
        view.Navigate(Room3ViewSurface.Mirror);

        Vector2 mirrorDrop = CenterOf(viewRoot.transform, "Hotspot_Mirror_MirrorCleaningDropTarget");
        Vector2 outsideDrop = new Vector2(9f, 9f);
        view.RefreshDragTargetAffordancesForTesting(InventoryItemType.CleanTissue);
        Require(!view.IsMirrorTargetHighlighted, "Unowned CleanTissue highlighted the mirror target.");
        int countBefore = inventory.ItemCount;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.CleanTissue, mirrorDrop) == ItemUseResult.WrongItem &&
                inventory.ItemCount == countBefore && !controller.Rules.IsMirrorCleaned,
            "Unowned CleanTissue drop caused loss/progress.");
        Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto1, null), "Could not add sink photo.");
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.SinkPhoto1, mirrorDrop) == ItemUseResult.WrongItem &&
                inventory.HasItem(InventoryItemType.SinkPhoto1) && !controller.Rules.IsMirrorCleaned,
            "Sink photo cleaned mirror or was lost.");
        Require(controller.AcquireTissue() == Room3ControllerActionResult.Success, "Could not acquire tissue for drag checks.");
        int countWithTissue = inventory.ItemCount;
        view.RefreshDragTargetAffordancesForTesting(InventoryItemType.CleanTissue);
        Require(view.IsMirrorTargetHighlighted, "Owned CleanTissue did not highlight dirty mirror target.");
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.CleanTissue, outsideDrop) == ItemUseResult.WrongItem &&
                inventory.HasItem(InventoryItemType.CleanTissue) && inventory.ItemCount == countWithTissue && !controller.Rules.IsMirrorCleaned,
            "Outside drop consumed tissue or cleaned mirror.");
        view.Navigate(Room3ViewSurface.LeftWall);
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.CleanTissue, mirrorDrop) == ItemUseResult.WrongItem &&
                inventory.HasItem(InventoryItemType.CleanTissue) && !controller.Rules.IsMirrorCleaned,
            "Off-surface mirror drop consumed tissue or cleaned mirror.");
        view.Navigate(Room3ViewSurface.Mirror);

        int dragReleaseBefore = inventory.DragReleaseCount;
        int tissueSlot = IndexOf(inventory, InventoryItemType.CleanTissue);
        Require(tissueSlot >= 0 && inventory.BeginItemDragFromSlot(tissueSlot, new Vector2(120f, 120f)), "Could not begin actual CleanTissue drag.");
        Require(inventory.ReleaseItemDrag(mirrorDrop), "Actual CleanTissue drag release failed.");
        Require(inventory.DragReleaseCount == dragReleaseBefore + 1 && view.LastResolvedDragTarget == Room3ItemUseTarget.Mirror && view.LastDragReleaseResult == ItemUseResult.Success,
            "Trusted inventory drag did not resolve to the mirror target.");
        Require(!inventory.HasItem(InventoryItemType.CleanTissue) && inventory.HasItem(InventoryItemType.SinkPhoto1) && controller.Rules.IsTissueConsumed && controller.Rules.IsMirrorCleaned,
            "Correct mirror cleaning did not consume only CleanTissue and commit clean state.");
        Require(view.IsMirrorCleanedPlaceholderVisible && !view.IsMirrorTargetActive && !controller.Rules.IsMirrorEvidenceInspected && !controller.Rules.IsFaceMatchEstablished,
            "Cleaning did not change presentation/retire target or prematurely set evidence/match.");
        int countAfterClean = inventory.ItemCount;
        Require(view.HandleInventoryReleaseForTesting(InventoryItemType.CleanTissue, mirrorDrop) == ItemUseResult.WrongItem && inventory.ItemCount == countAfterClean,
            "Repeat CleanTissue drop after clean changed inventory/state.");

        Require(view.ActivateHotspot("MirrorEvidenceHotspot"), "Cleaned mirror evidence hotspot did not open modal.");
        Require(view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "자세히 본다" && view.GetFieldModalActionLabel(2) == "취소",
            "Cleaned mirror modal labels do not match required grammar.");
        view.InvokeFieldModalAction(0);
        Require(!controller.Rules.IsMirrorEvidenceInspected && !view.IsMirrorEvidenceTextVisible && inventory.ItemCount == countAfterClean,
            "Mirror confirm-only action set evidence or changed inventory.");
        Require(view.ActivateHotspot("MirrorEvidenceHotspot"), "Mirror evidence modal did not reopen after confirm-only.");
        view.InvokeFieldModalAction(2);
        Require(!controller.Rules.IsMirrorEvidenceInspected && !view.IsMirrorEvidenceTextVisible && inventory.ItemCount == countAfterClean,
            "Mirror cancel action set evidence or changed inventory.");
        Require(view.ActivateHotspot("MirrorEvidenceHotspot"), "Mirror evidence modal did not reopen for detail.");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsMirrorEvidenceInspected && view.IsMirrorEvidenceTextVisible &&
                view.MirrorEvidenceText.Contains("얼굴") && view.MirrorEvidenceText.Contains("목") && view.MirrorEvidenceText.Contains("자국") &&
                !controller.Rules.IsFaceMatchEstablished && !view.IsFaceMatchTextVisible,
            "Detailed mirror inspection did not expose exact face/neck evidence without premature match.");
        Require(!view.MessageText.Contains("2019-05-20") && !view.MessageText.Contains("↑ ↓ ← ↓ →"),
            "Mirror branch leaked notice/calendar or direction answers.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void VerifyMirrorFirstFaceMatchOrder()
    {
        SetupPlayableMirrorPhotoBranch("Room3Mirror_MirrorFirst", out GameObject inventoryRoot, out GameObject viewRoot,
            out InventoryManager inventory, out Room3GameController controller, out Room3View view, out Room3ImageLibrary library);
        view.Navigate(Room3ViewSurface.Mirror);
        controller.AcquireTissue();
        DragOwnedItem(inventory, InventoryItemType.CleanTissue, CenterOf(viewRoot.transform, "Hotspot_Mirror_MirrorCleaningDropTarget"));
        view.HandleInventoryReleaseForTesting(InventoryItemType.Phone, new Vector2(9f, 9f));
        Require(view.ActivateHotspot("MirrorEvidenceHotspot"), "Mirror-first evidence hotspot failed.");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsMirrorEvidenceInspected && !controller.Rules.IsFaceMatchEstablished, "Mirror-first evidence alone established match.");
        int countBeforePhoto = inventory.ItemCount;
        CompletePhotoThroughActualInventoryAndModal(inventory, controller, viewRoot, view);
        Require(controller.Rules.IsCompletedPhotoInspected && controller.Rules.IsFaceMatchEstablished && view.IsFaceMatchTextVisible &&
                inventory.ItemCount == countBeforePhoto,
            "Mirror-first did not establish face match only after detailed completed-photo observation.");
        Require(view.FaceMatchText.Contains("다섯 번째"), "Face-match text did not identify the fifth-person match.");
        int countAfter = inventory.ItemCount;
        Require(view.ActivateHotspot("CompletedPhotoHotspot"), "Completed-photo reinspection hotspot failed.");
        view.InvokeFieldModalAction(1);
        Require(inventory.ItemCount == countAfter && controller.Rules.IsFaceMatchEstablished, "Photo reinspection was not idempotent.");
        Cleanup(inventoryRoot, viewRoot, library);
    }

    private static void VerifyPhotoFirstFaceMatchOrder()
    {
        SetupPlayableMirrorPhotoBranch("Room3Mirror_PhotoFirst", out GameObject inventoryRoot, out GameObject viewRoot,
            out InventoryManager inventory, out Room3GameController controller, out Room3View view, out Room3ImageLibrary library);
        CompletePhotoThroughActualInventoryAndModal(inventory, controller, viewRoot, view);
        Require(controller.Rules.IsCompletedPhotoInspected && !controller.Rules.IsFaceMatchEstablished && !view.IsFaceMatchTextVisible,
            "Photo-first detailed photo alone established match.");
        view.Navigate(Room3ViewSurface.Mirror);
        controller.AcquireTissue();
        DragOwnedItem(inventory, InventoryItemType.CleanTissue, CenterOf(viewRoot.transform, "Hotspot_Mirror_MirrorCleaningDropTarget"));
        view.HandleInventoryReleaseForTesting(InventoryItemType.Phone, new Vector2(9f, 9f));
        Require(!controller.Rules.IsFaceMatchEstablished, "Cleaning after photo established match before mirror detail.");
        int countBeforeMirrorDetail = inventory.ItemCount;
        Require(view.ActivateHotspot("MirrorEvidenceHotspot"), "Photo-first mirror evidence hotspot failed.");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsMirrorEvidenceInspected && controller.Rules.IsFaceMatchEstablished && view.IsFaceMatchTextVisible &&
                inventory.ItemCount == countBeforeMirrorDetail,
            "Photo-first did not establish match only after detailed mirror evidence observation.");
        Require(!view.MessageText.Contains("2019-05-20"), "Mirror/photo branch leaked calendar answer.");
        int countAfter = inventory.ItemCount;
        Require(view.ActivateHotspot("MirrorEvidenceHotspot"), "Mirror reinspection hotspot failed.");
        view.InvokeFieldModalAction(1);
        Require(inventory.ItemCount == countAfter && controller.Rules.IsFaceMatchEstablished, "Mirror reinspection was not idempotent.");
        Cleanup(inventoryRoot, viewRoot, library);
    }

    private static void SetupPlayableMirrorPhotoBranch(string name, out GameObject inventoryRoot, out GameObject viewRoot,
        out InventoryManager inventory, out Room3GameController controller, out Room3View view, out Room3ImageLibrary library)
    {
        library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.activityAlbumEmpty = MakeSprite(name + "-album-empty", Color.gray);
        library.activityAlbumPhotoPlaced = MakeSprite(name + "-album-placed", Color.green);
        inventoryRoot = new GameObject(name + "Inventory");
        viewRoot = new GameObject(name + "View");
        inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        controller = new Room3GameController(inventory, null, library.InventorySpriteFor);
        view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, inventory, library);
    }

    private static void CompletePhotoThroughActualInventoryAndModal(InventoryManager inventory, Room3GameController controller, GameObject viewRoot, Room3View view)
    {
        UnlockCabinetAndInspectAlbum(controller);
        view.Navigate(Room3ViewSurface.ActivityAlbum);
        view.Refresh();
        Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Could not add left old-photo piece.");
        Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Could not add right old-photo piece.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.PhotoFragment) && inventory.OpenCardForOwnedItem(InventoryItemType.RightOldPhotoFragment),
            "Actual inventory card path did not combine old-photo pieces.");
        DragOwnedItem(inventory, InventoryItemType.CombinedOldPhoto, CenterOf(viewRoot.transform, "Hotspot_ActivityAlbum_ActivityAlbumCutoutDropTarget"));
        Require(view.LastResolvedDragTarget == Room3ItemUseTarget.AlbumCutout && controller.Rules.IsCombinedPhotoPlaced,
            "Actual combined-photo drag did not place photo into album cut-out.");
        view.HandleInventoryReleaseForTesting(InventoryItemType.Phone, new Vector2(9f, 9f));
        Require(view.ActivateHotspot("CompletedPhotoHotspot"), "Completed-photo modal did not open.");
        view.InvokeFieldModalAction(1);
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

    private static void DragOwnedItem(InventoryManager inventory, InventoryItemType itemType, Vector2 releasePosition)
    {
        int slot = IndexOf(inventory, itemType);
        Require(slot >= 0 && inventory.BeginItemDragFromSlot(slot, new Vector2(120f, 120f)), "Could not begin actual drag for " + itemType + ".");
        Require(inventory.ReleaseItemDrag(releasePosition), "Could not release actual drag for " + itemType + ".");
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
        GameObject eventSystemObject = new GameObject("Room3MirrorEventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static void Cleanup(GameObject inventoryRoot, GameObject viewRoot, Room3ImageLibrary library)
    {
        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void CleanupTransientObjects()
    {
        foreach (Room3View view in UnityEngine.Object.FindObjectsByType<Room3View>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(view.gameObject);
        foreach (InventoryManager inventory in UnityEngine.Object.FindObjectsByType<InventoryManager>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(inventory.gameObject);
        foreach (EventSystem eventSystem in UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(eventSystem.gameObject);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
