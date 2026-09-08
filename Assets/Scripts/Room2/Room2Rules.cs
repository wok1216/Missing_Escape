public enum Room2ActionResult
{
    Success = 0,
    AlreadyComplete = 1,
    MissingPrerequisite = 2,
    IncorrectInput = 3
}

public enum Room2SinkPhoto
{
    Photo1 = 0,
    Photo2 = 1,
    Photo3 = 2,
    Photo4 = 3
}

public enum Room2HiddenMark
{
    X = 0,
    Y = 1,
    Z = 2,
    W = 3
}

public readonly struct Room2PhotoReveal
{
    public Room2PhotoReveal(Room2SinkPhoto photo, int visibleNumber, Room2HiddenMark hiddenMark)
    {
        Photo = photo;
        VisibleNumber = visibleNumber;
        HiddenMark = hiddenMark;
    }

    public Room2SinkPhoto Photo { get; }
    public int VisibleNumber { get; }
    public Room2HiddenMark HiddenMark { get; }
}

public enum Room2OnwardResult
{
    Eligible = 0,
    MissingLeftPiece = 1,
    MissingRightPiece = 2
}

public sealed partial class Room2Rules
{
    public const string ExpectedExitCode = "3412";

    private readonly bool[] revealedPhotos = new bool[4];

    public bool IsMemoAvailable { get; private set; }
    public bool HasHook { get; private set; }
    public bool IsSinkDrained { get; private set; }
    public bool AreSinkPhotosCollected { get; private set; }
    public bool HasRightOldPhotoPiece { get; private set; }
    public bool IsExitUnlocked { get; private set; }

    public Room2ActionResult UseUsb(bool usbAvailable)
    {
        if (IsMemoAvailable)
            return Room2ActionResult.AlreadyComplete;

        if (!usbAvailable)
            return Room2ActionResult.MissingPrerequisite;

        IsMemoAvailable = true;
        return Room2ActionResult.Success;
    }

    public Room2ActionResult CollectHook()
    {
        if (HasHook)
            return Room2ActionResult.AlreadyComplete;

        HasHook = true;
        return Room2ActionResult.Success;
    }

    public Room2ActionResult TryDrainSinkByHand()
    {
        return IsSinkDrained
            ? Room2ActionResult.AlreadyComplete
            : Room2ActionResult.IncorrectInput;
    }

    public Room2ActionResult TryDrainSinkWithHook()
    {
        if (IsSinkDrained)
            return Room2ActionResult.AlreadyComplete;

        if (!HasHook)
            return Room2ActionResult.MissingPrerequisite;

        IsSinkDrained = true;
        return Room2ActionResult.Success;
    }

    public Room2ActionResult CollectSinkPhotos()
    {
        if (AreSinkPhotosCollected)
            return Room2ActionResult.AlreadyComplete;

        if (!IsSinkDrained)
            return Room2ActionResult.MissingPrerequisite;

        AreSinkPhotosCollected = true;
        return Room2ActionResult.Success;
    }

    public bool IsPhotoAvailable(Room2SinkPhoto photo)
    {
        return AreSinkPhotosCollected && IsValidPhoto(photo);
    }

    public Room2ActionResult InspectPhoto(Room2SinkPhoto photo)
    {
        if (!IsValidPhoto(photo))
            return Room2ActionResult.IncorrectInput;

        if (!AreSinkPhotosCollected)
            return Room2ActionResult.MissingPrerequisite;

        int index = GetPhotoIndex(photo);
        if (revealedPhotos[index])
            return Room2ActionResult.AlreadyComplete;

        revealedPhotos[index] = true;
        return Room2ActionResult.Success;
    }

    public bool IsPhotoRevealed(Room2SinkPhoto photo)
    {
        return IsValidPhoto(photo) && revealedPhotos[GetPhotoIndex(photo)];
    }

    public bool TryGetPhotoReveal(Room2SinkPhoto photo, out Room2PhotoReveal reveal)
    {
        if (!IsPhotoRevealed(photo))
        {
            reveal = default(Room2PhotoReveal);
            return false;
        }

        return TryCreateReveal(photo, out reveal);
    }

    public bool TryGetPhotoMapping(Room2SinkPhoto photo, out int mapping)
    {
        if (TryGetPhotoReveal(photo, out Room2PhotoReveal reveal))
        {
            mapping = reveal.VisibleNumber;
            return true;
        }

        mapping = 0;
        return false;
    }

    public Room2ActionResult CollectRightOldPhotoPiece()
    {
        if (HasRightOldPhotoPiece)
            return Room2ActionResult.AlreadyComplete;

        HasRightOldPhotoPiece = true;
        return Room2ActionResult.Success;
    }

    public Room2ActionResult SubmitExitCode(string code)
    {
        if (IsExitUnlocked)
            return code == ExpectedExitCode
                ? Room2ActionResult.AlreadyComplete
                : Room2ActionResult.IncorrectInput;

        if (code != ExpectedExitCode)
            return Room2ActionResult.IncorrectInput;

        IsExitUnlocked = true;
        return Room2ActionResult.Success;
    }

    public Room2OnwardResult CheckOnwardEligibility(bool hasLeftOldPhotoPiece)
    {
        if (!hasLeftOldPhotoPiece)
            return Room2OnwardResult.MissingLeftPiece;

        if (!HasRightOldPhotoPiece)
            return Room2OnwardResult.MissingRightPiece;

        return Room2OnwardResult.Eligible;
    }

    private static bool TryCreateReveal(Room2SinkPhoto photo, out Room2PhotoReveal reveal)
    {
        switch (photo)
        {
            case Room2SinkPhoto.Photo1:
                reveal = new Room2PhotoReveal(Room2SinkPhoto.Photo1, 3, Room2HiddenMark.Z);
                return true;
            case Room2SinkPhoto.Photo2:
                reveal = new Room2PhotoReveal(Room2SinkPhoto.Photo2, 4, Room2HiddenMark.W);
                return true;
            case Room2SinkPhoto.Photo3:
                reveal = new Room2PhotoReveal(Room2SinkPhoto.Photo3, 1, Room2HiddenMark.X);
                return true;
            case Room2SinkPhoto.Photo4:
                reveal = new Room2PhotoReveal(Room2SinkPhoto.Photo4, 2, Room2HiddenMark.Y);
                return true;
            default:
                reveal = default(Room2PhotoReveal);
                return false;
        }
    }

    private static bool IsValidPhoto(Room2SinkPhoto photo)
    {
        switch (photo)
        {
            case Room2SinkPhoto.Photo1:
            case Room2SinkPhoto.Photo2:
            case Room2SinkPhoto.Photo3:
            case Room2SinkPhoto.Photo4:
                return true;
            default:
                return false;
        }
    }

    private static int GetPhotoIndex(Room2SinkPhoto photo)
    {
        switch (photo)
        {
            case Room2SinkPhoto.Photo1:
                return 0;
            case Room2SinkPhoto.Photo2:
                return 1;
            case Room2SinkPhoto.Photo3:
                return 2;
            case Room2SinkPhoto.Photo4:
                return 3;
            default:
                return -1;
        }
    }
}
