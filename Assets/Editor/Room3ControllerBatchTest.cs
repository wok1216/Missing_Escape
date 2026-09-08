using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class Room3ControllerBatchTest
{
    [MenuItem("Tools/Room3/Run Room3 Controller Batch Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            TestLetterAcquisition();
            TestBoardUse();
            TestCabinetAlbumDelegation();
            TestOldPhotoPolicy();
            TestCombinedPhotoPlacement();
            TestDirectionNotice();
            TestTissueMirror();
            TestCalendarExit();
            TestRegistryLifecycle();
            Debug.Log("[Room3ControllerBatchTest] PASS - ROOM3 controller transactions verified.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestLetterAcquisition()
    {
        FakeInventory inventory = new FakeInventory();
        Dictionary<InventoryItemType, Sprite> sprites = new Dictionary<InventoryItemType, Sprite>();
        Room3GameController controller = new Room3GameController(inventory, null, type => SpriteFor(sprites, type));

        Require(controller.AcquireLetter(Room3LetterSource.PictureFrame) == Room3ControllerActionResult.MissingPrerequisite,
            "Hidden source acquisition must be refused by rules precheck.");
        Require(!inventory.HasItem(InventoryItemType.Room3LetterL) && !controller.Rules.WasLetterAcquired(Room3BoardLetter.L),
            "Hidden letter refusal mutated inventory or rules.");

        Require(controller.OpenLetterSource(Room3LetterSource.PictureFrame) == Room3ActionResult.Success, "Open L source failed.");
        Require(controller.OpenLetterSource(Room3LetterSource.TvCabinetCompartment) == Room3ActionResult.Success, "Open B source failed.");
        Require(controller.OpenLetterSource(Room3LetterSource.SofaCushion) == Room3ActionResult.Success, "Open U source failed.");
        Require(controller.OpenLetterSource(Room3LetterSource.CoffeeTableMagazine) == Room3ActionResult.Success, "Open M source failed.");
        Require(controller.AcquireLetter(Room3LetterSource.PictureFrame) == Room3ControllerActionResult.Success, "L acquisition failed.");
        Require(controller.AcquireLetter(Room3LetterSource.TvCabinetCompartment) == Room3ControllerActionResult.Success, "B acquisition failed.");
        Require(controller.AcquireLetter(Room3LetterSource.SofaCushion) == Room3ControllerActionResult.Success, "U acquisition failed.");
        Require(controller.AcquireLetter(Room3LetterSource.CoffeeTableMagazine) == Room3ControllerActionResult.Success, "M acquisition failed.");
        Require(inventory.HasItem(InventoryItemType.Room3LetterL) && inventory.HasItem(InventoryItemType.Room3LetterB) &&
                inventory.HasItem(InventoryItemType.Room3LetterU) && inventory.HasItem(InventoryItemType.Room3LetterM),
            "Exact source to letter item mapping was not acquired.");
        Require(controller.Rules.WasLetterAcquired(Room3BoardLetter.L) && controller.Rules.WasLetterAcquired(Room3BoardLetter.B) &&
                controller.Rules.WasLetterAcquired(Room3BoardLetter.U) && controller.Rules.WasLetterAcquired(Room3BoardLetter.M),
            "Letter acquisition did not commit rules.");
        Require(controller.AcquireLetter(Room3LetterSource.PictureFrame) == Room3ControllerActionResult.AlreadyComplete,
            "Duplicate acquired source should be stable AlreadyComplete.");

        FakeInventory rejecting = new FakeInventory { FailAdd = true };
        Room3GameController rejected = new Room3GameController(rejecting);
        rejected.OpenLetterSource(Room3LetterSource.PictureFrame);
        Require(rejected.AcquireLetter(Room3LetterSource.PictureFrame) == Room3ControllerActionResult.InventoryRejected,
            "Inventory add failure must be distinguished from domain refusals.");
        Require(!rejected.Rules.WasLetterAcquired(Room3BoardLetter.L), "Add failure committed letter rules.");
    }

    private static void TestBoardUse()
    {
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = CreateWithAllLetters(inventory);
        inventory.OnRemove = type => Require(!controller.Rules.IsLetterFixed(Room3BoardLetter.L), "Board commit happened before inventory removal.");
        Require(controller.UseItemOnTarget(InventoryItemType.Room3LetterB, Room3ItemUseTarget.LetterBoard) == ItemUseResult.WrongItem,
            "Out-of-order B must be wrong item/input.");
        Require(inventory.HasItem(InventoryItemType.Room3LetterB), "Out-of-order board attempt consumed B.");
        Require(controller.UseItemOnTarget(InventoryItemType.SinkPhoto1, Room3ItemUseTarget.LetterBoard) == ItemUseResult.WrongItem,
            "Sink photo on board must be wrong item.");
        Require(controller.UseItemOnTarget(InventoryItemType.Room3LetterL, Room3ItemUseTarget.LetterBoard) == ItemUseResult.Success,
            "L board placement failed.");
        Require(!inventory.HasItem(InventoryItemType.Room3LetterL) && controller.Rules.IsLetterFixed(Room3BoardLetter.L),
            "Successful L placement did not consume item and commit rules.");
        Require(controller.UseItemOnTarget(InventoryItemType.Room3LetterL, Room3ItemUseTarget.LetterBoard) == ItemUseResult.AlreadyComplete,
            "Already-fixed L should be AlreadyComplete.");
        Require(controller.UseItemOnTarget(InventoryItemType.Room3LetterU, Room3ItemUseTarget.LetterBoard) == ItemUseResult.WrongItem,
            "U before B must be wrong input.");
        Require(inventory.HasItem(InventoryItemType.Room3LetterU), "Wrong order consumed U.");

        FakeInventory unowned = new FakeInventory();
        Room3GameController unownedController = CreateWithAllLetters(unowned, acquireItems: false);
        Require(unownedController.UseItemOnTarget(InventoryItemType.Room3LetterL, Room3ItemUseTarget.LetterBoard) == ItemUseResult.MissingPrerequisite,
            "Acquired history without ownership must be missing prerequisite.");

        FakeInventory rollbackInventory = new FakeInventory();
        Dictionary<InventoryItemType, Sprite> sprites = new Dictionary<InventoryItemType, Sprite>();
        Room3GameController rollback = CreateWithAllLetters(rollbackInventory, type => SpriteFor(sprites, type));
        Sprite expected = rollbackInventory.GetSprite(InventoryItemType.Room3LetterL);
        rollbackInventory.OnRemove = type => rollback.Rules.CommitBoardLetterPlaced(Room3BoardLetter.L);
        Require(rollback.UseItemOnTarget(InventoryItemType.Room3LetterL, Room3ItemUseTarget.LetterBoard) == ItemUseResult.AlreadyComplete,
            "Forced post-remove board commit refusal should surface coherently.");
        Require(rollbackInventory.HasItem(InventoryItemType.Room3LetterL) && ReferenceEquals(expected, rollbackInventory.GetSprite(InventoryItemType.Room3LetterL)),
            "Board rollback did not restore same resolved sprite identity.");
    }

    private static void TestCabinetAlbumDelegation()
    {
        Room3GameController controller = new Room3GameController(new FakeInventory());
        Require(controller.InspectAlbum() == Room3ActionResult.MissingPrerequisite, "Album should require cabinet unlock.");
        SolveCabinet(controller);
        Require(controller.Rules.IsCabinetUnlocked, "Cabinet cycling was not delegated to rules.");
        Require(controller.InspectAlbum() == Room3ActionResult.Success && controller.Rules.IsCutOutDiscovered,
            "Album inspection was not delegated to rules.");
        Require(controller.InspectAlbum() == Room3ActionResult.Success, "Album should be reinspectable.");
    }

    private static void TestOldPhotoPolicy()
    {
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        inventory.AddItemOnce(InventoryItemType.PhotoFragment, null);
        inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null);
        Require(controller.TryCombine(inventory, InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment).Status == InventoryCombinationStatus.Refused,
            "Old-photo combine before cut-out discovery must be typed Refused.");
        Require(inventory.HasItem(InventoryItemType.PhotoFragment) && inventory.HasItem(InventoryItemType.RightOldPhotoFragment) && !controller.Rules.IsCombinedPhotoCreated,
            "Refused pre-discovery combine mutated state.");

        FakeInventory missingInventory = new FakeInventory();
        Room3GameController missing = CreateAfterAlbum(missingInventory);
        Require(missing.TryCombine(missingInventory, InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment).Status == InventoryCombinationStatus.Refused,
            "Missing actual pieces must be Refused.");
        Require(missing.TryCombine(missingInventory, InventoryItemType.SinkPhoto1, InventoryItemType.PhotoFragment).Status == InventoryCombinationStatus.NotHandled,
            "Sink/unrelated pair must be NotHandled.");
        Require(missing.TryCombine(missingInventory, InventoryItemType.USB, InventoryItemType.Phone).Status == InventoryCombinationStatus.NotHandled,
            "Unrelated pair must be NotHandled.");

        FakeInventory foreignInventory = new FakeInventory();
        foreignInventory.AddItemOnce(InventoryItemType.PhotoFragment, null);
        foreignInventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null);
        Require(missing.TryCombine(foreignInventory, InventoryItemType.PhotoFragment,
                InventoryItemType.RightOldPhotoFragment).Status == InventoryCombinationStatus.Refused &&
                foreignInventory.HasItem(InventoryItemType.PhotoFragment) &&
                foreignInventory.HasItem(InventoryItemType.RightOldPhotoFragment),
            "Controller policy mutated an inventory instance it does not own.");

        FakeInventory fail = new FakeInventory { FailReplace = true };
        Room3GameController failController = CreateAfterAlbum(fail);
        fail.AddItemOnce(InventoryItemType.PhotoFragment, null);
        fail.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null);
        Require(failController.TryCombine(fail, InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment).Status == InventoryCombinationStatus.Refused,
            "Atomic replacement failure must be Refused.");
        Require(fail.HasItem(InventoryItemType.PhotoFragment) && fail.HasItem(InventoryItemType.RightOldPhotoFragment) && !failController.Rules.IsCombinedPhotoCreated,
            "Replacement failure mutated rules or pieces.");

        AssertOldPhotoSuccess(InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment);
        AssertOldPhotoSuccess(InventoryItemType.RightOldPhotoFragment, InventoryItemType.PhotoFragment);
    }

    private static void TestCombinedPhotoPlacement()
    {
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = CreateAfterCombinedPhoto(inventory);
        Require(controller.UseItemOnTarget(InventoryItemType.Room3LetterL, Room3ItemUseTarget.AlbumCutout) == ItemUseResult.WrongItem,
            "Wrong item on album cut-out must be WrongItem.");
        Require(inventory.HasItem(InventoryItemType.CombinedOldPhoto), "Wrong cut-out item consumed photo.");
        Require(controller.UseItemOnTarget(InventoryItemType.CombinedOldPhoto, Room3ItemUseTarget.AlbumCutout) == ItemUseResult.Success,
            "Combined photo placement failed.");
        Require(!inventory.HasItem(InventoryItemType.CombinedOldPhoto) && controller.Rules.IsCombinedPhotoPlaced,
            "Photo placement did not consume and commit.");

        FakeInventory failingRemove = new FakeInventory { FailRemove = true };
        Room3GameController blocked = CreateAfterCombinedPhoto(failingRemove);
        Require(blocked.UseItemOnTarget(InventoryItemType.CombinedOldPhoto, Room3ItemUseTarget.AlbumCutout) == ItemUseResult.MissingPrerequisite,
            "Remove failure should be MissingPrerequisite.");
        Require(failingRemove.HasItem(InventoryItemType.CombinedOldPhoto) && !blocked.Rules.IsCombinedPhotoPlaced,
            "Remove failure consumed photo or committed placement.");
    }

    private static void TestDirectionNotice()
    {
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        Require(controller.AcquireNotice() == Room3ControllerActionResult.MissingPrerequisite, "Notice must require unlocked drawer.");
        SolveDirection(controller);
        Require(controller.Rules.IsDrawerUnlocked && !controller.Rules.IsDrawerOpen, "Direction cycling did not leave the unlocked drawer closed.");
        Require(controller.AcquireNotice() == Room3ControllerActionResult.MissingPrerequisite,
            "Notice became acquirable before the drawer was opened.");
        Require(controller.OpenDrawer() == Room3ActionResult.Success, "Unlocked drawer did not open explicitly.");
        Require(controller.AcquireNotice() == Room3ControllerActionResult.Success, "Notice acquisition failed.");
        Require(!inventory.HasItem(InventoryItemType.StudentInterviewNotice) && controller.Rules.IsNoticeInspected,
            "Field notice reading must not add an inventory item.");
        Require(controller.InspectNotice() == Room3ActionResult.Success, "Acquired notice should be reinspectable.");
        Require(controller.AcquireNotice() == Room3ControllerActionResult.AlreadyComplete, "Notice duplicate should be stable.");
        controller.CloseDrawer();
        Require(controller.InspectNotice() == Room3ActionResult.MissingPrerequisite, "Closed drawer allowed notice inspection.");
        controller.OpenDrawer();
        Require(controller.InspectNotice() == Room3ActionResult.Success, "Notice disappeared from the reopened drawer.");

        FakeInventory fail = new FakeInventory { FailAdd = true };
        Room3GameController failController = new Room3GameController(fail);
        SolveDirection(failController);
        Require(failController.OpenDrawer() == Room3ActionResult.Success, "Failing-inventory fixture could not open drawer.");
        Require(failController.AcquireNotice() == Room3ControllerActionResult.Success && failController.Rules.IsNoticeInspected,
            "A full inventory must not prevent field notice reading.");
    }

    private static void TestTissueMirror()
    {
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        Require(controller.AcquireTissue() == Room3ControllerActionResult.Success, "Tissue acquisition failed.");
        Require(controller.AcquireTissue() == Room3ControllerActionResult.AlreadyComplete, "Tissue duplicate should be stable.");
        Require(controller.UseItemOnTarget(InventoryItemType.Room3LetterL, Room3ItemUseTarget.Mirror) == ItemUseResult.WrongItem,
            "Wrong mirror item must be WrongItem.");
        Require(controller.UseItemOnTarget(InventoryItemType.CleanTissue, Room3ItemUseTarget.Mirror) == ItemUseResult.Success,
            "Mirror cleaning failed.");
        Require(!inventory.HasItem(InventoryItemType.CleanTissue) && controller.Rules.IsMirrorCleaned && controller.Rules.IsTissueConsumed,
            "Mirror cleaning did not consume tissue and commit.");

        FakeInventory fail = new FakeInventory { FailRemove = true };
        Room3GameController blocked = new Room3GameController(fail);
        blocked.AcquireTissue();
        Require(blocked.UseItemOnTarget(InventoryItemType.CleanTissue, Room3ItemUseTarget.Mirror) == ItemUseResult.MissingPrerequisite,
            "Tissue remove failure should be MissingPrerequisite.");
        Require(fail.HasItem(InventoryItemType.CleanTissue) && !blocked.Rules.IsMirrorCleaned, "Mirror remove failure mutated state.");

        Room3GameController mirrorFirst = CreateAfterCombinedPhotoPlaced(new FakeInventory());
        mirrorFirst.AcquireTissue();
        Require(mirrorFirst.UseItemOnTarget(InventoryItemType.CleanTissue, Room3ItemUseTarget.Mirror) == ItemUseResult.Success, "Mirror-first clean failed.");
        Require(mirrorFirst.InspectMirrorEvidence() == Room3ActionResult.Success, "Mirror evidence inspect failed.");
        Require(mirrorFirst.InspectCompletedPhoto() == Room3ActionResult.Success && mirrorFirst.Rules.IsFaceMatchEstablished,
            "Mirror-first face-match branch did not establish.");

        Room3GameController photoFirst = CreateAfterCombinedPhotoPlaced(new FakeInventory());
        Require(photoFirst.InspectCompletedPhoto() == Room3ActionResult.Success, "Photo-first inspect failed.");
        photoFirst.AcquireTissue();
        Require(photoFirst.UseItemOnTarget(InventoryItemType.CleanTissue, Room3ItemUseTarget.Mirror) == ItemUseResult.Success, "Photo-first clean failed.");
        Require(photoFirst.InspectMirrorEvidence() == Room3ActionResult.Success && photoFirst.Rules.IsFaceMatchEstablished,
            "Photo-first face-match branch did not establish.");
    }

    private static void TestCalendarExit()
    {
        FakeInventory inventory = new FakeInventory();
        Room3GameController controller = new Room3GameController(inventory);
        Require(controller.SetCalendar(new Room3CalendarValue(2015, 5, 17)) == Room3ActionResult.Success && !controller.Rules.IsExitOpen,
            "Creation date should remain closed.");
        Require(controller.SetCalendar(new Room3CalendarValue(2015, 5, 20)) == Room3ActionResult.Success && controller.Rules.IsExitOpen,
            "Interview date should open exit.");
        Require(controller.UseExit() == Room3ActionResult.MissingPrerequisite && !controller.Rules.IsExitUsed,
            "Exit must reject a player without the notice, even when the calendar is solved.");
        SolveDirection(controller); controller.OpenDrawer(); controller.InspectNotice();
        Require(controller.UseExit() == Room3ActionResult.Success && controller.Rules.IsExitUsed, "Exit use failed.");
        Require(!inventory.HasItem(InventoryItemType.StudentInterviewNotice), "Field notice was incorrectly carried through the exit.");
        Require(controller.UseExit() == Room3ActionResult.AlreadyComplete, "Exit completion should be idempotent.");
    }

    private static void TestRegistryLifecycle()
    {
        FakeInventory inventory = new FakeInventory();
        Room3GameController first = new Room3GameController(inventory);
        Require(inventory.RegisterCount == 1 && inventory.PolicyCount == 1 && first.IsCombinationPolicyRegistered,
            "Controller did not register exactly once.");
        Require(!first.ActivateCombinationPolicy() && inventory.RegisterCount == 1, "Repeated activation registered twice.");
        Room3GameController second = new Room3GameController(inventory);
        Require(inventory.PolicyCount == 2, "Second owner registration should not replace first owner.");
        first.Dispose();
        Require(inventory.UnregisterCount == 1 && inventory.PolicyCount == 1, "Dispose did not unregister policy.");
        second.Dispose();
        Require(inventory.PolicyCount == 0, "Second dispose did not unregister policy.");

        NoRegistryInventory noRegistry = new NoRegistryInventory();
        Room3GameController controller = new Room3GameController(noRegistry);
        Require(!controller.IsCombinationPolicyRegistered, "No-registry inventory should not register.");
        Require(controller.OpenLetterSource(Room3LetterSource.PictureFrame) == Room3ActionResult.Success &&
                controller.AcquireLetter(Room3LetterSource.PictureFrame) == Room3ControllerActionResult.Success,
            "No-registry fake should still support direct controller work.");
        controller.Dispose();
    }

    private static Room3GameController CreateWithAllLetters(FakeInventory inventory, Func<InventoryItemType, Sprite> resolver = null, bool acquireItems = true)
    {
        Room3GameController controller = new Room3GameController(inventory, null, resolver);
        Room3LetterSource[] sources = { Room3LetterSource.PictureFrame, Room3LetterSource.TvCabinetCompartment, Room3LetterSource.SofaCushion, Room3LetterSource.CoffeeTableMagazine };
        foreach (Room3LetterSource source in sources)
        {
            controller.OpenLetterSource(source);
            if (acquireItems)
                controller.AcquireLetter(source);
            else
                controller.Rules.CommitLetterAcquired(source);
        }
        return controller;
    }

    private static Room3GameController CreateAfterAlbum(FakeInventory inventory)
    {
        Room3GameController controller = new Room3GameController(inventory);
        SolveCabinet(controller);
        controller.InspectAlbum();
        return controller;
    }

    private static Room3GameController CreateAfterCombinedPhoto(FakeInventory inventory)
    {
        Room3GameController controller = CreateAfterAlbum(inventory);
        inventory.AddItemOnce(InventoryItemType.PhotoFragment, null);
        inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null);
        Require(controller.TryCombine(inventory, InventoryItemType.PhotoFragment, InventoryItemType.RightOldPhotoFragment).Status == InventoryCombinationStatus.Replaced,
            "Fixture old-photo combine failed.");
        return controller;
    }

    private static Room3GameController CreateAfterCombinedPhotoPlaced(FakeInventory inventory)
    {
        Room3GameController controller = CreateAfterCombinedPhoto(inventory);
        controller.UseItemOnTarget(InventoryItemType.CombinedOldPhoto, Room3ItemUseTarget.AlbumCutout);
        return controller;
    }

    private static void AssertOldPhotoSuccess(InventoryItemType first, InventoryItemType second)
    {
        FakeInventory inventory = new FakeInventory();
        Dictionary<InventoryItemType, Sprite> sprites = new Dictionary<InventoryItemType, Sprite>();
        Room3GameController controller = new Room3GameController(inventory, null, type => SpriteFor(sprites, type));
        SolveCabinet(controller);
        controller.InspectAlbum();
        inventory.AddItemOnce(InventoryItemType.PhotoFragment, null);
        inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment, null);
        InventoryCombinationResult result = controller.TryCombine(inventory, first, second);
        Require(result.Status == InventoryCombinationStatus.Replaced && result.ReplacementType == InventoryItemType.CombinedOldPhoto,
            "Old-photo success did not return Replaced.");
        Require(inventory.HasItem(InventoryItemType.CombinedOldPhoto) && !inventory.HasItem(InventoryItemType.PhotoFragment) &&
                !inventory.HasItem(InventoryItemType.RightOldPhotoFragment),
            "Old-photo success did not atomically replace pair.");
        Require(controller.Rules.IsCombinedPhotoCreated, "Old-photo success did not immediately synchronize rules.");
        Require(ReferenceEquals(SpriteFor(sprites, InventoryItemType.CombinedOldPhoto), inventory.GetSprite(InventoryItemType.CombinedOldPhoto)),
            "Old-photo replacement did not use resolver sprite.");
    }

    private static void SolveCabinet(Room3GameController controller)
    {
        controller.CycleCabinetLock(0, 4);  // C -> A
        controller.CycleCabinetLock(1, 4);  // D -> L
        controller.CycleCabinetLock(2, 4);  // E -> B
        controller.CycleCabinetLock(3, 4);  // R -> U
        CyclingLockStepResult result = controller.CycleCabinetLock(4, -1); // C -> M, unlock
        Require(result.UnlockedNow || controller.Rules.IsCabinetUnlocked, "Cabinet fixture did not unlock.");
    }

    private static void SolveDirection(Room3GameController controller)
    {
        controller.CycleDirectionLock(1, 2);
        controller.CycleDirectionLock(2, -1);
        controller.CycleDirectionLock(3, 2);
        CyclingLockStepResult result = controller.CycleDirectionLock(4, 1);
        Require(result.UnlockedNow || controller.Rules.IsDrawerUnlocked, "Direction fixture did not unlock.");
    }

    private static Sprite SpriteFor(Dictionary<InventoryItemType, Sprite> sprites, InventoryItemType type)
    {
        if (!sprites.TryGetValue(type, out Sprite sprite))
        {
            Texture2D texture = new Texture2D(1, 1);
            sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), Vector2.zero);
            sprites[type] = sprite;
        }
        return sprite;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }

    private class NoRegistryInventory : IInventoryAccess
    {
        protected readonly List<Entry> Items = new List<Entry>();
        public virtual bool HasItem(InventoryItemType type) => Items.Exists(item => item.Type == type);
        public virtual bool AddItemOnce(InventoryItemType type, Sprite sprite)
        {
            if (HasItem(type))
                return false;
            Items.Add(new Entry(type, sprite));
            return true;
        }
        public virtual bool TryRemoveItem(InventoryItemType type)
        {
            int index = Items.FindIndex(item => item.Type == type);
            if (index < 0)
                return false;
            Items.RemoveAt(index);
            return true;
        }
        public virtual bool TryReplacePair(InventoryItemType first, InventoryItemType second, InventoryItemType replacement, Sprite replacementSprite)
        {
            if (!HasItem(first) || !HasItem(second) || HasItem(replacement))
                return false;
            TryRemoveItem(first);
            TryRemoveItem(second);
            Items.Add(new Entry(replacement, replacementSprite));
            return true;
        }
        public bool TrySelectItem(InventoryItemType type) => HasItem(type);
        public bool TryGetSelectedItem(out InventoryItemType type) { type = default(InventoryItemType); return false; }
        public void ClearSelection() { }
        protected readonly struct Entry
        {
            public Entry(InventoryItemType type, Sprite sprite) { Type = type; Sprite = sprite; }
            public InventoryItemType Type { get; }
            public Sprite Sprite { get; }
        }
    }

    private sealed class FakeInventory : NoRegistryInventory, IInventoryCombinationPolicyRegistry
    {
        private readonly Dictionary<object, IInventoryCombinationPolicy> policies = new Dictionary<object, IInventoryCombinationPolicy>();
        public bool FailAdd;
        public bool FailRemove;
        public bool FailReplace;
        public Action<InventoryItemType> OnRemove;
        public int RegisterCount { get; private set; }
        public int UnregisterCount { get; private set; }
        public int PolicyCount => policies.Count;

        public override bool AddItemOnce(InventoryItemType type, Sprite sprite)
        {
            if (FailAdd)
                return false;
            return base.AddItemOnce(type, sprite);
        }

        public override bool TryRemoveItem(InventoryItemType type)
        {
            if (FailRemove)
                return false;
            bool removed = base.TryRemoveItem(type);
            if (removed)
                OnRemove?.Invoke(type);
            return removed;
        }

        public override bool TryReplacePair(InventoryItemType first, InventoryItemType second, InventoryItemType replacement, Sprite replacementSprite)
        {
            if (FailReplace)
                return false;
            return base.TryReplacePair(first, second, replacement, replacementSprite);
        }

        public Sprite GetSprite(InventoryItemType type)
        {
            foreach (Entry entry in Items)
                if (entry.Type == type)
                    return entry.Sprite;
            return null;
        }

        public bool RegisterCombinationPolicy(object owner, IInventoryCombinationPolicy policy)
        {
            RegisterCount++;
            if (policies.ContainsKey(owner))
                return false;
            policies.Add(owner, policy);
            return true;
        }

        public bool ReplaceCombinationPolicy(object owner, IInventoryCombinationPolicy policy)
        {
            if (!policies.ContainsKey(owner))
                return false;
            policies[owner] = policy;
            return true;
        }

        public bool UnregisterCombinationPolicy(object owner)
        {
            UnregisterCount++;
            return policies.Remove(owner);
        }
    }
}
