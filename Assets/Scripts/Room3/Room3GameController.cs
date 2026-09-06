using System;
using UnityEngine;

public enum Room3ItemUseTarget
{
    LetterBoard,
    AlbumCutout,
    Mirror
}

public enum Room3ControllerActionResult
{
    Success,
    AlreadyComplete,
    MissingPrerequisite,
    IncorrectInput,
    InventoryRejected
}

public sealed class Room3GameController : IInventoryCombinationPolicy, IDisposable
{
    private readonly IInventoryAccess inventory;
    private readonly Func<InventoryItemType, Sprite> spriteResolver;
    private readonly IInventoryCombinationPolicyRegistry policyRegistry;
    private bool registeredPolicy;
    private bool disposed;

    public Room3GameController(
        IInventoryAccess inventory,
        Room3Rules rules = null,
        Func<InventoryItemType, Sprite> spriteResolver = null)
    {
        if (inventory == null)
            throw new ArgumentNullException(nameof(inventory));

        this.inventory = inventory;
        this.spriteResolver = spriteResolver ?? (_ => null);
        Rules = rules ?? new Room3Rules();
        policyRegistry = inventory as IInventoryCombinationPolicyRegistry;
        ActivateCombinationPolicy();
    }

    public Room3Rules Rules { get; }

    public bool HasItem(InventoryItemType itemType) => inventory.HasItem(itemType);
    public bool HasLetterItem(Room3BoardLetter letter) => TryGetItemForLetter(letter, out InventoryItemType itemType) && HasItem(itemType);
    public bool HasCombinedOldPhoto => HasItem(InventoryItemType.CombinedOldPhoto);
    public bool HasCleanTissue => HasItem(InventoryItemType.CleanTissue);
    public bool HasStudentInterviewNotice => HasItem(InventoryItemType.StudentInterviewNotice);

    public bool IsCombinationPolicyRegistered => registeredPolicy;

    public bool ActivateCombinationPolicy()
    {
        if (disposed || registeredPolicy || policyRegistry == null)
            return false;

        registeredPolicy = policyRegistry.RegisterCombinationPolicy(this, this);
        return registeredPolicy;
    }

    public void Dispose()
    {
        if (disposed)
            return;

        if (registeredPolicy && policyRegistry != null)
            policyRegistry.UnregisterCombinationPolicy(this);

        registeredPolicy = false;
        disposed = true;
    }

    public Room3ActionResult OpenLetterSource(Room3LetterSource source) => Rules.OpenLetterSource(source);

    public Room3ControllerActionResult AcquireLetter(Room3LetterSource source)
    {
        Room3ActionResult precheck = Rules.CanAcquireLetter(source);
        if (precheck != Room3ActionResult.Success)
            return ToControllerResult(precheck);

        InventoryItemType itemType = GetItemForSource(source);
        return AddThenCommit(itemType, () => Rules.CommitLetterAcquired(source));
    }

    public ItemUseResult UseItemOnTarget(InventoryItemType itemType, Room3ItemUseTarget target)
    {
        switch (target)
        {
            case Room3ItemUseTarget.LetterBoard:
                return PlaceLetterOnBoard(itemType);
            case Room3ItemUseTarget.AlbumCutout:
                return PlaceCombinedPhoto(itemType);
            case Room3ItemUseTarget.Mirror:
                return CleanMirror(itemType);
            default:
                return ItemUseResult.WrongItem;
        }
    }

    public CyclingLockStepResult CycleCabinetLock(int positionIndex, int delta) => Rules.CycleCabinetLock(positionIndex, delta);
    public Room3ActionResult InspectAlbum() => Rules.InspectAlbum();
    public Room3ActionResult InspectCompletedPhoto() => Rules.InspectCompletedPhoto();
    public CyclingLockStepResult CycleDirectionLock(int positionIndex, int delta) => Rules.CycleDirectionLock(positionIndex, delta);
    public Room3ActionResult OpenDrawer() => Rules.OpenDrawer();
    public Room3ActionResult CloseDrawer() => Rules.CloseDrawer();
    public Room3ActionResult InspectNotice() => HasStudentInterviewNotice
        ? Rules.InspectNotice()
        : Room3ActionResult.MissingPrerequisite;
    public Room3ActionResult InspectMirrorEvidence() => Rules.InspectMirrorEvidence();
    public Room3ActionResult SetCalendar(Room3CalendarValue value) => Rules.SetCalendar(value);
    public bool HasRequiredCarryover => inventory.HasItem(InventoryItemType.StudentInterviewNotice);

