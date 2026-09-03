using System;
using UnityEngine;

public sealed class Room1NewspaperCombinationPolicy : IInventoryCombinationPolicy
{
    private readonly Func<Sprite> wholeNewspaperSpriteResolver;

    public Room1NewspaperCombinationPolicy(Func<Sprite> wholeNewspaperSpriteResolver)
    {
        this.wholeNewspaperSpriteResolver = wholeNewspaperSpriteResolver ??
            throw new ArgumentNullException(nameof(wholeNewspaperSpriteResolver));
    }

    public InventoryCombinationResult TryCombine(
        IInventoryAccess inventory,
        InventoryItemType first,
        InventoryItemType second)
    {
        if (!IsTornNewspaperPair(first, second))
            return InventoryCombinationResult.NotHandled();

        Sprite replacementSprite = wholeNewspaperSpriteResolver();
        if (replacementSprite == null)
        {
            Debug.LogError("Whole_newspaper의 Sprite를 찾을 수 없습니다!");
            return InventoryCombinationResult.Refused();
        }

        return inventory.TryReplacePair(first, second, InventoryItemType.WholeNewspaper, replacementSprite)
            ? InventoryCombinationResult.Replaced(InventoryItemType.WholeNewspaper)
            : InventoryCombinationResult.Refused();
    }

    private static bool IsTornNewspaperPair(InventoryItemType first, InventoryItemType second)
    {
        return (first == InventoryItemType.TornNewspaper && second == InventoryItemType.TornPiece) ||
               (first == InventoryItemType.TornPiece && second == InventoryItemType.TornNewspaper);
    }
}
