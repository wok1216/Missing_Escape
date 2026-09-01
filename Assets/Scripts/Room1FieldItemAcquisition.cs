using UnityEngine;

public enum Room1FieldItemAcquisitionResult
{
    Acquired,
    AlreadyOwned,
    Rejected
}

public static class Room1FieldItemAcquisition
{
    public static Room1FieldItemAcquisitionResult Acquire(
        IInventoryAccess inventory,
        InventoryItemType itemType,
        Sprite sprite)
    {
        if (inventory == null)
            return Room1FieldItemAcquisitionResult.Rejected;

        if (inventory.HasItem(itemType))
            return Room1FieldItemAcquisitionResult.AlreadyOwned;

        if (inventory.AddItemOnce(itemType, sprite))
            return Room1FieldItemAcquisitionResult.Acquired;

        return inventory.HasItem(itemType)
            ? Room1FieldItemAcquisitionResult.AlreadyOwned
            : Room1FieldItemAcquisitionResult.Rejected;
    }
}
