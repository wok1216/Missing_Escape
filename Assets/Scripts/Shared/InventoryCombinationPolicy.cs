public enum InventoryCombinationStatus
{
    NotHandled,
    Refused,
    Replaced
}

public readonly struct InventoryCombinationResult
{
    private InventoryCombinationResult(InventoryCombinationStatus status, InventoryItemType replacementType)
    {
        Status = status;
        ReplacementType = replacementType;
    }

    public InventoryCombinationStatus Status { get; }
    public InventoryItemType ReplacementType { get; }
    public bool IsSuccess => Status == InventoryCombinationStatus.Replaced;

    public static InventoryCombinationResult NotHandled()
    {
        return new InventoryCombinationResult(InventoryCombinationStatus.NotHandled, default(InventoryItemType));
    }

    public static InventoryCombinationResult Refused()
    {
        return new InventoryCombinationResult(InventoryCombinationStatus.Refused, default(InventoryItemType));
    }

    public static InventoryCombinationResult Replaced(InventoryItemType replacementType)
    {
        return new InventoryCombinationResult(InventoryCombinationStatus.Replaced, replacementType);
    }
}

public interface IInventoryCombinationPolicy
{
    InventoryCombinationResult TryCombine(
        IInventoryAccess inventory,
        InventoryItemType first,
        InventoryItemType second);
}

public interface IInventoryCombinationPolicyRegistry
{
    bool RegisterCombinationPolicy(object owner, IInventoryCombinationPolicy policy);
    bool ReplaceCombinationPolicy(object owner, IInventoryCombinationPolicy policy);
    bool UnregisterCombinationPolicy(object owner);
}
