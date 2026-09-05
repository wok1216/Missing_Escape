public enum Room2ItemUseTarget
{
    Computer,
    Sink,
    Enlarger
}

public enum Room2EnlargerWorkspaceKind
{
    Closed = 0,
    BaseFloor = 1,
    Photo1 = 2,
    Photo2 = 3,
    Photo3 = 4,
    Photo4 = 5
}

public readonly struct Room2EnlargerWorkspaceState
{
    public Room2EnlargerWorkspaceState(Room2EnlargerWorkspaceKind kind, bool isMagnified = false)
    {
        Kind = kind;
        IsMagnified = kind != Room2EnlargerWorkspaceKind.Closed && kind != Room2EnlargerWorkspaceKind.BaseFloor && isMagnified;
    }

    public Room2EnlargerWorkspaceKind Kind { get; }
    public bool IsMagnified { get; }
    public bool IsOpen => Kind != Room2EnlargerWorkspaceKind.Closed;
    public bool IsBaseFloor => Kind == Room2EnlargerWorkspaceKind.BaseFloor;
    public bool IsPhotoLoaded => TryGetPhoto(out _);
    public bool IsPhotoResult => IsPhotoLoaded && IsMagnified;
    public bool CanEnlarge => IsPhotoLoaded && !IsMagnified;

    public bool TryGetPhoto(out Room2SinkPhoto photo)
    {
        switch (Kind)
        {
            case Room2EnlargerWorkspaceKind.Photo1:
                photo = Room2SinkPhoto.Photo1;
                return true;
            case Room2EnlargerWorkspaceKind.Photo2:
                photo = Room2SinkPhoto.Photo2;
                return true;
            case Room2EnlargerWorkspaceKind.Photo3:
                photo = Room2SinkPhoto.Photo3;
                return true;
            case Room2EnlargerWorkspaceKind.Photo4:
                photo = Room2SinkPhoto.Photo4;
                return true;
            default:
                photo = default(Room2SinkPhoto);
                return false;
        }
    }

    public static Room2EnlargerWorkspaceState Closed =>
        new Room2EnlargerWorkspaceState(Room2EnlargerWorkspaceKind.Closed);
    public static Room2EnlargerWorkspaceState BaseFloor =>
        new Room2EnlargerWorkspaceState(Room2EnlargerWorkspaceKind.BaseFloor);

    public static Room2EnlargerWorkspaceState ForPhoto(Room2SinkPhoto photo, bool isMagnified = false)
    {
        switch (photo)
        {
            case Room2SinkPhoto.Photo1:
                return new Room2EnlargerWorkspaceState(Room2EnlargerWorkspaceKind.Photo1, isMagnified);
            case Room2SinkPhoto.Photo2:
                return new Room2EnlargerWorkspaceState(Room2EnlargerWorkspaceKind.Photo2, isMagnified);
            case Room2SinkPhoto.Photo3:
                return new Room2EnlargerWorkspaceState(Room2EnlargerWorkspaceKind.Photo3, isMagnified);
            case Room2SinkPhoto.Photo4:
                return new Room2EnlargerWorkspaceState(Room2EnlargerWorkspaceKind.Photo4, isMagnified);
            default:
                return Closed;
        }
    }
}

public sealed class Room2GameController
{
    private readonly IInventoryAccess inventory;
    private readonly System.Func<InventoryItemType, UnityEngine.Sprite> inventorySpriteResolver;
    private readonly IItemUseTarget computerTarget;
    private readonly IItemUseTarget sinkTarget;
    private readonly IItemUseTarget enlargerTarget;

    public Room2GameController(
        IInventoryAccess inventory,
        Room2Rules rules = null,
        System.Func<InventoryItemType, UnityEngine.Sprite> inventorySpriteResolver = null)
    {
        if (inventory == null)
            throw new System.ArgumentNullException(nameof(inventory));

        this.inventory = inventory;
        this.inventorySpriteResolver = inventorySpriteResolver;
        Rules = rules ?? new Room2Rules();
        computerTarget = new ComputerItemUseTarget(this);
        sinkTarget = new SinkItemUseTarget(this);
        enlargerTarget = new EnlargerItemUseTarget(this);
    }

    public Room2Rules Rules { get; }
    public bool IsDrawerOpen { get; private set; }
    public Room2EnlargerWorkspaceState EnlargerWorkspace { get; private set; } = Room2EnlargerWorkspaceState.Closed;

