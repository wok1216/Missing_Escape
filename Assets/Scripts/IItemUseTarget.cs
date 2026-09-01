public enum ItemUseResult
{
    Success,
    WrongItem,
    MissingPrerequisite,
    AlreadyComplete
}

// Pointer mechanics select a target; room controllers decide its meaning.
public interface IItemUseTarget
{
    ItemUseResult TryUseItem(InventoryItemType itemType);
}
