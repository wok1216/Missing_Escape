using UnityEngine;

[CreateAssetMenu(fileName = "Room3ImageLibrary", menuName = "Room 3/Image Library")]
public sealed class Room3ImageLibrary : ScriptableObject
{
    [Header("Base surfaces")]
    public Sprite overview;
    public Sprite leftWall;
    public Sprite centerWall;
    public Sprite rightWall;
    public Sprite coffeeTable;

    [Header("Source state and letter layers")]
    public Sprite leftWallWithoutInteractables;
    public Sprite leftWallLRevealed;
    public Sprite leftWallURevealed;
    public Sprite rightWallBRevealed;
    public Sprite rightWallTvCabinetOpen;
    public Sprite coffeeTableMRevealed;
    public Sprite pictureFrameLayer;
    public Sprite blueCushionLayer;
    public Sprite magazineLayer;
    public Sprite letterLLayer;
    public Sprite letterBLayer;
    public Sprite letterULayer;
    public Sprite letterMLayer;

    [Header("Letter board progression")]
    public Sprite letterBoardA;
    public Sprite letterBoardAL;
    public Sprite letterBoardALB;
    public Sprite letterBoardALBU;
    public Sprite letterBoardALBUM;

    [Header("Blank controls")]
    public Sprite cabinetLetterLockBlank;
    public Sprite directionLockBlank;
    public Sprite calendarBlank;
    public Sprite calendarDeviceLayer;

    [Header("State views")]
    public Sprite cabinetOpen;
    public Sprite drawerOpen;
    public Sprite activityAlbumEmpty;
    public Sprite activityAlbumPhotoPlaced;

    [Header("Items")]
    public Sprite combinedOldPhotoItem;
    [Tooltip("Stored only as a source reference; unsuitable for live item rendering because it has a white background.")]
    public Sprite tissueRawWhiteBackgroundReference;

    [Header("Missing/replaceable placeholder hooks")]
    public Sprite cleanMirror;
    public Sprite studentInterviewNotice;
    public Sprite openExit;
    public Sprite successFeedback;
    public Sprite refusalFeedback;

    public bool IsTissueRawReferenceUnsuitableForLiveItemRendering => tissueRawWhiteBackgroundReference != null;

    public bool HasSuppliedBaseSurfaces => overview != null && leftWall != null && centerWall != null &&
        rightWall != null && coffeeTable != null;

    public bool HasSuppliedBlankControls => cabinetLetterLockBlank != null && directionLockBlank != null &&
        calendarBlank != null;

    public Sprite BaseSurfaceFor(Room3ViewSurface surface)
    {
        switch (surface)
        {
            case Room3ViewSurface.Overview: return overview;
            case Room3ViewSurface.LeftWall: return leftWall;
            case Room3ViewSurface.CenterWall: return centerWall;
            case Room3ViewSurface.RightWall: return rightWall;
            case Room3ViewSurface.CoffeeTable: return coffeeTable;
            default: return null;
        }
    }

    public Sprite InventorySpriteFor(InventoryItemType itemType)
    {
        switch (itemType)
        {
            case InventoryItemType.Room3LetterL: return letterLLayer;
            case InventoryItemType.Room3LetterB: return letterBLayer;
            case InventoryItemType.Room3LetterU: return letterULayer;
            case InventoryItemType.Room3LetterM: return letterMLayer;
            case InventoryItemType.CombinedOldPhoto: return combinedOldPhotoItem;
            case InventoryItemType.CleanTissue: return null;
            case InventoryItemType.StudentInterviewNotice: return studentInterviewNotice;
            default: return null;
        }
    }
}