    // Container presentation is independent from the right-piece ownership.
    public void ToggleDrawer()
    {
        IsDrawerOpen = !IsDrawerOpen;
    }

    // Both direct tests and a future drag adapter enter through this request.
    public ItemUseResult UseItemOnTarget(InventoryItemType itemType, Room2ItemUseTarget target)
    {
        switch (target)
        {
            case Room2ItemUseTarget.Computer:
                return computerTarget.TryUseItem(itemType);
            case Room2ItemUseTarget.Sink:
                return sinkTarget.TryUseItem(itemType);
            case Room2ItemUseTarget.Enlarger:
                return enlargerTarget.TryUseItem(itemType);
            default:
                return ItemUseResult.WrongItem;
        }
    }

    public Room2ActionResult CollectHook()
    {
        return CollectOne(InventoryItemType.OldMetalHook, Rules.HasHook, Rules.CollectHook);
    }

    public Room2ActionResult TryDrainSinkByHand()
    {
        return Rules.TryDrainSinkByHand();
    }

    public Room2ActionResult CollectSinkPhotos()
    {
        if (Rules.AreSinkPhotosCollected)
            return Room2ActionResult.AlreadyComplete;

        if (!Rules.IsSinkDrained)
            return Room2ActionResult.MissingPrerequisite;

        if (!EnsureOwned(InventoryItemType.SinkPhoto1) ||
            !EnsureOwned(InventoryItemType.SinkPhoto2) ||
            !EnsureOwned(InventoryItemType.SinkPhoto3) ||
            !EnsureOwned(InventoryItemType.SinkPhoto4))
            return Room2ActionResult.MissingPrerequisite;

        return Rules.CollectSinkPhotos();
    }

    public bool TryGetPhotoReveal(InventoryItemType itemType, out Room2PhotoReveal reveal)
    {
        if (!TryGetSinkPhoto(itemType, out Room2SinkPhoto photo))
        {
            reveal = default(Room2PhotoReveal);
            return false;
        }

        return Rules.TryGetPhotoReveal(photo, out reveal);
    }

    public bool TryGetPhotoMapping(InventoryItemType itemType, out int mapping)
    {
        if (TryGetPhotoReveal(itemType, out Room2PhotoReveal reveal))
        {
            mapping = reveal.VisibleNumber;
            return true;
        }

        mapping = 0;
        return false;
    }

    public void OpenEnlargerBaseWorkspace()
    {
        EnlargerWorkspace = Room2EnlargerWorkspaceState.BaseFloor;
    }

    public void CloseEnlargerWorkspace()
    {
        EnlargerWorkspace = Room2EnlargerWorkspaceState.Closed;
    }

    public bool ReturnMagnifiedPhotoToLoaded()
    {
        if (!EnlargerWorkspace.IsMagnified || !EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo))
            return false;

