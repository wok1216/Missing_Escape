public enum Room2ItemUseTarget
{
    Computer,
    Sink,
    Enlarger
}

public sealed class Room2GameController
{
    private readonly IInventoryAccess inventory;
    private readonly IItemUseTarget computerTarget;
    private readonly IItemUseTarget sinkTarget;
    private readonly IItemUseTarget enlargerTarget;

    public Room2GameController(IInventoryAccess inventory, Room2Rules rules = null)
    {
        if (inventory == null)
            throw new System.ArgumentNullException(nameof(inventory));

        this.inventory = inventory;
        Rules = rules ?? new Room2Rules();
        computerTarget = new ComputerItemUseTarget(this);
        sinkTarget = new SinkItemUseTarget(this);
        enlargerTarget = new EnlargerItemUseTarget(this);
    }

    public Room2Rules Rules { get; }
    public bool IsDrawerOpen { get; private set; }
    public Room2Photo? ActiveEnlargerPhoto { get; private set; }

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

        if (!EnsureOwned(InventoryItemType.SinkPhotoX) ||
            !EnsureOwned(InventoryItemType.SinkPhotoY) ||
            !EnsureOwned(InventoryItemType.SinkPhotoZ) ||
            !EnsureOwned(InventoryItemType.SinkPhotoW))
            return Room2ActionResult.MissingPrerequisite;

        return Rules.CollectSinkPhotos();
    }

    public bool TryGetPhotoMapping(InventoryItemType itemType, out int mapping)
    {
        if (!TryGetSinkPhoto(itemType, out Room2Photo photo))
        {
            mapping = 0;
            return false;
        }

        return Rules.TryGetPhotoMapping(photo, out mapping);
    }

    // Presentation-only selection: the Rules remain the source of reveal truth.
    public bool PresentRevealedPhoto(Room2Photo photo)
    {
        if (!Rules.IsPhotoRevealed(photo))
            return false;

        ActiveEnlargerPhoto = photo;
        return true;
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
        return HasItem(itemType) || inventory.AddItemOnce(itemType, null);
    }

    private bool HasItem(InventoryItemType itemType)
    {
        return inventory.HasItem(itemType);
    }

    private ItemUseResult UseUsbOnComputer(InventoryItemType itemType)
    {
        if (itemType != InventoryItemType.USB)
            return ItemUseResult.WrongItem;

        if (!HasItem(itemType))
            return ItemUseResult.MissingPrerequisite;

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
        if (!TryGetSinkPhoto(itemType, out Room2Photo photo))
            return ItemUseResult.WrongItem;

        if (!HasItem(itemType))
            return ItemUseResult.MissingPrerequisite;

        return ToItemUseResult(Rules.InspectPhoto(photo));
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

    private static bool TryGetSinkPhoto(InventoryItemType itemType, out Room2Photo photo)
    {
        switch (itemType)
        {
            case InventoryItemType.SinkPhotoX:
                photo = Room2Photo.X;
                return true;
            case InventoryItemType.SinkPhotoY:
                photo = Room2Photo.Y;
                return true;
            case InventoryItemType.SinkPhotoZ:
                photo = Room2Photo.Z;
                return true;
            case InventoryItemType.SinkPhotoW:
                photo = Room2Photo.W;
                return true;
            default:
                photo = default(Room2Photo);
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
