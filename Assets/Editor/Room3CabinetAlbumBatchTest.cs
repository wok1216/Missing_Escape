#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public static class Room3CabinetAlbumBatchTest
{
    [MenuItem("Tools/Room 3/Run Cabinet Album Test")]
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
        VerifyCabinetLockPlayerPath();
        CleanupTransientObjects();
        EnsureEventSystem();
        VerifyAlbumDiscoveryModalAndInventoryBoundaries();
        CleanupTransientObjects();
        Debug.Log("[Room3CabinetAlbumBatchTest] PASS - ROOM3 cabinet lock UI, unlock retirement, and activity-album discovery verified.");
    }

    private static void VerifyCabinetLockPlayerPath()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.centerWall = MakeSprite("center-locked", Color.blue);
        library.cabinetOpen = MakeSprite("center-cabinet-open", Color.green);
        library.cabinetLetterLockBlank = MakeSprite("cabinet-lock-blank", Color.gray);

        GameObject viewRoot = new GameObject("Room3CabinetAlbum_View");
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, null, library);

        Require(view.ActivateHotspot("GoCenterWall"), "CenterWall navigation failed.");
        Require(!view.IsAlbumHotspotAvailable, "Album hotspot was active before cabinet unlock.");
        Require(view.ActivateHotspot("GoCabinetLock"), "Cabinet lock hotspot was not always inspectable before board completion.");
        Require(view.CurrentSurface == Room3ViewSurface.CabinetLock && view.HistoryDepth == 2, "CabinetLock navigation/history failed.");
        Require(view.CurrentBackgroundSprite == library.cabinetLetterLockBlank, "CabinetLock did not use supplied blank lock art.");
        Require(RenderedLock(view) == "CDERC", "Initial cabinet lock values were not rendered from Rules as CDERC.");
        Require(view.IsCabinetLockPositionControlActive(0), "Initial lock controls were not active.");
        Require(!controller.Rules.IsBoardComplete, "Board unexpectedly complete before early cabinet attempt.");

        view.GetCabinetLockNextButton(0).onClick.Invoke();
        Require(RenderedLock(view) == "DDERC" && !controller.Rules.IsCabinetUnlocked, "Next button did not cycle position 0 independently.");
        Require(!view.IsCabinetReleaseFeedbackVisible && !view.MessageText.Contains("풀렸다") && !view.MessageText.Contains("ALBUM"),
            "Wrong arrangement showed success feedback or leaked the answer.");
        view.GetCabinetLockPreviousButton(0).onClick.Invoke();
        Require(RenderedLock(view) == "CDERC", "Previous button did not wrap position 0 back independently.");
        view.GetCabinetLockPreviousButton(0).onClick.Invoke();
        Require(RenderedLock(view) == "MDERC", "Previous button did not wrap C to M using Rules candidate order.");
        view.GetCabinetLockNextButton(0).onClick.Invoke();
        Require(RenderedLock(view) == "CDERC", "Next button did not wrap M back to C.");

        SolveWithActualButtons(view);
        Require(controller.Rules.IsCabinetUnlocked && controller.Rules.IsCabinetLockRetired, "Actual cabinet buttons did not auto-unlock and retire.");
        Require(view.IsCabinetReleaseFeedbackVisible && view.MessageText.Contains("풀렸다"), "Unlock release feedback was not observable.");
        Require(RenderedLock(view) == "ALBUM", "Solved lock did not render final values.");
        for (int i = 0; i < 5; i++)
            Require(!view.IsCabinetLockPositionControlActive(i), "Retired cabinet controls remained active at position " + i + ".");

        string solved = RenderedLock(view);
        view.GetCabinetLockNextButton(0).onClick.Invoke();
        Require(RenderedLock(view) == solved && controller.Rules.IsCabinetUnlocked, "Post-unlock button mutation relocked or changed values.");
        Require(!controller.Rules.IsBoardComplete && controller.Rules.IsCabinetUnlocked, "Board completion and cabinet unlock were not separate facts.");

        Require(view.IsReleaseTransitionPending && view.CurrentSurface == Room3ViewSurface.CabinetLock,
            "Cabinet unlock did not hold the solved lock view for release feedback.");
        view.CompletePendingReleaseForTesting();
        Require(!view.IsReleaseTransitionPending && view.CurrentSurface == Room3ViewSurface.CenterWall,
            "Cabinet unlock did not return automatically to CenterWall after feedback.");
        Require(view.CurrentBackgroundSprite == library.centerWall && view.IsCenterWallCabinetOpenLayerVisible,
            "CenterWall did not retain its base while showing the cabinet-open layer.");
        Require(!view.ActivateHotspot("GoCabinetLock"), "Retired cabinet lock hotspot remained manipulable.");
        Require(view.IsAlbumHotspotAvailable, "Album hotspot was not active after cabinet unlock.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void VerifyAlbumDiscoveryModalAndInventoryBoundaries()
    {
        Room3ImageLibrary library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
        library.centerWall = MakeSprite("center-locked", Color.blue);
        library.cabinetOpen = MakeSprite("center-cabinet-open", Color.green);
        library.cabinetLetterLockBlank = MakeSprite("cabinet-lock-blank", Color.gray);

        GameObject inventoryRoot = new GameObject("Room3CabinetAlbum_Inventory");
        InventoryManager inventory = inventoryRoot.AddComponent<InventoryManager>();
        inventory.Open();
        Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Could not add left old-photo piece.");
        Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Could not add right old-photo piece.");

        GameObject viewRoot = new GameObject("Room3CabinetAlbum_AlbumView");
        Room3GameController controller = new Room3GameController(inventory, null, library.InventorySpriteFor);
        Room3View view = viewRoot.AddComponent<Room3View>();
        view.Initialize(controller, inventory, library);

        Require(controller.InspectAlbum() == Room3ActionResult.MissingPrerequisite,
            "Direct controller album inspect should refuse while locked.");
        Require(!controller.Rules.IsAlbumInspected && !controller.Rules.IsCutOutDiscovered && !inventory.HasItem(InventoryItemType.CombinedOldPhoto),
            "Locked album inspect mutated album or inventory state.");

        Require(view.ActivateHotspot("GoCenterWall"), "CenterWall navigation failed for album test.");
        Require(!view.ActivateHotspot("GoActivityAlbum"), "Album hotspot activated before unlock.");
        Require(view.ActivateHotspot("GoCabinetLock"), "Could not navigate to CabinetLock for album test.");
        SolveWithActualButtons(view);
        view.CompletePendingReleaseForTesting();
        Require(view.CurrentSurface == Room3ViewSurface.CenterWall, "Cabinet unlock did not return to CenterWall after feedback.");
        Require(view.ActivateHotspot("GoActivityAlbum"), "Album hotspot did not navigate after unlock.");
        Require(view.CurrentSurface == Room3ViewSurface.ActivityAlbum && view.HistoryDepth >= 2, "ActivityAlbum navigation/history failed.");
        Require(view.IsBackgroundPlaceholderVisible, "ActivityAlbum null art did not show localized placeholder.");
        Require(view.NavigateBack() && view.CurrentSurface == Room3ViewSurface.CenterWall, "Back did not return ActivityAlbum to CenterWall.");
        Require(view.ActivateHotspot("GoActivityAlbum"), "Could not re-enter ActivityAlbum.");

        Require(view.ActivateHotspot("ActivityAlbumInvestigation"), "ActivityAlbum investigation hotspot did not open modal.");
        Require(view.IsFieldModalOpen && view.GetFieldModalActionLabel(0) == "확인한다" && view.GetFieldModalActionLabel(1) == "조사한다" && view.GetFieldModalActionLabel(2) == "취소",
            "Album modal labels were not exact.");
        view.InvokeFieldModalAction(0);
        Require(!controller.Rules.IsAlbumInspected && !controller.Rules.IsCutOutDiscovered && inventory.HasItem(InventoryItemType.PhotoFragment) && inventory.HasItem(InventoryItemType.RightOldPhotoFragment),
            "Album inspect-only mutated discovery or old-photo inventory.");
        Require(view.ActivateHotspot("ActivityAlbumInvestigation"), "Album modal did not reopen after inspect-only.");
        view.InvokeFieldModalAction(2);
        Require(!controller.Rules.IsAlbumInspected && !controller.Rules.IsCutOutDiscovered, "Album cancel mutated discovery state.");

        Require(view.ActivateHotspot("ActivityAlbumInvestigation"), "Album modal did not open for successful investigation.");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsAlbumInspected && controller.Rules.IsCutOutDiscovered && controller.Rules.IsPhotoCombinationEnabled,
            "Successful album investigation did not persist album/cut-out/combination-enabled facts.");
        Require(view.IsActivityAlbumIdentityVisible && view.ActivityAlbumEarnedText.Contains("2014 축제 준비위원회") && view.ActivityAlbumEarnedText.Contains("2014.09.21"),
            "Earned album title/date text was missing or wrong.");
        Require(view.IsActivityAlbumCutOutVisible && view.ActivityAlbumCutOutText.Contains("비어") && view.ActivityAlbumCutOutText.Contains("오려"),
            "Earned cut-out discovery text was missing.");
        Require(inventory.HasItem(InventoryItemType.PhotoFragment) && inventory.HasItem(InventoryItemType.RightOldPhotoFragment) && !inventory.HasItem(InventoryItemType.CombinedOldPhoto),
            "Album discovery created/consumed old-photo inventory in this slice.");

        int countBeforeReinspect = inventory.ItemCount;
        Require(view.ActivateHotspot("ActivityAlbumInvestigation"), "Album modal did not reopen for reinspection.");
        view.InvokeFieldModalAction(1);
        Require(controller.Rules.IsAlbumInspected && controller.Rules.IsCutOutDiscovered && inventory.ItemCount == countBeforeReinspect &&
                inventory.HasItem(InventoryItemType.PhotoFragment) && inventory.HasItem(InventoryItemType.RightOldPhotoFragment) && !inventory.HasItem(InventoryItemType.CombinedOldPhoto),
            "Reinspect duplicated state, altered inventory, or created CombinedOldPhoto.");

        UnityEngine.Object.DestroyImmediate(viewRoot);
        UnityEngine.Object.DestroyImmediate(inventoryRoot);
        UnityEngine.Object.DestroyImmediate(library);
    }

    private static void SolveWithActualButtons(Room3View view)
    {
        for (int i = 0; i < 4; i++)
            view.GetCabinetLockNextButton(0).onClick.Invoke();
        for (int i = 0; i < 4; i++)
            view.GetCabinetLockNextButton(1).onClick.Invoke();
        for (int i = 0; i < 4; i++)
            view.GetCabinetLockNextButton(2).onClick.Invoke();
        for (int i = 0; i < 4; i++)
            view.GetCabinetLockNextButton(3).onClick.Invoke();
        view.GetCabinetLockPreviousButton(4).onClick.Invoke();
    }

    private static string RenderedLock(Room3View view)
    {
        return view.GetCabinetLockRenderedValue(0) + view.GetCabinetLockRenderedValue(1) +
            view.GetCabinetLockRenderedValue(2) + view.GetCabinetLockRenderedValue(3) +
            view.GetCabinetLockRenderedValue(4);
    }

    private sealed class FakeInventory : IInventoryAccess
    {
        private readonly HashSet<InventoryItemType> items = new HashSet<InventoryItemType>();
        public int ItemCount => items.Count;
        public bool HasItem(InventoryItemType type) => items.Contains(type);
        public bool AddItemOnce(InventoryItemType type, Sprite sprite) => items.Add(type);
        public bool TryRemoveItem(InventoryItemType type) => items.Remove(type);
        public bool TryReplacePair(InventoryItemType first, InventoryItemType second, InventoryItemType replacement, Sprite replacementSprite) => false;
        public bool TrySelectItem(InventoryItemType type) => HasItem(type);
        public bool TryGetSelectedItem(out InventoryItemType type)
        {
            type = default(InventoryItemType);
            return false;
        }
        public void ClearSelection() { }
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

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            if (EventSystem.current.GetComponent<InputSystemUIInputModule>() == null)
                EventSystem.current.gameObject.AddComponent<InputSystemUIInputModule>();
            return;
        }
        GameObject eventSystemObject = new GameObject("Room3CabinetAlbumEventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static void CleanupTransientObjects()
    {
        foreach (Room3View view in UnityEngine.Object.FindObjectsByType<Room3View>(FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(view.gameObject);
        foreach (InventoryManager manager in UnityEngine.Object.FindObjectsByType<InventoryManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            UnityEngine.Object.DestroyImmediate(manager.gameObject);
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
