using System;
using UnityEngine;
using UnityEngine.UI;

public readonly struct Room3InventoryDropOutcome
{
    public Room3InventoryDropOutcome(ItemUseResult result, Room3ItemUseTarget? target, string message)
    {
        Result = result;
        Target = target;
        Message = message ?? string.Empty;
    }

    public ItemUseResult Result { get; }
    public Room3ItemUseTarget? Target { get; }
    public string Message { get; }
}

public sealed class Room3InventoryDropFlow
{
    private readonly Room3GameController controller;
    private readonly Func<Room3ViewSurface> currentSurface;
    private readonly Func<bool> isModalOpen;
    private readonly Func<RectTransform, Vector2, bool> containsScreenPoint;
    private readonly Action clearHighlights;
    private readonly InventoryDragTargetResolver<InventoryItemType, RectTransform, Room3ItemUseTarget> resolver =
        new InventoryDragTargetResolver<InventoryItemType, RectTransform, Room3ItemUseTarget>();

    public Room3InventoryDropFlow(
        Room3GameController controller,
        Func<Room3ViewSurface> currentSurface,
        Func<bool> isModalOpen,
        Func<RectTransform, Vector2, bool> containsScreenPoint,
        Action clearHighlights)
    {
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
        this.currentSurface = currentSurface ?? throw new ArgumentNullException(nameof(currentSurface));
        this.isModalOpen = isModalOpen ?? throw new ArgumentNullException(nameof(isModalOpen));
        this.containsScreenPoint = containsScreenPoint ?? throw new ArgumentNullException(nameof(containsScreenPoint));
        this.clearHighlights = clearHighlights ?? throw new ArgumentNullException(nameof(clearHighlights));
    }

    public void RegisterTarget(string hotspotId, Room3ViewSurface surface, RectTransform bounds, Func<bool> enabled)
    {
        if (bounds == null || string.IsNullOrEmpty(hotspotId))
            return;

        if (hotspotId == "LetterBoardDropTarget")
        {
            resolver.Register(hotspotId, bounds, Room3ItemUseTarget.LetterBoard,
                () => IsTargetActive(surface, enabled) && !controller.Rules.IsBoardComplete,
                IsExpectedLetterItem);
        }
        else if (hotspotId == "ActivityAlbumInvestigation")
        {
            resolver.Register(hotspotId, bounds, Room3ItemUseTarget.AlbumCutout,
                () => IsTargetActive(surface, enabled) && controller.Rules.IsCutOutDiscovered && !controller.Rules.IsCombinedPhotoPlaced,
                item => item == InventoryItemType.CombinedOldPhoto && controller.HasCombinedOldPhoto);
        }
        else if (hotspotId == "MirrorCleaningDropTarget")
        {
            resolver.Register(hotspotId, bounds, Room3ItemUseTarget.Mirror,
                () => IsTargetActive(surface, enabled),
                item => item == InventoryItemType.CleanTissue && controller.HasCleanTissue);
        }
    }

    public Room3InventoryDropOutcome HandleRelease(InventoryItemType itemType, Vector2 screenPosition)
    {
        if (!resolver.TryResolve(itemType, bounds => containsScreenPoint(bounds, screenPosition), out Room3ItemUseTarget target))
            return new Room3InventoryDropOutcome(ItemUseResult.WrongItem, null, "그 물건으로는 맞지 않는다.");

        ItemUseResult result = controller.UseItemOnTarget(itemType, target);
        return new Room3InventoryDropOutcome(result, target, MessageFor(result));
    }

    public void RefreshAffordances(InventoryItemType itemType)
    {
        clearHighlights();
        foreach (InventoryDragTarget<InventoryItemType, RectTransform, Room3ItemUseTarget> target in
                 resolver.GetCompatibleActiveTargets(itemType))
        {
            Image highlight = target.Bounds.GetComponent<Image>();
            if (highlight != null)
                HotspotVisualSettings.Current.ApplyDragHighlight(highlight);
        }
    }

    public bool IsAffordanceVisible(string id)
    {
        foreach (InventoryDragTarget<InventoryItemType, RectTransform, Room3ItemUseTarget> target in resolver.Targets)
            if (target.Id == id)
            {
                Image highlight = target.Bounds.GetComponent<Image>();
                return highlight != null && highlight.gameObject.activeInHierarchy &&
                    HotspotVisualSettings.Current.IsDragHighlightVisible(highlight.color);
            }
        return false;
    }

    public bool IsTargetActive(string id)
    {
        foreach (InventoryDragTarget<InventoryItemType, RectTransform, Room3ItemUseTarget> target in resolver.Targets)
            if (target.Id == id)
                return target.IsActive;
        return false;
    }

    private bool IsTargetActive(Room3ViewSurface surface, Func<bool> enabled)
    {
        return surface == currentSurface() && !isModalOpen() && (enabled == null || enabled());
    }

    private bool IsExpectedLetterItem(InventoryItemType itemType)
    {
        if (!controller.Rules.TryGetNextExpectedBoardLetter(out Room3BoardLetter expected))
            return false;
        return (expected == Room3BoardLetter.L && itemType == InventoryItemType.Room3LetterL) ||
            (expected == Room3BoardLetter.B && itemType == InventoryItemType.Room3LetterB) ||
            (expected == Room3BoardLetter.U && itemType == InventoryItemType.Room3LetterU) ||
            (expected == Room3BoardLetter.M && itemType == InventoryItemType.Room3LetterM);
    }

    private static string MessageFor(ItemUseResult result)
    {
        if (result == ItemUseResult.WrongItem)
            return "그 물건으로는 맞지 않는다.";
        if (result == ItemUseResult.MissingPrerequisite)
            return "아직 필요한 조건이 갖춰지지 않았다.";
        if (result == ItemUseResult.AlreadyComplete)
            return "이미 처리했다.";
        return "확인했다.";
    }
}