    public Room3ActionResult UseExit()
    {
        if (!HasRequiredCarryover) return Room3ActionResult.MissingPrerequisite;
        return Rules.UseExit();
    }

    public Room3ControllerActionResult AcquireTissue()
    {
        Room3ActionResult precheck = Rules.CanAcquireTissue();
        if (precheck != Room3ActionResult.Success)
            return ToControllerResult(precheck);

        return AddThenCommit(InventoryItemType.CleanTissue, Rules.CommitTissueAcquired);
    }

    public Room3ControllerActionResult AcquireNotice()
    {
        Room3ActionResult precheck = Rules.CanAcquireNotice();
        if (precheck != Room3ActionResult.Success)
            return ToControllerResult(precheck);

        return AddThenCommit(InventoryItemType.StudentInterviewNotice, Rules.CommitNoticeAcquired);
    }

    public InventoryCombinationResult TryCombine(IInventoryAccess inventoryAccess, InventoryItemType first, InventoryItemType second)
    {
        if (!ReferenceEquals(inventoryAccess, inventory))
            return InventoryCombinationResult.Refused();

        if (!IsOldPhotoPair(first, second))
            return InventoryCombinationResult.NotHandled();

        bool hasLeft = inventoryAccess.HasItem(InventoryItemType.PhotoFragment);
        bool hasRight = inventoryAccess.HasItem(InventoryItemType.RightOldPhotoFragment);
        Room3ActionResult precheck = Rules.CanCreateCombinedPhoto(hasLeft, hasRight);
        if (precheck != Room3ActionResult.Success)
            return InventoryCombinationResult.Refused();

        if (!inventoryAccess.TryReplacePair(
                InventoryItemType.PhotoFragment,
                InventoryItemType.RightOldPhotoFragment,
                InventoryItemType.CombinedOldPhoto,
                ResolveSprite(InventoryItemType.CombinedOldPhoto)))
            return InventoryCombinationResult.Refused();

        Room3ActionResult commit = Rules.CommitCombinedPhotoCreated();
        return commit == Room3ActionResult.Success
            ? InventoryCombinationResult.Replaced(InventoryItemType.CombinedOldPhoto)
            : InventoryCombinationResult.Refused();
    }

    private ItemUseResult PlaceLetterOnBoard(InventoryItemType itemType)
    {
        if (!TryGetLetterForItem(itemType, out Room3BoardLetter letter))
            return ItemUseResult.WrongItem;

        bool hasCurrent = inventory.HasItem(itemType);
        Room3ActionResult precheck = Rules.CanPlaceBoardLetter(letter, hasCurrent);
        if (precheck != Room3ActionResult.Success)
            return ToItemUseResult(precheck);

        if (!inventory.TryRemoveItem(itemType))
            return ItemUseResult.MissingPrerequisite;

        Room3ActionResult commit = Rules.CommitBoardLetterPlaced(letter);
        if (commit == Room3ActionResult.Success)
            return ItemUseResult.Success;

        inventory.AddItemOnce(itemType, ResolveSprite(itemType));
        return ToItemUseResult(commit);
    }

    private ItemUseResult PlaceCombinedPhoto(InventoryItemType itemType)
    {
        if (itemType != InventoryItemType.CombinedOldPhoto)
            return ItemUseResult.WrongItem;

        Room3ActionResult precheck = Rules.CanPlaceCombinedPhoto(inventory.HasItem(itemType));
        if (precheck != Room3ActionResult.Success)
            return ToItemUseResult(precheck);

        if (!inventory.TryRemoveItem(itemType))
            return ItemUseResult.MissingPrerequisite;

        Room3ActionResult commit = Rules.CommitCombinedPhotoPlaced();
        if (commit == Room3ActionResult.Success)
            return ItemUseResult.Success;

        inventory.AddItemOnce(itemType, ResolveSprite(itemType));
        return ToItemUseResult(commit);
    }

