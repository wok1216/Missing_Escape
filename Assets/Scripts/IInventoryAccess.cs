using UnityEngine;

public interface IInventoryAccess
{
    bool HasItem(InventoryItemType type);
    bool AddItemOnce(InventoryItemType type, Sprite sprite);
    bool TryRemoveItem(InventoryItemType type);
    bool TryReplacePair(
        InventoryItemType first,
        InventoryItemType second,
        InventoryItemType replacement,
        Sprite replacementSprite);
    bool TrySelectItem(InventoryItemType type);
    bool TryGetSelectedItem(out InventoryItemType type);
    void ClearSelection();
}