        EnlargerWorkspace = Room2EnlargerWorkspaceState.ForPhoto(photo, false);
        return true;
    }

    public bool OpenEnlargerPhotoWorkspace(Room2SinkPhoto photo)
    {
        if (!Rules.IsPhotoRevealed(photo))
            return false;

        EnlargerWorkspace = Room2EnlargerWorkspaceState.ForPhoto(photo, true);
        return true;
    }

    public Room2ActionResult EnlargeLoadedPhoto()
    {
        if (!EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo))
            return Room2ActionResult.MissingPrerequisite;
        if (EnlargerWorkspace.IsMagnified)
            return Room2ActionResult.AlreadyComplete;

        Room2ActionResult result = Rules.InspectPhoto(photo);
        if (result == Room2ActionResult.Success || result == Room2ActionResult.AlreadyComplete)
            EnlargerWorkspace = Room2EnlargerWorkspaceState.ForPhoto(photo, true);
        return result;
    }

    public Room2ActionResult CollectRightOldPhotoPiece()
    {
        return CollectOne(
            InventoryItemType.RightOldPhotoFragment,
            Rules.HasRightOldPhotoPiece,
            Rules.CollectRightOldPhotoPiece);
    }

    public Room2ActionResult SubmitKeypad(string code)
    {
        return Rules.SubmitExitCode(code);
    }

    public Room2OnwardResult CheckOnwardEligibility()
    {
        bool hasLeftPiece = HasItem(InventoryItemType.PhotoFragment);
        Room2OnwardResult result = Rules.CheckOnwardEligibility(hasLeftPiece);
        if (result != Room2OnwardResult.Eligible)
            return result;

        return HasItem(InventoryItemType.RightOldPhotoFragment)
            ? Room2OnwardResult.Eligible
            : Room2OnwardResult.MissingRightPiece;
    }

    private Room2ActionResult CollectOne(
        InventoryItemType itemType,
        bool alreadyCollected,
        System.Func<Room2ActionResult> collectRule)
    {
        if (alreadyCollected)
            return Room2ActionResult.AlreadyComplete;

        if (!EnsureOwned(itemType))
            return Room2ActionResult.MissingPrerequisite;

        return collectRule();
    }

    private bool EnsureOwned(InventoryItemType itemType)
    {
        if (HasItem(itemType))
            return true;

        UnityEngine.Sprite sprite = inventorySpriteResolver != null ? inventorySpriteResolver(itemType) : null;
        return inventory.AddItemOnce(itemType, sprite);
    }

    private bool HasItem(InventoryItemType itemType)
    {
        return inventory.HasItem(itemType);
    }

    private ItemUseResult UseUsbOnComputer(InventoryItemType itemType)
    {
        if (itemType != InventoryItemType.USB)
            return ItemUseResult.WrongItem;

        if (Rules.IsMemoAvailable)
            return ItemUseResult.AlreadyComplete;

        if (!HasItem(itemType) || !inventory.TryRemoveItem(itemType))
            return ItemUseResult.MissingPrerequisite;

        // With memo unavailable and the carried USB removed successfully, this
        // Rules transition is deterministic and cannot leave partial progress.
        return ToItemUseResult(Rules.UseUsb(true));
    }

    private ItemUseResult UseHookOnSink(InventoryItemType itemType)
    {
        if (itemType != InventoryItemType.OldMetalHook)
            return ItemUseResult.WrongItem;

        if (!HasItem(itemType))
            return ItemUseResult.MissingPrerequisite;

        return ToItemUseResult(Rules.TryDrainSinkWithHook());
    }

    private ItemUseResult UsePhotoOnEnlarger(InventoryItemType itemType)
    {
        if (!TryGetSinkPhoto(itemType, out Room2SinkPhoto photo))
            return ItemUseResult.WrongItem;

        if (!HasItem(itemType))
            return ItemUseResult.MissingPrerequisite;

        EnlargerWorkspace = Room2EnlargerWorkspaceState.ForPhoto(photo, false);
        return ItemUseResult.Success;
    }

    private static ItemUseResult ToItemUseResult(Room2ActionResult result)
    {
        switch (result)
        {
            case Room2ActionResult.Success:
                return ItemUseResult.Success;
            case Room2ActionResult.AlreadyComplete:
                return ItemUseResult.AlreadyComplete;
            case Room2ActionResult.MissingPrerequisite:
                return ItemUseResult.MissingPrerequisite;
            default:
                return ItemUseResult.WrongItem;
        }
    }

    private static bool TryGetSinkPhoto(InventoryItemType itemType, out Room2SinkPhoto photo)
    {
        switch (itemType)
        {
            case InventoryItemType.SinkPhoto1:
                photo = Room2SinkPhoto.Photo1;
                return true;
            case InventoryItemType.SinkPhoto2:
                photo = Room2SinkPhoto.Photo2;
                return true;
            case InventoryItemType.SinkPhoto3:
                photo = Room2SinkPhoto.Photo3;
                return true;
            case InventoryItemType.SinkPhoto4:
                photo = Room2SinkPhoto.Photo4;
                return true;
            default:
                photo = default(Room2SinkPhoto);
                return false;
        }
    }

    private sealed class ComputerItemUseTarget : IItemUseTarget
    {
        private readonly Room2GameController controller;
        public ComputerItemUseTarget(Room2GameController controller) => this.controller = controller;
        public ItemUseResult TryUseItem(InventoryItemType itemType) => controller.UseUsbOnComputer(itemType);
    }

    private sealed class SinkItemUseTarget : IItemUseTarget
    {
        private readonly Room2GameController controller;
        public SinkItemUseTarget(Room2GameController controller) => this.controller = controller;
        public ItemUseResult TryUseItem(InventoryItemType itemType) => controller.UseHookOnSink(itemType);
    }

    private sealed class EnlargerItemUseTarget : IItemUseTarget
    {
        private readonly Room2GameController controller;
        public EnlargerItemUseTarget(Room2GameController controller) => this.controller = controller;
        public ItemUseResult TryUseItem(InventoryItemType itemType) => controller.UsePhotoOnEnlarger(itemType);
    }
}