    private ItemUseResult CleanMirror(InventoryItemType itemType)
    {
        if (itemType != InventoryItemType.CleanTissue)
            return ItemUseResult.WrongItem;

        Room3ActionResult precheck = Rules.CanCleanMirror(inventory.HasItem(itemType));
        if (precheck != Room3ActionResult.Success)
            return ToItemUseResult(precheck);

        if (!inventory.TryRemoveItem(itemType))
            return ItemUseResult.MissingPrerequisite;

        Room3ActionResult commit = Rules.CommitMirrorCleaned();
        if (commit == Room3ActionResult.Success)
            return ItemUseResult.Success;

        inventory.AddItemOnce(itemType, ResolveSprite(itemType));
        return ToItemUseResult(commit);
    }

    private Room3ControllerActionResult AddThenCommit(
        InventoryItemType itemType,
        Func<Room3ActionResult> commit)
    {
        if (!inventory.AddItemOnce(itemType, ResolveSprite(itemType)))
            return Room3ControllerActionResult.InventoryRejected;

        Room3ActionResult result = commit();
        if (result == Room3ActionResult.Success)
            return Room3ControllerActionResult.Success;

        return inventory.TryRemoveItem(itemType)
            ? ToControllerResult(result)
            : Room3ControllerActionResult.InventoryRejected;
    }

    private Sprite ResolveSprite(InventoryItemType itemType) => spriteResolver(itemType);

    private InventoryItemType GetItemForSource(Room3LetterSource source)
    {
        return GetItemForLetter(Rules.GetLetterForSource(source));
    }

    private static InventoryItemType GetItemForLetter(Room3BoardLetter letter)
    {
        switch (letter)
        {
            case Room3BoardLetter.L:
                return InventoryItemType.Room3LetterL;
            case Room3BoardLetter.B:
                return InventoryItemType.Room3LetterB;
            case Room3BoardLetter.U:
                return InventoryItemType.Room3LetterU;
            case Room3BoardLetter.M:
                return InventoryItemType.Room3LetterM;
            default:
                throw new ArgumentOutOfRangeException(nameof(letter));
        }
    }

    private static bool TryGetItemForLetter(Room3BoardLetter letter, out InventoryItemType itemType)
    {
        switch (letter)
        {
            case Room3BoardLetter.L:
            case Room3BoardLetter.B:
            case Room3BoardLetter.U:
            case Room3BoardLetter.M:
                itemType = GetItemForLetter(letter);
                return true;
            default:
                itemType = default(InventoryItemType);
                return false;
        }
    }

    private static bool TryGetLetterForItem(InventoryItemType itemType, out Room3BoardLetter letter)
    {
        switch (itemType)
        {
            case InventoryItemType.Room3LetterL:
                letter = Room3BoardLetter.L;
                return true;
            case InventoryItemType.Room3LetterB:
                letter = Room3BoardLetter.B;
                return true;
            case InventoryItemType.Room3LetterU:
                letter = Room3BoardLetter.U;
                return true;
            case InventoryItemType.Room3LetterM:
                letter = Room3BoardLetter.M;
                return true;
            default:
                letter = default(Room3BoardLetter);
                return false;
        }
    }

    private static bool IsOldPhotoPair(InventoryItemType first, InventoryItemType second)
    {
        return (first == InventoryItemType.PhotoFragment && second == InventoryItemType.RightOldPhotoFragment) ||
               (first == InventoryItemType.RightOldPhotoFragment && second == InventoryItemType.PhotoFragment);
    }


    private static Room3ControllerActionResult ToControllerResult(Room3ActionResult result)
    {
        switch (result)
        {
            case Room3ActionResult.Success:
                return Room3ControllerActionResult.Success;
            case Room3ActionResult.AlreadyComplete:
                return Room3ControllerActionResult.AlreadyComplete;
            case Room3ActionResult.MissingPrerequisite:
                return Room3ControllerActionResult.MissingPrerequisite;
            case Room3ActionResult.IncorrectInput:
                return Room3ControllerActionResult.IncorrectInput;
            default:
                return Room3ControllerActionResult.IncorrectInput;
        }
    }

    private static ItemUseResult ToItemUseResult(Room3ActionResult result)
    {
        switch (result)
        {
            case Room3ActionResult.Success:
                return ItemUseResult.Success;
            case Room3ActionResult.AlreadyComplete:
                return ItemUseResult.AlreadyComplete;
            case Room3ActionResult.MissingPrerequisite:
                return ItemUseResult.MissingPrerequisite;
            case Room3ActionResult.IncorrectInput:
                return ItemUseResult.WrongItem;
            default:
                return ItemUseResult.WrongItem;
        }
    }
}
