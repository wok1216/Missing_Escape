#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class Room2ManualQaCorrectionsBatchTest
{
    [MenuItem("Tools/Room 2/Run Manual QA Corrections Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            Room2ImageLibraryBuilder.Rebuild();
            TestSingleEnlargerTargetAndContinuousReplacement();
            TestTransientMessageLifecycle();
            TestOldPhotoPresentationLabels();
            TestKeypadDismissalAndUnlockFlow();
            TestDoorTransitionEligibilityAndBuildSettings();
            Debug.Log("[Room2ManualQaCorrectionsBatchTest] PASS - ROOM2 manual QA corrections verified.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestSingleEnlargerTargetAndContinuousReplacement()
    {
        using (Room2Harness harness = Room2Harness.Create())
        {
            harness.Inventory.AddItemOnce(InventoryItemType.SinkPhoto1, null);
            harness.Inventory.AddItemOnce(InventoryItemType.SinkPhoto2, null);
            harness.Inventory.AddItemOnce(InventoryItemType.SinkPhoto3, null);
            harness.Inventory.AddItemOnce(InventoryItemType.SinkPhoto4, null);
            harness.Inventory.AddItemOnce(InventoryItemType.OldMetalHook, null);
            Require(harness.Controller.CollectHook() == Room2ActionResult.Success &&
                    harness.Controller.UseItemOnTarget(InventoryItemType.OldMetalHook, Room2ItemUseTarget.Sink) == ItemUseResult.Success,
                "Setup could not drain sink for photo collection.");
            Require(harness.Controller.CollectSinkPhotos() == Room2ActionResult.Success,
                "Setup could not mark sink photos collected for enlarger use.");
            Require(harness.View.ActivateHotspot("SinkArea") && harness.View.ActivateHotspot("EnlargerCloseup"),
                "Setup could not reach enlarger closeup.");
            Require(HasExactly(harness.View.ActiveHotspotIds, "EnlargerPhotoTarget"),
                "Enlarger closeup must expose one coherent click/drop target rather than split regions.");
            Require(harness.View.ActivateHotspot("EnlargerPhotoTarget") && !harness.View.IsFieldModalOpen &&
                    harness.View.CurrentSurface == Room2ViewSurface.EnlargerReveal &&
                    harness.View.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.BaseFloor,
                "Enlarger use choice did not preserve the empty projected-floor view.");
            harness.View.NavigateBack();
            Require(harness.View.CurrentSurface == Room2ViewSurface.EnlargerCloseup,
                "Back from empty projected-floor view did not return to enlarger closeup.");

            Vector2 drop = CenterOf(harness.Root.transform, "Hotspot_EnlargerCloseup_EnlargerPhotoTarget");
            Require(harness.View.UseItemOnTargetAtScreenPosition(InventoryItemType.PhotoFragment, drop) == ItemUseResult.WrongItem &&
                    harness.View.CurrentSurface == Room2ViewSurface.EnlargerCloseup,
                "Wrong old-photo fragment drop changed the enlarger closeup.");
            Require(harness.View.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto1, new Vector2(1f, 1f)) == ItemUseResult.WrongItem &&
                    harness.View.CurrentSurface == Room2ViewSurface.EnlargerCloseup,
                "Outside drop fabricated an enlarger result.");
            Require(harness.View.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto1, drop) == ItemUseResult.Success &&
                    harness.View.CurrentSurface == Room2ViewSurface.EnlargerReveal &&
                    harness.View.ActiveMappingLabel == string.Empty && !harness.View.IsEnlargerMagnified &&
                    harness.View.IsEnlargeButtonVisible &&
                    harness.View.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo1,
                "First valid sink-photo drop did not open the loaded photo state.");
            Require(harness.View.ClickEnlargeButtonForTesting() == Room2ActionResult.Success &&
                    harness.View.ActiveMappingLabel == "Z=3" && harness.View.IsEnlargerMagnified,
                "Explicit enlarge button did not reveal Photo1 mapping.");
            Require(harness.Inventory.HasItem(InventoryItemType.SinkPhoto1),
                "Photo result flow consumed the retained sink photo.");

            Vector2 replacementDrop = CenterOf(harness.Root.transform, "Hotspot_EnlargerReveal_EnlargerWorkspacePhotoTarget");
            int historyDepth = harness.View.HistoryDepth;
            Require(harness.View.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto2, replacementDrop) == ItemUseResult.Success &&
                    harness.View.CurrentSurface == Room2ViewSurface.EnlargerReveal &&
                    harness.View.ActiveMappingLabel == string.Empty && !harness.View.IsEnlargerMagnified &&
                    harness.View.IsEnlargeButtonVisible &&
                    harness.View.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo2 &&
                    harness.View.HistoryDepth == historyDepth,
                "Result view was not a compatible single replacement target that resets to loaded Photo2.");
            Require(harness.View.ClickEnlargeButtonForTesting() == Room2ActionResult.Success &&
                    harness.View.ActiveMappingLabel == "W=4",
                "Photo2 did not reveal only after explicit enlargement.");
            Require(harness.View.UseItemOnTargetAtScreenPosition(InventoryItemType.SinkPhoto3, replacementDrop) == ItemUseResult.Success &&
                    harness.View.ActiveMappingLabel == string.Empty && !harness.View.IsEnlargerMagnified &&
                    harness.View.IsEnlargeButtonVisible &&
                    harness.View.ActiveEnlargerWorkspaceKind == Room2EnlargerWorkspaceKind.Photo3 &&
                    harness.View.HistoryDepth == historyDepth,
                "Result view replacement pushed history or failed to reset for Photo3.");
        }
    }

    private static void TestTransientMessageLifecycle()
    {
        using (Room2Harness harness = Room2Harness.Create())
        {
            Require(harness.View.ActivateHotspot("DoorArea") && harness.View.ActivateHotspot("DoorExit") &&
                    harness.View.MessageText == "문은 아직 잠겨 있다.",
                "Setup did not produce the locked-door transient message.");
            Require(harness.View.ActivateHotspot("DoorKeypad") && string.IsNullOrEmpty(harness.View.MessageText),
                "Transient door status leaked into the keypad surface.");
            harness.View.SetKeypadInput("12");
            harness.View.NavigateBack();
            Require(harness.View.CurrentSurface == Room2ViewSurface.DoorCloseup && string.IsNullOrEmpty(harness.View.MessageText) &&
                    string.IsNullOrEmpty(harness.View.KeypadInputText),
                "Back navigation did not clear transient text and keypad entry.");
            Require(harness.View.ActivateHotspot("DoorExit") && harness.View.MessageText == "문은 아직 잠겨 있다.",
                "New hotspot action did not replace cleared transient text with its own message.");
        }
    }

    private static void TestOldPhotoPresentationLabels()
    {
        InventoryItemPresentation left = InventoryItemPresentationCatalog.Get(InventoryItemType.PhotoFragment);
        InventoryItemPresentation right = InventoryItemPresentationCatalog.Get(InventoryItemType.RightOldPhotoFragment);
        Require(left.DisplayName == "오래된 사진 조각 1" && left.ShortDescription.Contains("왼쪽") && left.DetailDescription.Contains("왼쪽"),
            "Left old-photo fragment presentation was not renamed/described as piece 1 left.");
        Require(right.DisplayName == "오래된 사진 조각 2" && right.ShortDescription.Contains("오른쪽") && right.DetailDescription.Contains("오른쪽") &&
                right.ShortDescription.Contains("흐릿") && right.DetailDescription.Contains("흐릿"),
            "Right old-photo fragment presentation was not renamed/described as blurry piece 2 right.");
        Require(left.DisplayName != right.DisplayName,
            "Left and right old-photo fragment presentations are not distinct.");
    }

    private static void TestKeypadDismissalAndUnlockFlow()
    {
        using (Room2Harness harness = Room2Harness.Create())
        {
            Require(harness.View.ActivateHotspot("DoorArea") && harness.View.ActivateHotspot("DoorKeypad"),
                "Setup could not open keypad.");
            harness.View.SetKeypadInput("12");
            harness.View.DismissKeypadForTesting();
            Require(harness.View.CurrentSurface == Room2ViewSurface.Keypad && !harness.View.IsKeypadEntryVisible &&
                    string.IsNullOrEmpty(harness.View.KeypadInputText) && HasExactly(harness.View.ActiveHotspotIds, "KeypadReopen"),
                "Outside keypad dismissal did not keep the keypad closeup with a cleared, reopenable entry panel.");

            Require(harness.View.ActivateHotspot("KeypadReopen") && harness.View.IsKeypadEntryVisible,
                "Could not reopen keypad entry on the same closeup after outside dismissal.");
            Transform keypadEntry = FindByName(harness.Root.transform, "KeypadEntry");
            var codeInput = FindByName(keypadEntry, "CodeInput").GetComponent<UnityEngine.UI.Image>();
            Require(codeInput.color.a == 0f && codeInput.raycastTarget,
                "Keypad input must not paint over the artwork, but must remain clickable.");
            RectTransform entryRect = codeInput.rectTransform;
            float left = entryRect.anchorMin.x * 1402f;
            float right = entryRect.anchorMax.x * 1402f;
            float top = (1f - entryRect.anchorMax.y) * 1122f;
            float bottom = (1f - entryRect.anchorMin.y) * 1122f;
            // Original red glass is approximately (103,53)-(232,92) in the 343x534 art.
            float scale = 1122f / 534f;
            float inset = (1402f - 343f * scale) * .5f;
            Require(left >= inset + 103f * scale && right <= inset + 232f * scale &&
                    top >= 53f * scale && bottom <= 92f * scale,
                "Keypad entry extends outside the artwork's display interior.");
            Canvas keypadCanvas = keypadEntry != null ? keypadEntry.GetComponent<Canvas>() : null;
            Require(keypadCanvas != null && keypadCanvas.overrideSorting && keypadCanvas.sortingOrder > 100,
                "Keypad controls were not layered above the inventory canvas.");
            Transform placeholder = FindByName(harness.Root.transform, "Placeholder");
            Require(placeholder != null && placeholder.GetComponent<Text>()?.text == "----",
                "Keypad input display did not expose a visible empty-state placeholder.");
            string[] keypadHotspots =
            {
                "Hotspot_Keypad_Digit0", "Hotspot_Keypad_Digit1", "Hotspot_Keypad_Digit2", "Hotspot_Keypad_Digit3",
                "Hotspot_Keypad_Digit4", "Hotspot_Keypad_Digit5", "Hotspot_Keypad_Digit6", "Hotspot_Keypad_Digit7",
                "Hotspot_Keypad_Digit8", "Hotspot_Keypad_Digit9", "Hotspot_Keypad_Clear", "Hotspot_Keypad_Submit"
            };
            foreach (string hotspotName in keypadHotspots)
                Require(FindByName(harness.Root.transform, hotspotName)?.GetComponent<Button>() != null,
                    "Missing independent keypad hotspot: " + hotspotName);
            Transform digitThree = FindByName(harness.Root.transform, "Hotspot_Keypad_Digit3");
            digitThree.GetComponent<Button>().onClick.Invoke();
            Require(harness.View.KeypadInputText == "3", "Clicking keypad digit 3 did not append input.");
            harness.View.SetKeypadInput("1111");
            Require(harness.View.SubmitKeypadInput() == Room2ActionResult.IncorrectInput &&
                    harness.View.CurrentSurface == Room2ViewSurface.Keypad && string.IsNullOrEmpty(harness.View.KeypadInputText) &&
                    !harness.Controller.Rules.IsExitUnlocked,
                "Wrong keypad input did not stay retryable on keypad with cleared entry.");
            harness.View.SetKeypadInput("3412");
            Require(harness.View.SubmitKeypadInput() == Room2ActionResult.Success &&
                    harness.Controller.Rules.IsExitUnlocked && harness.View.IsKeypadUnlockedVisual &&
                    harness.View.CurrentSurface == Room2ViewSurface.Keypad && harness.View.IsKeypadEntryVisible &&
                    harness.View.IsKeypadReleasePending && harness.View.MessageText.Contains("잠금이 풀렸다"),
                "Correct keypad input did not hold unlock feedback on the keypad closeup.");
            Require(!harness.View.ActivateHotspot("KeypadReopen"),
                "Unlocked keypad entry remained reopenable during release feedback.");
            harness.View.CompletePendingKeypadReleaseForTesting();
            Require(harness.View.CurrentSurface == Room2ViewSurface.DoorCloseup && !harness.View.IsKeypadReleasePending &&
                    harness.TransitionCount == 0 && !harness.View.ActivateHotspot("DoorKeypad"),
                "Unlock feedback did not return automatically to the door closeup and clear its message.");
        }
    }

    private static void TestDoorTransitionEligibilityAndBuildSettings()
    {
        using (Room2Harness locked = Room2Harness.Create())
        {
            Require(locked.View.ActivateHotspot("DoorArea") && locked.View.ActivateHotspot("DoorExit") &&
                    locked.TransitionCount == 0 && locked.View.MessageText == "문은 아직 잠겨 있다.",
                "Locked exit did not refuse without transition.");
        }

        using (Room2Harness missingLeft = Room2Harness.Create())
        {
            missingLeft.Inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null);
            missingLeft.Controller.CollectRightOldPhotoPiece();
            missingLeft.Controller.SubmitKeypad("3412");
            Require(missingLeft.View.ActivateHotspot("DoorArea") && missingLeft.View.ActivateHotspot("DoorExit") &&
                    missingLeft.TransitionCount == 0 && missingLeft.View.MessageText == "아직 확인하지 않은 게 있는 것 같다.",
                "Unlocked exit without left piece did not give the precise refusal.");
        }

        using (Room2Harness missingRight = Room2Harness.Create())
        {
            missingRight.Inventory.AddItemOnce(InventoryItemType.PhotoFragment, null);
            missingRight.Controller.SubmitKeypad("3412");
            Require(missingRight.View.ActivateHotspot("DoorArea") && missingRight.View.ActivateHotspot("DoorExit") &&
                    missingRight.TransitionCount == 0 && missingRight.View.MessageText == "아직 확인하지 않은 게 있는 것 같다.",
                "Unlocked exit without right piece did not give the precise refusal.");
        }

        using (Room2Harness eligible = Room2Harness.Create())
        {
            eligible.Inventory.AddItemOnce(InventoryItemType.PhotoFragment, null);
            eligible.Inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null);
            eligible.Controller.CollectRightOldPhotoPiece();
            Require(eligible.View.ActivateHotspot("DoorArea") && eligible.View.ActivateHotspot("DoorKeypad"),
                "Could not reach keypad for automatic completion test.");
            Require(eligible.View.SubmitKeypad("3412") == Room2ActionResult.Success &&
                    eligible.View.IsKeypadReleasePending && eligible.TransitionCount == 0,
                "Completion skipped unlock feedback.");
            eligible.View.CompletePendingKeypadReleaseForTesting();
            Require(eligible.TransitionCount == 1,
                "Eligible unlock release did not request completion without a door click.");
            Require(eligible.View.ActivateHotspot("DoorExit") && eligible.TransitionCount == 1,
                "Repeated eligible exit activation duplicated the ROOM3 transition.");
            Require(eligible.Inventory.HasItem(InventoryItemType.PhotoFragment) && eligible.Inventory.HasItem(InventoryItemType.RightOldPhotoFragment),
                "ROOM2 transition path consumed old-photo fragments before ROOM3 handoff.");
        }

        bool hasRoom2 = false;
        bool hasRoom3 = false;
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && scene.path == "Assets/Scenes/Room2.unity") hasRoom2 = true;
            if (scene.enabled && scene.path == "Assets/Scenes/Room3.unity") hasRoom3 = true;
        }
        Require(hasRoom2 && hasRoom3,
            "EditorBuildSettings does not include enabled Room2 and Room3 scenes.");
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

    private sealed class Room2Harness : IDisposable
    {
        public readonly GameObject Root;
        public readonly FakeInventoryAccess Inventory;
        public readonly Room2GameController Controller;
        public readonly Room2View View;
        public int TransitionCount { get; private set; }

        private Room2Harness(GameObject root, FakeInventoryAccess inventory, Room2GameController controller, Room2View view)
        {
            Root = root;
            Inventory = inventory;
            Controller = controller;
            View = view;
        }

        public static Room2Harness Create()
        {
            Room2ImageLibrary library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
            GameObject root = new GameObject("Room2ManualQaCorrectionsBatchTest_View");
            FakeInventoryAccess inventory = new FakeInventoryAccess();
            Room2GameController controller = new Room2GameController(inventory);
            Room2View view = root.AddComponent<Room2View>();
            Room2Harness harness = new Room2Harness(root, inventory, controller, view);
            view.Initialize(controller, null, library, () => harness.TransitionCount++);
            return harness;
        }

        public void Dispose()
        {
            if (Root != null)
                UnityEngine.Object.DestroyImmediate(Root);
        }
    }

    private sealed class FakeInventoryAccess : IInventoryAccess
    {
        private readonly HashSet<InventoryItemType> items = new HashSet<InventoryItemType>();
        public bool HasItem(InventoryItemType type) => items.Contains(type);
        public bool AddItemOnce(InventoryItemType type, Sprite sprite) => items.Add(type);
        public bool TryRemoveItem(InventoryItemType type) => items.Remove(type);
        public bool TryReplacePair(InventoryItemType first, InventoryItemType second, InventoryItemType replacement, Sprite replacementSprite) => false;
        public bool TrySelectItem(InventoryItemType type) => HasItem(type);
        public bool TryGetSelectedItem(out InventoryItemType type) { type = default(InventoryItemType); return false; }
        public void ClearSelection() { }
    }
}
#endif
