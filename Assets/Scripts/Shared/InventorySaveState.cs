using System;
using System.Collections.Generic;
using UnityEngine;

public partial class InventoryManager
{
    public InventoryItemType[] CaptureSavedItems()
    {
        var result = new InventoryItemType[items.Count];
        for (int i = 0; i < result.Length; i++) result[i] = items[i].type;
        return result;
    }
    public void RestoreSavedItems(InventoryItemType[] saved)
    {
        if (saved == null || saved.Length > SlotCount) throw new ArgumentException("Invalid inventory size.");
        var next = new List<InventoryEntry>();
        var unique = new HashSet<InventoryItemType>();
        foreach (var type in saved)
        {
            Sprite sprite = SavedItemSprite(type);
            if (!unique.Add(type) || sprite == null) throw new ArgumentException("Cannot restore item: " + type);
            next.Add(new InventoryEntry { type = type, sprite = NormalizeInventoryPhoto(type, sprite) });
        }
        CloseInventory();
        CancelItemDrag();
        items.Clear(); items.AddRange(next);
        selectedIndex = -1; ResetClickTracking(); DismissTransientPresentation(); RefreshUI();
        // Deliberately no ItemAdded/ItemUsed/ItemCombined events during restoration.
    }
    public static Sprite SavedItemSprite(InventoryItemType type)
    {
        Sprite sprite = Resources.Load<Room3ImageLibrary>("Room3ImageLibrary")?.InventorySpriteFor(type);
        if (sprite != null) return sprite;
        sprite = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary")?.InventoryInspectionFor(type);
        if (sprite != null) return sprite;
        var first = Resources.Load<Room1ImageLibrary>("Room1ImageLibrary");
        switch (type)
        {
            case InventoryItemType.Phone: return first?.phoneItem;
            case InventoryItemType.USB: return first?.usbItem;
            case InventoryItemType.PhotoFragment: return first?.photoFragmentItem;
            case InventoryItemType.Newspaper:
            case InventoryItemType.TornNewspaper:
            case InventoryItemType.TornPiece:
            case InventoryItemType.WholeNewspaper: return first?.newspaperItem;
            case InventoryItemType.Film: return Resources.Load<Room4ImageLibrary>("Room4ImageLibrary")?.filmItem;
            case InventoryItemType.InterviewRecord: return Resources.Load<Room5ImageLibrary>("Room5ImageLibrary")?.interviewRecordItem;
            case InventoryItemType.BetrayalNote: return Resources.Load<Room5ImageLibrary>("Room5ImageLibrary")?.betrayalNoteItem;
            case InventoryItemType.StudentId: return Resources.Load<Room5ImageLibrary>("Room5ImageLibrary")?.studentIdItem;
            default: return null;
        }
    }
}
