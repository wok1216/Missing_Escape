#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class Room2PlayerNavigationViewTest
{
    [MenuItem("Tools/Room 2/Run Player Navigation View Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            RunAssertionsOnly();
            Debug.Log("[Room2PlayerNavigationViewTest] PASS - ROOM2 player navigation View behaves like contextual image navigation.");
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
        Room2ImageLibraryBuilder.Rebuild();
        Room2ImageLibrary library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
        Require(library != null && library.IsReady, "ROOM2 image catalog did not bind every canonical view.");
        AssertAllCanonicalImagesHavePurpose(library);

        GameObject root = new GameObject("Room2PlayerNavigationViewTest_View");
        FakeInventoryAccess inventory = new FakeInventoryAccess();
        Room2GameController controller = new Room2GameController(inventory, inventorySpriteResolver: library.InventoryInspectionFor);
        Room2View view = root.AddComponent<Room2View>();
        view.Initialize(controller, null, library);

        AssertRejectedControlPanelSymptomsAbsent(root);
        AssertOverviewContext(view, controller);
        AssertComputerContext(view, controller, inventory);
        AssertSinkAndEnlargerContext(view, controller, inventory);
        AssertDoorAndKeypadContext(view, controller, root);
        AssertRejectedControlPanelSymptomsAbsent(root);
    }

    private static void AssertOverviewContext(Room2View view, Room2GameController controller)
    {
        Sprite overviewBase = view.CurrentBackgroundSprite;
        Require(view.CurrentSurface == Room2ViewSurface.Overview, "ROOM2 did not start at the overview image.");
        Require(overviewBase == Resources.Load<Room2ImageLibrary>("Room2ImageLibrary").overviewHookCollected,
            "Overview did not use the hook-removed image as the stable background.");
        Require(view.IsHookLayerVisible && !view.IsHookPlaceholderVisible &&
                view.HookLayerSprite == Resources.Load<Room2ImageLibrary>("Room2ImageLibrary").oldMetalHook,
            "Delivered hook art did not render as the localized in-room object layer.");
        Require(SameRect(view.transform, "OldMetalHookObject", "Hotspot_Overview_FloorHook"),
            "Independent hook layer and acquisition hotspot do not share the intended object region.");
        Require(HasExactly(view.ActiveHotspotIds, "ComputerArea", "SinkArea", "DoorArea", "FloorHook"),
            "Overview did not expose only contextual computer/sink/door/hook hotspots.");
        Require(!view.HasBackControl, "Overview should not show Back before entering a viewpoint.");

        Require(view.ActivateHotspot("FloorHook"), "Floor hook hotspot was not clickable from overview.");
        Require(view.IsFieldModalOpen && view.FieldModalBlocksRaycasts && view.ActiveHotspotIds.Count == 0,
            "Field item modal did not consume room input.");
        int before = controller.Rules.HasHook ? 1 : 0;
        Require(view.InspectCollection() == Room2ActionResult.Success && !controller.Rules.HasHook,
            "Inspecting the hook acquired it or mutated room facts.");
        view.CancelCollection();
        Require(!view.IsFieldModalOpen && !controller.Rules.HasHook && view.CurrentBackgroundSprite == overviewBase,
            "Canceling the hook modal mutated state or swapped the stable overview base image.");
        Require(view.ActivateHotspot("FloorHook") && view.AcquireCollection() == Room2ActionResult.Success,
            "Acquiring the hook through its contextual modal failed.");
        Require(controller.Rules.HasHook && !Contains(view.ActiveHotspotIds, "FloorHook") && !view.IsHookLayerVisible &&
                view.CurrentBackgroundSprite == overviewBase,
            "Acquired hook stayed visible/interactable or changed the whole overview background.");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.OldMetalHook,
                    CenterOf(view.transform, "Hotspot_Overview_FloorHook")) == ItemUseResult.WrongItem,
            "Repeat interaction at the acquired hook region reached a puzzle target.");
        _ = before;
    }

    private static void AssertComputerContext(Room2View view, Room2GameController controller, FakeInventoryAccess inventory)
    {
        Room2ImageLibrary library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
        Require(inventory.GetSprite(InventoryItemType.OldMetalHook) == library.oldMetalHook,
            "Acquired hook did not use the delivered cutout as its inventory image.");
        Require(view.ActivateHotspot("ComputerArea"), "Computer area was not reachable from overview hotspot.");
        Require(view.CurrentBackgroundSprite == library.computerAreaDrawerClosed,
            "Closed computer-area state did not use its delivered full-frame image.");
        Require(view.HasBackControl && HasExactly(view.ActiveHotspotIds, "ComputerCloseup", "Drawer"),
            "Computer area did not expose only computer and drawer hotspots.");
        Require(view.ActivateHotspot("Drawer") && controller.IsDrawerOpen,
            "Drawer hotspot did not open the controller-owned drawer fact.");
        Require(view.CurrentBackgroundSprite == library.computerAreaDrawerClosed && view.IsDrawerLayerVisible,
            "Opening the drawer did not preserve the stable background and show the delivered drawer crop.");
        Require(view.IsRightPhotoLayerVisible && view.RightPhotoLayerSprite == library.rightOldPhotoFragmentDrawerLayer &&
                SameRect(view.transform, "RightPhotoLayer", "Hotspot_ComputerArea_DrawerRightPhoto"),
            "Delivered right-photo art and its acquisition hotspot were not aligned inside the open drawer.");
        Require(HasExactly(view.ActiveHotspotIds, "ComputerCloseup", "Drawer", "DrawerRightPhoto"),
            "Open drawer did not contextually expose the right old-photo piece.");
        Require(view.ActivateHotspot("DrawerRightPhoto"), "Right old-photo piece was not clickable only from the open drawer.");
        int itemCount = inventory.ItemCount;
        Require(view.InspectCollection() == Room2ActionResult.Success && inventory.ItemCount == itemCount && controller.IsDrawerOpen,
            "Right old-photo inspect acquired inventory or closed the drawer.");
        Require(view.AcquireCollection() == Room2ActionResult.Success && controller.IsDrawerOpen &&
                view.CurrentBackgroundSprite == library.computerAreaDrawerClosed && view.IsDrawerLayerVisible &&
                !view.IsRightPhotoLayerVisible,
            "Right old-photo acquire closed the drawer, changed its stable background, or left the item art visible.");
        Require(!Contains(view.ActiveHotspotIds, "DrawerRightPhoto"), "Acquired right old-photo piece stayed interactable.");

        Require(view.ActivateHotspot("ComputerCloseup"), "Computer closeup was not reachable from the computer area.");
        Require(view.CurrentBackgroundSprite == library.computerCloseup,
            "Computer closeup did not start with the USB-unplugged image.");
        Require(HasExactly(view.ActiveHotspotIds, "ComputerUsbTarget") &&
                MatchesPixelRect(view.transform, "Hotspot_ComputerCloseup_ComputerUsbTarget", 870f, 740f, 175f, 145f),
            "Computer USB target was not aligned to the right-hand rectangular I/O panel.");
        inventory.AddItemOnce(InventoryItemType.USB, null);
        Vector2 computerDrop = CenterOf(root: view.transform, objectName: "Hotspot_ComputerCloseup_ComputerUsbTarget");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.Phone, computerDrop) == ItemUseResult.WrongItem && !controller.Rules.IsMemoAvailable,
            "Wrong item changed computer state through the drag adapter.");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.USB, computerDrop) == ItemUseResult.Success,
            "Player drag adapter could not reveal the memo with a carried USB.");
        Require(view.CurrentBackgroundSprite == library.computerCloseupUsbInserted && view.IsComputerMemoLayerVisible &&
                view.ComputerMemoText.Contains("① X가 죽었을 때") && view.ComputerMemoText.Contains("④ W가 죽었을 때"),
            "USB success did not select the inserted image and render the clue inside the monitor.");
        Require(!inventory.HasItem(InventoryItemType.USB),
            "USB success did not consume the carried inventory entry.");
        Require(HasExactly(view.ActiveHotspotIds, "ComputerMemo"),
            "Memo was not reopened from the computer-screen hotspot after the consumed USB target disappeared.");
        Require(view.ActivateHotspot("ComputerMemo") && view.MessageText.Contains("모니터 화면"),
            "Computer memo hotspot did not direct the player back to the persistent monitor clue.");
    }

    private static void AssertSinkAndEnlargerContext(Room2View view, Room2GameController controller, FakeInventoryAccess inventory)
    {
        while (view.HasBackControl)
            view.NavigateBack();
        Require(view.ActivateHotspot("SinkArea"), "Sink/enlarger area was not reachable from overview hotspot.");
        Require(HasExactly(view.ActiveHotspotIds, "SinkCloseup", "EnlargerCloseup"),
            "Sink area did not expose only sink and enlarger routes.");
        Require(view.ActivateHotspot("SinkCloseup"), "Sink closeup was not reachable contextually.");
        Room2ImageLibrary library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
        Require(HasExactly(view.ActiveHotspotIds, "SinkDrainTarget") &&
                MatchesPixelRect(view.transform, "Hotspot_SinkCloseup_SinkDrainTarget", 145f, 320f, 1065f, 635f),
            "Plugged sink did not expose one drain target aligned to the inner rectangular basin.");
        Require(view.ActivateHotspot("SinkDrainTarget") && !controller.Rules.IsSinkDrained,
            "Clicking the sink by hand should not drain it in this no-drag slice.");
        Vector2 sinkDrop = CenterOf(view.transform, "Hotspot_SinkCloseup_SinkDrainTarget");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.USB, sinkDrop) == ItemUseResult.WrongItem && !controller.Rules.IsSinkDrained,
            "Wrong item changed sink state through the drag adapter.");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.OldMetalHook, sinkDrop) == ItemUseResult.Success,
            "Player drag adapter could not drain the sink with the acquired hook.");
        Require(view.CurrentBackgroundSprite == library.sinkCloseupDrainedWithPhotos && !view.IsSinkDrainedLayerVisible,
            "Draining did not select the delivered full sink frame with photos.");
        Require(HasExactly(view.ActiveHotspotIds, "SinkPhotos") &&
                SameRect(view.transform, "Hotspot_SinkCloseup_SinkDrainTarget", "Hotspot_SinkCloseup_SinkPhotos"),
            "Drained sink did not replace the drain target with a photo target over the same basin region.");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.OldMetalHook, sinkDrop) == ItemUseResult.WrongItem &&
                controller.Rules.IsSinkDrained && inventory.HasItem(InventoryItemType.OldMetalHook),
            "Repeated hook drop after draining regressed state or consumed the hook.");
        Require(view.ActivateHotspot("SinkPhotos"), "Sink photos were not clickable after drain.");
        itemCount = inventory.ItemCount;
        Require(view.InspectCollection() == Room2ActionResult.Success && inventory.ItemCount == itemCount,
            "Inspecting sink photos auto-acquired inventory.");
        Require(view.AcquireCollection() == Room2ActionResult.Success && !Contains(view.ActiveHotspotIds, "SinkPhotos") &&
                view.CurrentBackgroundSprite == library.sinkCloseupDrained,
            "Sink-photo acquisition did not select the delivered drained-empty sink frame.");
        Require(inventory.GetSprite(InventoryItemType.SinkPhoto1) == library.sinkPhoto1InventoryInspection &&
                inventory.GetSprite(InventoryItemType.SinkPhoto2) == library.sinkPhoto1InventoryInspection &&
                inventory.GetSprite(InventoryItemType.SinkPhoto3) == library.sinkPhoto1InventoryInspection &&
                inventory.GetSprite(InventoryItemType.SinkPhoto4) == library.sinkPhoto1InventoryInspection,
            "The four internal photo identities did not share the delivered drain-photo inventory image.");

        view.NavigateBack();
        Require(view.ActivateHotspot("EnlargerCloseup"), "Enlarger closeup was not reachable contextually.");
        Require(HasExactly(view.ActiveHotspotIds, "EnlargerPhotoTarget"),
            "Enlarger closeup did not expose exactly one coherent click/drop target.");
        Require(view.ActivateHotspot("EnlargerPhotoTarget") && view.InspectCollection() == Room2ActionResult.Success &&
                view.CurrentSurface == Room2ViewSurface.EnlargerCloseup,
            "Unified enlarger target did not preserve the inspect choice.");
        view.CancelCollection();
        Require(view.ActivateHotspot("EnlargerPhotoTarget") && view.ConfirmCollection() == Room2ActionResult.Success &&
                view.CurrentSurface == Room2ViewSurface.EnlargerReveal && view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.BaseFloor,
            "Unified enlarger target did not preserve the empty projected-floor use path.");
        view.NavigateBack();
        Vector2 inactiveComputerDrop = CenterOf(view.transform, "Hotspot_ComputerCloseup_ComputerUsbTarget");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.USB, inactiveComputerDrop) == ItemUseResult.WrongItem,
            "Inactive/wrong-surface drop reached a ROOM2 target request.");
        Vector2 enlargerDrop = CenterOf(view.transform, "Hotspot_EnlargerCloseup_EnlargerPhotoTarget");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.PhotoFragment, enlargerDrop) == ItemUseResult.WrongItem,
            "Enlarger accepted an old-photo fragment through the drag adapter.");
        Room2SinkPhoto[] photos = { Room2SinkPhoto.Photo1, Room2SinkPhoto.Photo2, Room2SinkPhoto.Photo3, Room2SinkPhoto.Photo4 };
        InventoryItemType[] items = { InventoryItemType.SinkPhoto1, InventoryItemType.SinkPhoto2, InventoryItemType.SinkPhoto3, InventoryItemType.SinkPhoto4 };
        string[] labels = { "Z=3", "W=4", "X=1", "Y=2" };
        Vector2 workspaceDrop = enlargerDrop;
        for (int i = 0; i < photos.Length; i++)
        {
            Require(view.UseItemOnTargetAtScreenPosition(items[i], workspaceDrop) == ItemUseResult.Success &&
                    view.CurrentSurface == Room2ViewSurface.EnlargerReveal &&
                    view.ActiveMappingLabel == string.Empty && !view.IsRevealedMappingLayerVisible &&
                    view.IsEnlargeButtonVisible && view.IsEnlargerPhotoLoaded && !view.IsEnlargerMagnified &&
                    view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceState.ForPhoto(photos[i]).Kind,
                "Player drag did not open the typed loaded workspace without reveal for " + photos[i] + ".");
            Require(view.CurrentBackgroundSprite == library.EnlargerLoadedPresentation(photos[i]) || view.IsEnlargerLoadedPlaceholderVisible,
                "Loaded photo state did not use its shared art slot or truthful localized placeholder for " + photos[i] + ".");
            Require(view.ClickEnlargeButtonForTesting() == Room2ActionResult.Success &&
                    view.ActiveMappingLabel == labels[i] && !view.IsRevealedMappingLayerVisible &&
                    view.CurrentBackgroundSprite == library.EnlargerResultFor(photos[i]) &&
                    view.IsEnlargerMagnified && !view.IsEnlargeButtonVisible,
                "Explicit enlarge did not reveal the delivered photo-specific result for " + photos[i] + ".");
            Require(view.CurrentBackgroundSprite == (library.EnlargerResultFor(photos[i]) != null ? library.EnlargerResultFor(photos[i]) :
                    (library.EnlargerMagnifiedPresentation() != null ? library.EnlargerMagnifiedPresentation() : library.EnlargedEmptyFloorBase)),
                "Magnified photo result did not use per-photo art/shared fallback/empty-base chain for " + photos[i] + ".");
            Require(!view.IsEnlargerResultUsingFallback,
                "Delivered per-photo result art unexpectedly used the fallback presentation.");
            workspaceDrop = CenterOf(view.transform, "Hotspot_EnlargerReveal_EnlargerWorkspacePhotoTarget");
        }
        int historyDepth = HistoryDepth(view);
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto2, workspaceDrop) == ItemUseResult.Success &&
                view.ActiveMappingLabel == string.Empty && view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo2 &&
                !view.IsEnlargerMagnified && view.IsEnlargeButtonVisible &&
                view.HasBackControl && Contains(view.ActiveHotspotIds, "EnlargerWorkspacePhotoTarget") && HistoryDepth(view) == historyDepth,
            "Workspace Photo2 replacement did not reset to loaded state while preserving Back/target/history.");
        Require(view.ClickEnlargeButtonForTesting() == Room2ActionResult.AlreadyComplete && view.ActiveMappingLabel == "W=4",
            "Already revealed Photo2 did not deterministically re-enlarge after button click.");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto3, workspaceDrop) == ItemUseResult.Success &&
                view.ActiveMappingLabel == string.Empty && view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo3 &&
                !view.IsEnlargerMagnified && view.IsEnlargeButtonVisible &&
                view.HasBackControl && Contains(view.ActiveHotspotIds, "EnlargerWorkspacePhotoTarget") && HistoryDepth(view) == historyDepth,
            "Workspace Photo3 continuous replacement did not reset to loaded state or preserve Back/target/history.");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.USB, workspaceDrop) == ItemUseResult.WrongItem &&
                view.ActiveMappingLabel == string.Empty && view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo3 &&
                !view.IsEnlargerMagnified,
            "Wrong item drop in workspace changed the loaded state.");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto3, new Vector2(1f, 1f)) == ItemUseResult.WrongItem &&
                view.ActiveMappingLabel == string.Empty && view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo3 &&
                !view.IsEnlargerMagnified,
            "Empty-space release fabricated or changed an enlarger result.");
        Require(view.ClickEnlargeButtonForTesting() == Room2ActionResult.AlreadyComplete && view.ActiveMappingLabel == "X=1",
            "Photo3 loaded state did not reveal only through the button after invalid drops.");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto2, workspaceDrop) == ItemUseResult.Success &&
                view.ActiveMappingLabel == string.Empty && view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo2 &&
                !view.IsEnlargerMagnified && view.IsEnlargeButtonVisible,
            "Re-dropping a revealed photo did not return to loaded state requiring the button.");
        view.NavigateBack();
        Require(view.InspectRevealedPhoto(Room2SinkPhoto.Photo1) && view.ActiveMappingLabel == "Z=3",
            "Previously revealed photo 1 did not reopen with hidden mark X mapping.");
        int reinspectionHistoryDepth = view.HistoryDepth;
        view.NavigateBack();
        Require(view.CurrentSurface == Room2ViewSurface.EnlargerReveal && !view.IsEnlargerMagnified &&
                view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo1 &&
                view.CurrentBackgroundSprite == library.EnlargerLoadedPresentation(Room2SinkPhoto.Photo1) &&
                view.IsEnlargeButtonVisible && view.HistoryDepth == reinspectionHistoryDepth,
            "Back from a magnified result did not return to the same photo's loaded image in place.");
        view.NavigateBack();
        Require(view.CurrentSurface == Room2ViewSurface.EnlargerCloseup && !view.IsEnlargerWorkspaceOpen,
            "Second Back from the loaded photo did not return to the enlarger closeup.");
        enlargerDrop = CenterOf(view.transform, "Hotspot_EnlargerCloseup_EnlargerPhotoTarget");
        Require(view.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto4, enlargerDrop) == ItemUseResult.Success &&
                view.ActiveMappingLabel == string.Empty && view.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo4 &&
                view.IsEnlargeButtonVisible,
            "Photo4 did not select its distinct loaded slot.");
        Require(view.ClickEnlargeButtonForTesting() == Room2ActionResult.AlreadyComplete && view.ActiveMappingLabel == "Y=2",
            "Photo4 did not reveal its mapping only after enlargement.");
    }

    private static int itemCount;

    private static void AssertDoorAndKeypadContext(Room2View view, Room2GameController controller, GameObject root)
    {
        while (view.HasBackControl)
            view.NavigateBack();
        Require(view.ActivateHotspot("DoorArea"), "Door area was not reachable from overview hotspot.");
        Require(HasExactly(view.ActiveHotspotIds, "DoorKeypad", "DoorExit"),
            "Door closeup exposed non-door global controls.");
        Require(view.ActivateHotspot("DoorKeypad"), "Keypad was not reached by clicking the keypad region.");
        Require(view.CurrentSurface == Room2ViewSurface.Keypad && view.HasBackControl,
            "Keypad did not become its own surface with coherent Back history.");
        Require(root.transform.Find("Room2Canvas/ImageFrame/KeypadEntry") != null &&
                root.transform.Find("Room2Canvas/ImageFrame/KeypadEntry").gameObject.activeInHierarchy,
            "Usable keypad entry UI was not active only on the keypad surface.");
        Require(HasExactly(view.ActiveHotspotIds), "Keypad surface should use keypad buttons, not global room hotspots.");
        view.SetKeypadInput("0000");
        Require(view.SubmitKeypadInput() == Room2ActionResult.IncorrectInput && !controller.Rules.IsExitUnlocked && string.IsNullOrEmpty(view.KeypadInputText),
            "Wrong keypad entry unlocked the door or failed to preserve retry behavior.");
        view.SetKeypadInput("3412");
        Require(view.SubmitKeypadInput() == Room2ActionResult.Success && controller.Rules.IsExitUnlocked &&
                view.CurrentSurface == Room2ViewSurface.Keypad && view.IsKeypadEntryVisible && view.IsKeypadReleasePending &&
                view.MessageText.Contains("잠금이 풀렸다"),
            "3412 did not hold unlock feedback on the keypad closeup.");
        view.CompletePendingKeypadReleaseForTesting();
        Require(view.CurrentSurface == Room2ViewSurface.DoorCloseup && string.IsNullOrEmpty(view.MessageText) &&
                view.ActivateHotspot("DoorExit") && view.MessageText.Contains("ROOM1의 왼쪽"),
            "Unlocked exit did not precisely report the missing ROOM1 left fragment.");
        FakeInventoryAccess inventory = (FakeInventoryAccess)typeof(Room2GameController)
            .GetField("inventory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            .GetValue(controller);
        inventory.AddItemOnce(InventoryItemType.PhotoFragment, null);
        Require(view.ActivateHotspot("DoorExit") && view.MessageText.Contains("ROOM2 완료"),
            "Unlocked exit did not present a ready-for-ROOM3 completion state once both fragments were carried.");
    }

    private static void AssertRejectedControlPanelSymptomsAbsent(GameObject root)
    {
        string[] rejectedLabels =
        {
            "방 전체", "메모/컴퓨터", "마개", "고리 확인", "서랍", "사진 조각", "물 빠진 사진"
        };

        string permanentButtonText = CollectPermanentButtonText(root.transform);
        foreach (string rejectedLabel in rejectedLabels)
            Require(!permanentButtonText.Contains(rejectedLabel),
                "ROOM2 still exposes rejected permanent control-panel label outside contextual/modal UI: " + rejectedLabel);

        string allVisibleText = CollectActiveText(root.transform);
        Require(root.transform.Find("Room2Canvas/IndependentStateLayers") == null,
            "ROOM2 still exposes the IndependentStateLayers debug dashboard object.");
        Require(!allVisibleText.Contains("상태 레이어") && !allVisibleText.Contains("독립 UI"),
            "ROOM2 still exposes internal state-layer debug text.");
        Require(!allVisibleText.Contains("Overview") && !allVisibleText.Contains("ComputerArea") &&
                !allVisibleText.Contains("SinkArea") && !allVisibleText.Contains("DoorCloseup"),
            "ROOM2 still exposes enum/developer surface names to the player.");
    }

    private static void AssertAllCanonicalImagesHavePurpose(Room2ImageLibrary library)
    {
        Require(library.overviewHookAvailable != null, "legacy overview hook-available source has no purpose.");
        Require(library.overviewHookCollected != null, "hook-removed overview must be the stable playable background.");
        Require(library.oldMetalHook != null, "Delivered hook art is not mapped.");
        Require(library.InventoryInspectionFor(InventoryItemType.OldMetalHook) == library.oldMetalHook,
            "Delivered hook cutout is not the inventory inspection image.");
        Require(library.computerAreaDrawerClosed != null, "computer area closed base has no purpose.");
        Require(library.computerAreaDrawerOpen != null, "computer drawer-open variant must remain catalogued for patch reference.");
        Require(library.computerCloseup != null, "computer closeup base has no purpose.");
        Require(library.sinkEnlargerArea != null, "sink/enlarger route image has no purpose.");
        Require(library.sinkEnlargerAreaCloseup != null, "enlarger closeup route image has no purpose.");
        Require(library.sinkCloseupPlugged != null, "plugged sink base has no purpose.");
        Require(library.sinkCloseupDrained != null && library.sinkCloseupDrainedWithPhotos != null,
            "Delivered drained-sink states are not mapped.");
        Require(library.sinkPhoto1InventoryInspection != null &&
                library.sinkPhoto1InventoryInspection == library.sinkPhoto2InventoryInspection &&
                library.sinkPhoto1InventoryInspection == library.sinkPhoto3InventoryInspection &&
                library.sinkPhoto1InventoryInspection == library.sinkPhoto4InventoryInspection,
            "Shared pre-enlargement sink-photo inspection art is not mapped to all four photos.");
        Require(library.EnlargedEmptyFloorBase != null, "enlarged empty-floor base image has no purpose.");
        Require(library.enlargerPhoto1Loaded != null && library.enlargerPhoto2Loaded != null &&
                library.enlargerPhoto3Loaded != null && library.enlargerPhoto4Loaded != null,
            "Photo-specific loaded enlarger states are not mapped.");
        Require(library.enlargedPhoto1Result != null && library.enlargedPhoto2Result != null &&
                library.enlargedPhoto3Result != null && library.enlargedPhoto4Result != null,
            "Delivered second-stage enlargement results are not mapped.");
        Require(library.doorCloseup != null, "door closeup image has no purpose.");
        Require(library.keypadCloseup != null, "keypad closeup image has no purpose.");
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
        Require(found != null, "Could not find " + objectName + " for player drag adapter test.");
        RectTransform rect = found.GetComponent<RectTransform>();
        Vector3[] corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Vector3 center = (corners[0] + corners[2]) * .5f;
        return RectTransformUtility.WorldToScreenPoint(null, center);
    }

    private static bool SameRect(Transform root, string firstName, string secondName)
    {
        RectTransform first = FindByName(root, firstName)?.GetComponent<RectTransform>();
        RectTransform second = FindByName(root, secondName)?.GetComponent<RectTransform>();
        Require(first != null && second != null, "Could not compare object regions for " + firstName + " and " + secondName + ".");
        return Approximately(first.anchorMin, second.anchorMin) && Approximately(first.anchorMax, second.anchorMax) &&
            Approximately(first.offsetMin, second.offsetMin) && Approximately(first.offsetMax, second.offsetMax);
    }

    private static bool MatchesPixelRect(Transform root, string objectName, float x, float y, float width, float height)
    {
        RectTransform rect = FindByName(root, objectName)?.GetComponent<RectTransform>();
        Require(rect != null, "Could not inspect object region for " + objectName + ".");
        Vector2 expectedMin = new Vector2(x / 1402f, 1f - (y + height) / 1122f);
        Vector2 expectedMax = new Vector2((x + width) / 1402f, 1f - y / 1122f);
        return Approximately(rect.anchorMin, expectedMin) && Approximately(rect.anchorMax, expectedMax);
    }

    private static bool Approximately(Vector2 a, Vector2 b)
    {
        return Mathf.Abs(a.x - b.x) < .0001f && Mathf.Abs(a.y - b.y) < .0001f;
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

    private static int HistoryDepth(Room2View view)
    {
        return view.HistoryDepth;
    }

    private static bool Contains(IReadOnlyList<string> values, string value)
    {
        for (int i = 0; i < values.Count; i++)
            if (values[i] == value)
                return true;
        return false;
    }

    private static string CollectPermanentButtonText(Transform root)
    {
        List<string> values = new List<string>();
        foreach (Button button in root.GetComponentsInChildren<Button>(true))
        {
            if (!button.gameObject.activeInHierarchy || HasAncestor(button.transform, "FieldModalBlocker") ||
                HasAncestor(button.transform, "KeypadEntry"))
                continue;
            foreach (Text text in button.GetComponentsInChildren<Text>(true))
                if (text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(text.text))
                    values.Add(text.text);
        }
        return string.Join("\n", values);
    }

    private static bool HasAncestor(Transform transform, string objectName)
    {
        for (Transform current = transform; current != null; current = current.parent)
            if (current.name == objectName)
                return true;
        return false;
    }

    private static string CollectActiveText(Transform root)
    {
        List<string> values = new List<string>();
        foreach (Text text in root.GetComponentsInChildren<Text>(true))
        {
            if (text.gameObject.activeInHierarchy && !string.IsNullOrEmpty(text.text))
                values.Add(text.text);
        }
        return string.Join("\n", values);
    }

    private sealed class FakeInventoryAccess : IInventoryAccess
    {
        private readonly HashSet<InventoryItemType> items = new HashSet<InventoryItemType>();
        private readonly Dictionary<InventoryItemType, Sprite> sprites = new Dictionary<InventoryItemType, Sprite>();
        public int ItemCount => items.Count;
        public bool HasItem(InventoryItemType type) => items.Contains(type);
        public bool AddItemOnce(InventoryItemType type, Sprite sprite)
        {
            if (!items.Add(type))
                return false;
            sprites[type] = sprite;
            return true;
        }
        public Sprite GetSprite(InventoryItemType type) => sprites.TryGetValue(type, out Sprite sprite) ? sprite : null;
        public bool TryRemoveItem(InventoryItemType type)
        {
            sprites.Remove(type);
            return items.Remove(type);
        }
        public bool TryReplacePair(
            InventoryItemType first,
            InventoryItemType second,
            InventoryItemType replacement,
            Sprite replacementSprite) => false;
        public bool TrySelectItem(InventoryItemType type) => HasItem(type);
        public bool TryGetSelectedItem(out InventoryItemType type) { type = default(InventoryItemType); return false; }
        public void ClearSelection() { }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
