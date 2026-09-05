using UnityEngine;

[CreateAssetMenu(fileName = "Room2ImageLibrary", menuName = "Room 2/Image Library")]
public sealed class Room2ImageLibrary : ScriptableObject
{
    // Legacy whole-frame hook-present reference kept only for source comparison/future patch extraction.
    // Room2View must not choose it as a playable whole background.
    public Sprite overviewHookAvailable;
    // Hook-removed overview is the stable playable overview background.
    public Sprite overviewHookCollected;
    // Replaceable independent room-object art. Null means Room2View renders an object-local placeholder.
    public Sprite oldMetalHook;
    public Sprite computerAreaDrawerClosed;
    public Sprite computerAreaDrawerOpen;
    public Sprite rightOldPhotoFragmentDrawerLayer;
    public Sprite rightOldPhotoFragmentInventoryInspection;
    public Sprite computerCloseup;
    public Sprite computerCloseupUsbInserted;
    // Visual screen/surface state only; exact memo wording remains runtime text.
    public Sprite computerMemoScreenBase;
    public Sprite sinkEnlargerArea;
    public Sprite sinkEnlargerAreaCloseup;
    public Sprite sinkCloseupPlugged;
    public Sprite sinkCloseupDrained;
    // Full drained-sink state shown before the four numbered photos are collected.
    public Sprite sinkCloseupDrainedWithPhotos;
    // Legacy optional exact-registration layer fallback.
    public Sprite sinkWetPhotosLayer;
    public Sprite sinkPhoto1InventoryInspection;
    public Sprite sinkPhoto2InventoryInspection;
    public Sprite sinkPhoto3InventoryInspection;
    public Sprite sinkPhoto4InventoryInspection;
    public Sprite enlargerCloseupBeforeUse;
    // Legacy serialized name kept as the canonical enlarged empty-floor base asset.
    public Sprite enlargerReveal;
    public Sprite enlargedEmptyFloorBase;
    // Legacy shared fallbacks retained for older assets.
    public Sprite enlargerPhotoLoaded;
    public Sprite enlargerPhotoMagnified;
    public Sprite enlargerPhoto1Loaded;
    public Sprite enlargerPhoto2Loaded;
    public Sprite enlargerPhoto3Loaded;
    public Sprite enlargerPhoto4Loaded;
    public Sprite enlargedPhoto1Result;
    public Sprite enlargedPhoto2Result;
    public Sprite enlargedPhoto3Result;
    public Sprite enlargedPhoto4Result;
    public Sprite doorCloseup;
    public Sprite doorUnlockedCloseup;
    public Sprite keypadCloseup;

    public bool IsReady => overviewHookAvailable != null && overviewHookCollected != null &&
        computerAreaDrawerClosed != null && computerAreaDrawerOpen != null &&
        computerCloseup != null && computerCloseupUsbInserted != null &&
        sinkEnlargerArea != null && sinkEnlargerAreaCloseup != null && sinkCloseupPlugged != null &&
        EnlargedEmptyFloorBase != null && doorCloseup != null && keypadCloseup != null;

    public Sprite EnlargedEmptyFloorBase => enlargedEmptyFloorBase != null ? enlargedEmptyFloorBase : enlargerReveal;

    public Sprite InventoryInspectionFor(InventoryItemType itemType)
    {
        switch (itemType)
        {
            case InventoryItemType.OldMetalHook: return oldMetalHook;
            case InventoryItemType.SinkPhoto1:
            case InventoryItemType.SinkPhoto2:
            case InventoryItemType.SinkPhoto3:
            case InventoryItemType.SinkPhoto4:
                return sinkPhoto1InventoryInspection;
            case InventoryItemType.RightOldPhotoFragment: return rightOldPhotoFragmentInventoryInspection;
            default: return null;
        }
    }

    public bool IsRoom2ReplacementArtComplete => oldMetalHook != null &&
        rightOldPhotoFragmentDrawerLayer != null && rightOldPhotoFragmentInventoryInspection != null &&
        computerMemoScreenBase != null && sinkCloseupDrained != null && sinkCloseupDrainedWithPhotos != null &&
        sinkPhoto1InventoryInspection != null && sinkPhoto2InventoryInspection != null &&
        sinkPhoto3InventoryInspection != null && sinkPhoto4InventoryInspection != null &&
        enlargerCloseupBeforeUse != null && enlargerPhoto1Loaded != null && enlargerPhoto2Loaded != null &&
        enlargerPhoto3Loaded != null && enlargerPhoto4Loaded != null && enlargedPhoto1Result != null &&
        enlargedPhoto2Result != null && enlargedPhoto3Result != null && enlargedPhoto4Result != null &&
        doorUnlockedCloseup != null;
}

public static class Room2ImageLibraryExtensions
{

    public static Sprite EnlargerLoadedPresentation(this Room2ImageLibrary library, Room2SinkPhoto photo)
    {
        if (library == null)
            return null;

        Sprite photoSpecific;
        switch (photo)
        {
            case Room2SinkPhoto.Photo1: photoSpecific = library.enlargerPhoto1Loaded; break;
            case Room2SinkPhoto.Photo2: photoSpecific = library.enlargerPhoto2Loaded; break;
            case Room2SinkPhoto.Photo3: photoSpecific = library.enlargerPhoto3Loaded; break;
            case Room2SinkPhoto.Photo4: photoSpecific = library.enlargerPhoto4Loaded; break;
            default: photoSpecific = null; break;
        }
        return photoSpecific != null ? photoSpecific : library.enlargerPhotoLoaded;
    }

    public static Sprite EnlargerMagnifiedPresentation(this Room2ImageLibrary library)
    {
        return library != null ? library.enlargerPhotoMagnified : null;
    }

    public static Sprite EnlargerResultFor(this Room2ImageLibrary library, Room2SinkPhoto photo)
    {
        if (library == null)
            return null;
        switch (photo)
        {
            case Room2SinkPhoto.Photo1:
                return library.enlargedPhoto1Result;
            case Room2SinkPhoto.Photo2:
                return library.enlargedPhoto2Result;
            case Room2SinkPhoto.Photo3:
                return library.enlargedPhoto3Result;
            case Room2SinkPhoto.Photo4:
                return library.enlargedPhoto4Result;
            default:
                return null;
        }
    }
}
