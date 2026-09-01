public enum Room2ActionResult
{
    Success = 0,
    AlreadyComplete = 1,
    MissingPrerequisite = 2,
    IncorrectInput = 3
}

public enum Room2Photo
{
    X = 0,
    Y = 1,
    Z = 2,
    W = 3
}

public enum Room2OnwardResult
{
    Eligible = 0,
    MissingLeftPiece = 1,
    MissingRightPiece = 2
}

public sealed class Room2Rules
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

    public bool IsPhotoAvailable(Room2Photo photo)
    {
        return AreSinkPhotosCollected && IsValidPhoto(photo);
    }

    public Room2ActionResult InspectPhoto(Room2Photo photo)
    {
        if (!IsValidPhoto(photo))
            return Room2ActionResult.IncorrectInput;

        if (!AreSinkPhotosCollected)
            return Room2ActionResult.MissingPrerequisite;

        int index = (int)photo;
        if (revealedPhotos[index])
            return Room2ActionResult.AlreadyComplete;

        revealedPhotos[index] = true;
        return Room2ActionResult.Success;
    }

    public bool IsPhotoRevealed(Room2Photo photo)
    {
        return IsValidPhoto(photo) && revealedPhotos[(int)photo];
    }

    public bool TryGetPhotoMapping(Room2Photo photo, out int mapping)
    {
        if (!IsPhotoRevealed(photo))
        {
            mapping = 0;
            return false;
        }

        switch (photo)
        {
            case Room2Photo.X:
                mapping = 1;
                return true;
            case Room2Photo.Y:
                mapping = 2;
                return true;
            case Room2Photo.Z:
                mapping = 3;
                return true;
            case Room2Photo.W:
                mapping = 4;
                return true;
            default:
                mapping = 0;
                return false;
        }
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

    private static bool IsValidPhoto(Room2Photo photo)
    {
        return photo >= Room2Photo.X && photo <= Room2Photo.W;
    }
}
