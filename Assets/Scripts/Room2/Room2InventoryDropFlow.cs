using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class Room2InventoryDropFlow
{
    private readonly Room2GameController controller;
    private readonly Func<Room2ViewSurface> currentSurface;
    private readonly Func<bool> isModalOpen;
    private readonly Func<RectTransform, Vector2, bool> containsScreenPoint;
    private readonly Action clearHotspotHighlights;
    private readonly Action<string> showMessage;
    private readonly Action refreshActiveMapping;
    private readonly Action refresh;
    private readonly Action<Room2ViewSurface, bool> navigate;
    private readonly Func<string> activeMappingLabel;
    private readonly InventoryDragTargetResolver<InventoryItemType, RectTransform, Room2ItemUseTarget> resolver =
        new InventoryDragTargetResolver<InventoryItemType, RectTransform, Room2ItemUseTarget>();

    public Room2InventoryDropFlow(
        Room2GameController controller,
        Func<Room2ViewSurface> currentSurface,
        Func<bool> isModalOpen,
        Func<RectTransform, Vector2, bool> containsScreenPoint,
        Action clearHotspotHighlights,
        Action<string> showMessage,
        Action refreshActiveMapping,
        Action refresh,
        Action<Room2ViewSurface, bool> navigate,
        Func<string> activeMappingLabel)
    {
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
        this.currentSurface = currentSurface ?? throw new ArgumentNullException(nameof(currentSurface));
        this.isModalOpen = isModalOpen ?? throw new ArgumentNullException(nameof(isModalOpen));
        this.containsScreenPoint = containsScreenPoint ?? throw new ArgumentNullException(nameof(containsScreenPoint));
        this.clearHotspotHighlights = clearHotspotHighlights ?? throw new ArgumentNullException(nameof(clearHotspotHighlights));
        this.showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
        this.refreshActiveMapping = refreshActiveMapping ?? throw new ArgumentNullException(nameof(refreshActiveMapping));
        this.refresh = refresh ?? throw new ArgumentNullException(nameof(refresh));
        this.navigate = navigate ?? throw new ArgumentNullException(nameof(navigate));
        this.activeMappingLabel = activeMappingLabel ?? throw new ArgumentNullException(nameof(activeMappingLabel));
    }

    public void RegisterTarget(string hotspotId, Room2ViewSurface surface, RectTransform bounds, Func<bool> enabled)
    {
        if (bounds == null || string.IsNullOrEmpty(hotspotId))
            return;

        if (hotspotId == "ComputerUsbTarget")
        {
            resolver.Register(hotspotId, bounds, Room2ItemUseTarget.Computer,
                () => IsTargetActive(surface, enabled), item => item == InventoryItemType.USB);
            return;
        }

        if (hotspotId == "SinkDrainTarget")
        {
            resolver.Register(hotspotId, bounds, Room2ItemUseTarget.Sink,
                () => IsTargetActive(surface, enabled), item => item == InventoryItemType.OldMetalHook && !controller.Rules.IsSinkDrained);
            return;
        }

        if (hotspotId == "EnlargerPhotoTarget" || hotspotId == "EnlargerWorkspacePhotoTarget")
        {
            resolver.Register(hotspotId, bounds, Room2ItemUseTarget.Enlarger,
                () => IsTargetActive(surface, enabled), IsSinkPhotoItem);
        }
    }

    public ItemUseResult HandleRelease(InventoryItemType itemType, Vector2 screenPosition)
    {
        // ROOM2 keeps room clicks blocked through the release frame, but this trusted
        // inventory-release path must still resolve the active contextual drop target.
        if (!TryResolve(itemType, screenPosition, out Room2ItemUseTarget target))
        {
            if (ContainsAnyActiveTarget(screenPosition))
                ShowItemUseResult(default(Room2ItemUseTarget), ItemUseResult.WrongItem);
            else
                showMessage("그곳에는 사용할 수 없다.");
            return ItemUseResult.WrongItem;
        }

        ItemUseResult result = controller.UseItemOnTarget(itemType, target);
        bool showEnlargerWorkspace = target == Room2ItemUseTarget.Enlarger &&
            (result == ItemUseResult.Success || result == ItemUseResult.AlreadyComplete) &&
            controller.EnlargerWorkspace.IsOpen;
        if (result == ItemUseResult.Success || result == ItemUseResult.AlreadyComplete)
            refreshActiveMapping();

        ShowItemUseResult(target, result);
        if (showEnlargerWorkspace)
            navigate(Room2ViewSurface.EnlargerReveal, currentSurface() != Room2ViewSurface.EnlargerReveal);
        else
            refresh();
        return result;
    }

    public void RefreshAffordances(InventoryItemType itemType)
    {
        clearHotspotHighlights();
        foreach (InventoryDragTarget<InventoryItemType, RectTransform, Room2ItemUseTarget> target in
                 resolver.GetCompatibleActiveTargets(itemType))
        {
            Image highlight = target.Bounds.GetComponent<Image>();
            if (highlight != null)
                highlight.color = new Color(.98f, .82f, .18f, .58f);
        }
    }

    public bool IsAffordanceVisible(string hotspotId)
    {
        foreach (InventoryDragTarget<InventoryItemType, RectTransform, Room2ItemUseTarget> target in resolver.Targets)
            if (target.Id == hotspotId)
            {
                Image highlight = target.Bounds.GetComponent<Image>();
                return highlight != null && highlight.color.a >= .4f;
            }
        return false;
    }

    private bool TryResolve(InventoryItemType itemType, Vector2 screenPosition, out Room2ItemUseTarget target)
    {
        return resolver.TryResolve(itemType, rect => containsScreenPoint(rect, screenPosition), out target);
    }

    private bool ContainsAnyActiveTarget(Vector2 screenPosition)
    {
        return resolver.ContainsActiveTarget(rect => containsScreenPoint(rect, screenPosition));
    }

    private bool IsTargetActive(Room2ViewSurface surface, Func<bool> enabled)
    {
        return surface == currentSurface() && !isModalOpen() && (enabled == null || enabled());
    }

    private void ShowItemUseResult(Room2ItemUseTarget target, ItemUseResult result)
    {
        if (result == ItemUseResult.WrongItem)
        {
            showMessage("그 물건으로는 맞지 않는다.");
            return;
        }
        if (result == ItemUseResult.MissingPrerequisite)
        {
            showMessage("아직 그 물건을 가지고 있지 않다.");
            return;
        }

        switch (target)
        {
            case Room2ItemUseTarget.Computer:
                showMessage(result == ItemUseResult.AlreadyComplete ? "화면의 메모를 다시 열 수 있다." : "컴퓨터 화면에 메모가 열렸다.");
                break;
            case Room2ItemUseTarget.Sink:
                showMessage(result == ItemUseResult.AlreadyComplete ? "싱크대 물은 이미 빠져 있다." : "갈고리로 마개를 당기자 물이 빠졌다.");
                break;
            case Room2ItemUseTarget.Enlarger:
                showMessage(!string.IsNullOrEmpty(activeMappingLabel()) ? activeMappingLabel() : "사진의 숫자 대응이 드러났다.");
                break;
        }
    }

    private static bool IsSinkPhotoItem(InventoryItemType itemType)
    {
        switch (itemType)
        {
            case InventoryItemType.SinkPhoto1:
            case InventoryItemType.SinkPhoto2:
            case InventoryItemType.SinkPhoto3:
            case InventoryItemType.SinkPhoto4:
                return true;
            default:
                return false;
        }
    }
}
