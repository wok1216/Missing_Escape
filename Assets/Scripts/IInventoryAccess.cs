using UnityEngine;

public interface IInventoryAccess
{
    bool HasItem(InventoryItemType type);
    bool AddItemOnce(InventoryItemType type, Sprite sprite);
    bool TrySelectItem(InventoryItemType type);
    bool TryGetSelectedItem(out InventoryItemType type);
    void ClearSelection();
}
