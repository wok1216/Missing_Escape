#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class InventoryCombinationBatchTest
{
    [MenuItem("Tools/Inventory/Run Combination Seam Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            TestNewItemIdentitiesAndPresentation();
            TestPrimitiveReplacementSuccessBothOrdersAndEvents();
            TestPrimitiveFailureRollback();
            TestPolicyRegistrationPrecedenceReplacementAndUnregistration();
            TestPolicyFallbackAndSuccessfulGesturePath();
            TestRoom1NewspaperCombinationThroughPublicSelection();
            Debug.Log("[InventoryCombinationBatchTest] PASS - generic pair replacement and owner-scoped combination policies verified.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestNewItemIdentitiesAndPresentation()
    {
        Require((int)InventoryItemType.InterviewRecord == 7 &&
                (int)InventoryItemType.BetrayalNote == 8 &&
                (int)InventoryItemType.StudentId == 9,
            "ROOM1 baseline item identities changed.");
        Require((int)InventoryItemType.OldMetalHook == 10, "ROOM2/3 item identities must follow the ROOM1 baseline range.");
        Require((int)InventoryItemType.RightOldPhotoFragment == 15, "Right old-photo value changed.");
        Require((int)InventoryItemType.Room3LetterL == 16, "Room3LetterL value changed.");
        Require((int)InventoryItemType.Room3LetterB == 17, "Room3LetterB value changed.");
        Require((int)InventoryItemType.Room3LetterU == 18, "Room3LetterU value changed.");
        Require((int)InventoryItemType.Room3LetterM == 19, "Room3LetterM value changed.");
        Require((int)InventoryItemType.CombinedOldPhoto == 20, "CombinedOldPhoto value changed.");
        Require((int)InventoryItemType.CleanTissue == 21, "CleanTissue value changed.");
        Require((int)InventoryItemType.StudentInterviewNotice == 22, "StudentInterviewNotice value changed.");

        Require(InventoryItemPresentationCatalog.Get(InventoryItemType.PhotoFragment).DetailDescription.Contains("왼쪽"),
            "PhotoFragment no longer presents as the left old-photo fragment.");
        Require(InventoryItemPresentationCatalog.Get(InventoryItemType.RightOldPhotoFragment).DetailDescription.Contains("오른쪽"),
            "RightOldPhotoFragment no longer presents as the right old-photo fragment.");
        Require(InventoryItemPresentationCatalog.Get(InventoryItemType.Room3LetterL).DisplayName.Contains("L") &&
                InventoryItemPresentationCatalog.Get(InventoryItemType.Room3LetterB).DisplayName.Contains("B") &&
                InventoryItemPresentationCatalog.Get(InventoryItemType.Room3LetterU).DisplayName.Contains("U") &&
                InventoryItemPresentationCatalog.Get(InventoryItemType.Room3LetterM).DisplayName.Contains("M"),
            "ROOM3 letter item presentations do not expose distinct letter identities.");
        Require(InventoryItemPresentationCatalog.Get(InventoryItemType.CombinedOldPhoto).DisplayName.Contains("오래된 사진"),
            "CombinedOldPhoto presentation is missing old-photo identity.");
        Require(InventoryItemPresentationCatalog.Get(InventoryItemType.CleanTissue).DisplayName.Contains("휴지"),
            "CleanTissue presentation is missing tissue identity.");
        InventoryItemPresentation notice = InventoryItemPresentationCatalog.Get(InventoryItemType.StudentInterviewNotice);
        Require(notice.DisplayName == "학생 면담 통지서" && notice.DetailDescription.Contains("작성일") &&
                notice.DetailDescription.Contains("2019-05-17") && notice.DetailDescription.Contains("실제 면담일") &&
                notice.DetailDescription.Contains("2019-05-20") && !notice.DetailDescription.Contains("ROOM4"),
            "StudentInterviewNotice presentation did not distinguish creation and actual interview dates without ROOM4 implication.");
    }

    private static void TestPrimitiveReplacementSuccessBothOrdersAndEvents()
    {
        Sprite replacementSprite = MakeSprite();
        using (ManagerScope scope = new ManagerScope("InventoryCombination_PrimitiveA"))
        {
            InventoryManager inventory = scope.Inventory;
            int added = 0;
            int combined = 0;
            inventory.ItemAdded += _ => added++;
            inventory.ItemCombined += _ => combined++;
            Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Setup could not add left photo.");
            Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Setup could not add right photo.");
            added = 0;
            Require(inventory.TryReplacePair(InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment,
                    InventoryItemType.CombinedOldPhoto, replacementSprite),
                "TryReplacePair refused a valid left/right old-photo pair.");
            Require(inventory.ItemCount == 1 && inventory.HasItem(InventoryItemType.CombinedOldPhoto) &&
                    !inventory.HasItem(InventoryItemType.PhotoFragment) && !inventory.HasItem(InventoryItemType.RightOldPhotoFragment),
                "TryReplacePair did not atomically replace only the requested pair.");
            Require(!inventory.TryGetSelectedItem(out _) && !inventory.IsCardOpen && !inventory.IsDetailOpen,
                "Successful TryReplacePair left selection or transient card state active.");
            Require(added == 0 && combined == 0, "Primitive TryReplacePair emitted ItemAdded or ItemCombined.");
        }

        using (ManagerScope scope = new ManagerScope("InventoryCombination_PrimitiveB"))
        {
            InventoryManager inventory = scope.Inventory;
            Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Setup could not add right photo first.");
            Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Setup could not add left photo second.");
            Require(inventory.TryReplacePair(InventoryItemType.RightOldPhotoFragment, InventoryItemType.PhotoFragment,
                    InventoryItemType.CombinedOldPhoto, replacementSprite),
                "TryReplacePair refused the reversed input order.");
            Require(inventory.HasItem(InventoryItemType.CombinedOldPhoto) && inventory.ItemCount == 1,
                "Reversed input order did not create exactly one replacement.");
        }
    }

    private static void TestPrimitiveFailureRollback()
    {
        Sprite replacementSprite = MakeSprite();
        using (ManagerScope scope = new ManagerScope("InventoryCombination_Rollback"))
        {
            InventoryManager inventory = scope.Inventory;
            Require(inventory.AddItemOnce(InventoryItemType.Phone, null), "Setup could not add phone.");
            Require(inventory.AddItemOnce(InventoryItemType.USB, null), "Setup could not add USB.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.USB), "Setup could not open USB card.");
            int count = inventory.ItemCount;
            int events = 0;
            inventory.ItemAdded += _ => events++;
            inventory.ItemCombined += _ => events++;
            inventory.ItemUsed += _ => events++;

            Require(!inventory.TryReplacePair(InventoryItemType.USB, InventoryItemType.Newspaper,
                    InventoryItemType.CombinedOldPhoto, replacementSprite),
                "Missing second input was not refused.");
            AssertUnchangedFailureState(inventory, count, events, 0, InventoryItemType.USB, "missing input");

            Require(!inventory.TryReplacePair(InventoryItemType.USB, InventoryItemType.USB,
                    InventoryItemType.CombinedOldPhoto, replacementSprite),
                "Duplicate input type was not refused.");
            AssertUnchangedFailureState(inventory, count, events, 0, InventoryItemType.USB, "duplicate input type");

            Require(inventory.AddItem(InventoryItemType.USB, null), "Setup could not add duplicate USB entry.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.USB), "Setup could not restore USB card after duplicate add.");
            count = inventory.ItemCount;
            int duplicateBaselineEvents = events;
            Require(!inventory.TryReplacePair(InventoryItemType.USB, InventoryItemType.Phone,
                    InventoryItemType.CombinedOldPhoto, replacementSprite),
                "Duplicate inventory entry was not refused.");
            AssertUnchangedFailureState(inventory, count, events, duplicateBaselineEvents, InventoryItemType.USB, "duplicate inventory entry");
        }

        using (ManagerScope scope = new ManagerScope("InventoryCombination_ExistingReplacement"))
        {
            InventoryManager inventory = scope.Inventory;
            Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Setup could not add left photo.");
            Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Setup could not add right photo.");
            Require(inventory.AddItemOnce(InventoryItemType.CombinedOldPhoto, null), "Setup could not add existing replacement.");
            int count = inventory.ItemCount;
            int events = 0;
            inventory.ItemAdded += _ => events++;
            inventory.ItemCombined += _ => events++;
            Require(!inventory.TryReplacePair(InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment,
                    InventoryItemType.CombinedOldPhoto, replacementSprite),
                "Existing replacement was not refused.");
            Require(inventory.ItemCount == count && inventory.HasItem(InventoryItemType.PhotoFragment) &&
                    inventory.HasItem(InventoryItemType.RightOldPhotoFragment) && inventory.HasItem(InventoryItemType.CombinedOldPhoto) &&
                    events == 0,
                "Existing-replacement refusal mutated ownership or emitted events.");
        }
    }

    private static void TestPolicyRegistrationPrecedenceReplacementAndUnregistration()
    {
        using (ManagerScope scope = new ManagerScope("InventoryCombination_Registration"))
        {
            InventoryManager inventory = scope.Inventory;
            object ownerA = new object();
            object ownerB = new object();
            Require(inventory.RegisterCombinationPolicy(ownerA, new FixedPairPolicy(InventoryItemType.USB, InventoryItemType.Phone,
                    InventoryItemType.CombinedOldPhoto)),
                "First owner policy registration failed.");
            Require(!inventory.RegisterCombinationPolicy(ownerA, new FixedPairPolicy(InventoryItemType.USB, InventoryItemType.Phone,
                    InventoryItemType.CleanTissue)),
                "Duplicate owner policy registration was allowed.");
            Require(inventory.RegisterCombinationPolicy(ownerB, new FixedPairPolicy(InventoryItemType.USB, InventoryItemType.Phone,
                    InventoryItemType.StudentInterviewNotice)),
                "Second owner policy registration failed.");
            RequireCombination(inventory, InventoryItemType.CombinedOldPhoto, "stable first-owner precedence");

            Require(inventory.ReplaceCombinationPolicy(ownerA, new FixedPairPolicy(InventoryItemType.USB, InventoryItemType.Phone,
                    InventoryItemType.CleanTissue)),
                "Owner policy replacement failed.");
            RequireCombination(inventory, InventoryItemType.CleanTissue, "replacement at same precedence slot");

            Require(inventory.UnregisterCombinationPolicy(ownerA), "Owner policy unregistration failed.");
            RequireCombination(inventory, InventoryItemType.StudentInterviewNotice, "unregistration exposing next stable owner");

            GameObject unityOwner = new GameObject("InventoryCombination_DestroyedOwner");
            Require(inventory.RegisterCombinationPolicy(unityOwner, new FixedPairPolicy(InventoryItemType.Newspaper, InventoryItemType.USB,
                    InventoryItemType.CleanTissue)),
                "Unity owner registration failed.");
            int countWithDestroyedOwner = inventory.CombinationPolicyCount;
            UnityEngine.Object.DestroyImmediate(unityOwner);
            Require(inventory.CombinationPolicyCount == countWithDestroyedOwner - 1,
                "Destroyed Unity owner policy was not pruned safely.");

            RequireThrows(() => inventory.RegisterCombinationPolicy(null, new NotHandledPolicy()), "Null owner registration did not throw.");
            RequireThrows(() => inventory.RegisterCombinationPolicy(new object(), null), "Null policy registration did not throw.");
        }
    }

    private static void TestPolicyFallbackAndSuccessfulGesturePath()
    {
        using (ManagerScope scope = new ManagerScope("InventoryCombination_Gesture"))
        {
            InventoryManager inventory = scope.Inventory;
            object owner = new object();
            Require(inventory.RegisterCombinationPolicy(owner, new NotHandledPolicy()), "NotHandled policy registration failed.");
            Require(inventory.AddItemOnce(InventoryItemType.Phone, null), "Setup could not add phone.");
            Require(inventory.AddItemOnce(InventoryItemType.USB, null), "Setup could not add USB.");
            int combined = 0;
            inventory.ItemCombined += _ => combined++;
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.Phone), "Could not select first fallback item.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.USB), "NotHandled fallback did not select/open second item.");
            Require(combined == 0 && inventory.HasItem(InventoryItemType.Phone) && inventory.HasItem(InventoryItemType.USB) &&
                    inventory.CurrentCardType == InventoryItemType.USB && inventory.IsCardOpen,
                "NotHandled fallback lost items, emitted completion, or failed ordinary second-card selection.");

            Require(inventory.ReplaceCombinationPolicy(owner, new RefusedPairPolicy(InventoryItemType.Phone, InventoryItemType.USB)),
                "Policy replacement to Refused failed.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.Phone), "Could not reselect first refused item.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.USB), "Refused fallback did not select/open second item.");
            Require(combined == 0 && inventory.HasItem(InventoryItemType.Phone) && inventory.HasItem(InventoryItemType.USB) &&
                    inventory.CurrentCardType == InventoryItemType.USB && inventory.IsCardOpen,
                "Refused fallback lost items, emitted completion, or failed ordinary second-card selection.");
        }

        using (ManagerScope scope = new ManagerScope("InventoryCombination_GestureSuccess"))
        {
            InventoryManager inventory = scope.Inventory;
            Require(inventory.RegisterCombinationPolicy(new object(), new FixedPairPolicy(InventoryItemType.PhotoFragment,
                    InventoryItemType.RightOldPhotoFragment, InventoryItemType.CombinedOldPhoto)),
                "Old-photo test policy registration failed.");
            Require(inventory.AddItemOnce(InventoryItemType.Phone, null), "Setup could not add unrelated phone.");
            Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Setup could not add left photo.");
            Require(inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null), "Setup could not add right photo.");
            int combined = 0;
            InventoryItemType combinedType = default(InventoryItemType);
            inventory.ItemCombined += type => { combined++; combinedType = type; };
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.PhotoFragment), "Could not select left old-photo fragment.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.RightOldPhotoFragment), "Could not select right old-photo fragment.");
            Require(combined == 1 && combinedType == InventoryItemType.CombinedOldPhoto && inventory.ItemCount == 2 &&
                    inventory.HasItem(InventoryItemType.Phone) && inventory.HasItem(InventoryItemType.CombinedOldPhoto) &&
                    !inventory.HasItem(InventoryItemType.PhotoFragment) && !inventory.HasItem(InventoryItemType.RightOldPhotoFragment) &&
                    !inventory.TryGetSelectedItem(out _) && !inventory.IsCardOpen,
                "Successful policy path did not emit one completion, replace only the pair, and clear selection/card state.");
        }

        using (ManagerScope scope = new ManagerScope("InventoryCombination_SinkRefusal"))
        {
            InventoryManager inventory = scope.Inventory;
            Require(inventory.RegisterCombinationPolicy(new object(), new FixedPairPolicy(InventoryItemType.PhotoFragment,
                    InventoryItemType.RightOldPhotoFragment, InventoryItemType.CombinedOldPhoto)),
                "Old-photo test policy registration failed.");
            Require(inventory.AddItemOnce(InventoryItemType.PhotoFragment, null), "Setup could not add left photo.");
            Require(inventory.AddItemOnce(InventoryItemType.SinkPhoto1, null), "Setup could not add sink photo.");
            int combined = 0;
            inventory.ItemCombined += _ => combined++;
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.PhotoFragment), "Could not select left photo.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.SinkPhoto1), "Sink photo fallback did not open normally.");
            Require(combined == 0 && inventory.HasItem(InventoryItemType.PhotoFragment) && inventory.HasItem(InventoryItemType.SinkPhoto1) &&
                    inventory.CurrentCardType == InventoryItemType.SinkPhoto1,
                "Unrelated sink photo substituted for old-photo policy or did not fallback normally.");
        }
    }

    private static void TestRoom1NewspaperCombinationThroughPublicSelection()
    {
        Sprite sprite = MakeSprite();
        GameObject newspaper = new GameObject("Whole_newspaper");
        newspaper.AddComponent<SpriteRenderer>().sprite = sprite;
        using (ManagerScope scope = new ManagerScope("InventoryCombination_Room1Newspaper"))
        {
            InventoryManager inventory = scope.Inventory;
            inventory.wholeNewspaperRenderer = newspaper.GetComponent<SpriteRenderer>();
            Require(inventory.AddItemOnce(InventoryItemType.TornPiece, null), "Setup could not add torn piece.");
            Require(inventory.AddItemOnce(InventoryItemType.TornNewspaper, null), "Setup could not add torn newspaper.");
            int combined = 0;
            inventory.ItemCombined += type => { if (type == InventoryItemType.WholeNewspaper) combined++; };
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.TornPiece), "Could not select torn piece.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.TornNewspaper), "Could not select torn newspaper.");
            Require(combined == 1 && inventory.ItemCount == 1 && inventory.HasItem(InventoryItemType.WholeNewspaper) &&
                    !inventory.HasItem(InventoryItemType.TornPiece) && !inventory.HasItem(InventoryItemType.TornNewspaper) &&
                    !newspaper.activeSelf,
                "ROOM1 torn newspaper pair did not combine exactly once through public selection and hide the source renderer.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.WholeNewspaper), "Whole newspaper card could not be opened.");
            inventory.ConfirmCard();
            Require(inventory.HasItem(InventoryItemType.WholeNewspaper), "Reading whole newspaper consumed it.");
            Require(inventory.OpenCardForOwnedItem(InventoryItemType.WholeNewspaper), "Whole newspaper could not be reopened after reading.");
        }
        UnityEngine.Object.DestroyImmediate(newspaper);
    }

    private static void AssertUnchangedFailureState(
        InventoryManager inventory,
        int expectedCount,
        int actualEvents,
        int expectedEvents,
        InventoryItemType expectedSelected,
        string label)
    {
        Require(inventory.ItemCount == expectedCount && inventory.HasItem(InventoryItemType.Phone) && inventory.HasItem(InventoryItemType.USB),
            label + " refusal changed inventory ownership facts.");
        Require(inventory.TryGetSelectedItem(out InventoryItemType selected) && selected == expectedSelected && inventory.CurrentCardType == expectedSelected,
            label + " refusal changed selection/card identity.");
        Require(inventory.IsCardOpen && !inventory.IsDetailOpen, label + " refusal changed transient card state.");
        Require(actualEvents == expectedEvents, label + " refusal emitted an event.");
    }

    private static void RequireCombination(InventoryManager inventory, InventoryItemType expectedReplacement, string label)
    {
        Require(inventory.AddItemOnce(InventoryItemType.USB, null), label + ": setup could not add USB.");
        Require(inventory.AddItemOnce(InventoryItemType.Phone, null), label + ": setup could not add Phone.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.USB), label + ": could not select first item.");
        Require(inventory.OpenCardForOwnedItem(InventoryItemType.Phone), label + ": could not select second item.");
        Require(inventory.HasItem(expectedReplacement) && !inventory.HasItem(InventoryItemType.USB) && !inventory.HasItem(InventoryItemType.Phone),
            label + ": wrong policy handled the pair.");
        Require(inventory.TryRemoveItem(expectedReplacement), label + ": cleanup could not remove replacement.");
    }

    private static Sprite MakeSprite()
    {
        Texture2D texture = new Texture2D(2, 2);
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(.5f, .5f));
    }

    private sealed class FixedPairPolicy : IInventoryCombinationPolicy
    {
        private readonly InventoryItemType first;
        private readonly InventoryItemType second;
        private readonly InventoryItemType replacement;

        public FixedPairPolicy(InventoryItemType first, InventoryItemType second, InventoryItemType replacement)
        {
            this.first = first;
            this.second = second;
            this.replacement = replacement;
        }

        public InventoryCombinationResult TryCombine(IInventoryAccess inventory, InventoryItemType candidateFirst, InventoryItemType candidateSecond)
        {
            if (!Matches(candidateFirst, candidateSecond))
                return InventoryCombinationResult.NotHandled();

            return inventory.TryReplacePair(candidateFirst, candidateSecond, replacement, MakeSprite())
                ? InventoryCombinationResult.Replaced(replacement)
                : InventoryCombinationResult.Refused();
        }

        private bool Matches(InventoryItemType candidateFirst, InventoryItemType candidateSecond)
        {
            return (candidateFirst == first && candidateSecond == second) ||
                   (candidateFirst == second && candidateSecond == first);
        }
    }

    private sealed class RefusedPairPolicy : IInventoryCombinationPolicy
    {
        private readonly InventoryItemType first;
        private readonly InventoryItemType second;

        public RefusedPairPolicy(InventoryItemType first, InventoryItemType second)
        {
            this.first = first;
            this.second = second;
        }

        public InventoryCombinationResult TryCombine(IInventoryAccess inventory, InventoryItemType candidateFirst, InventoryItemType candidateSecond)
        {
            return ((candidateFirst == first && candidateSecond == second) ||
                    (candidateFirst == second && candidateSecond == first))
                ? InventoryCombinationResult.Refused()
                : InventoryCombinationResult.NotHandled();
        }
    }

    private sealed class NotHandledPolicy : IInventoryCombinationPolicy
    {
        public InventoryCombinationResult TryCombine(IInventoryAccess inventory, InventoryItemType first, InventoryItemType second)
        {
            return InventoryCombinationResult.NotHandled();
        }
    }

    private sealed class ManagerScope : IDisposable
    {
        public ManagerScope(string name)
        {
            InventoryManager existing = UnityEngine.Object.FindFirstObjectByType<InventoryManager>();
            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing.gameObject);

            GameObject root = new GameObject(name);
            Inventory = root.AddComponent<InventoryManager>();
            Inventory.Open();
        }

        public InventoryManager Inventory { get; }

        public void Dispose()
        {
            if (Inventory != null)
                UnityEngine.Object.DestroyImmediate(Inventory.gameObject);
        }
    }

    private static void RequireThrows(Action action, string message)
    {
        try
        {
            action();
        }
        catch (ArgumentNullException)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
