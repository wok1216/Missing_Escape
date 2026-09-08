using System;
using System.Collections.Generic;

public enum Room3ActionResult
{
    Success = 0,
    AlreadyComplete = 1,
    MissingPrerequisite = 2,
    IncorrectInput = 3
}

public enum Room3BoardLetter
{
    A = 0,
    L = 1,
    B = 2,
    U = 3,
    M = 4
}

public enum Room3LetterSource
{
    PictureFrame = 0,
    TvCabinetCompartment = 1,
    SofaCushion = 2,
    CoffeeTableMagazine = 3
}

public enum Room3Direction
{
    Up = 0,
    Right = 1,
    Down = 2,
    Left = 3
}

public readonly struct Room3CalendarValue : IEquatable<Room3CalendarValue>
{
    public Room3CalendarValue(int year, int month, int day)
    {
        Year = year;
        Month = month;
        Day = day;
    }

    public int Year { get; }
    public int Month { get; }
    public int Day { get; }

    public bool Equals(Room3CalendarValue other)
    {
        return Year == other.Year && Month == other.Month && Day == other.Day;
    }

    public override bool Equals(object obj)
    {
        return obj is Room3CalendarValue other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = hash * 31 + Year;
            hash = hash * 31 + Month;
            hash = hash * 31 + Day;
            return hash;
        }
    }

    public static bool operator ==(Room3CalendarValue left, Room3CalendarValue right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(Room3CalendarValue left, Room3CalendarValue right)
    {
        return !left.Equals(right);
    }

    public override string ToString()
    {
        return Year.ToString("0000") + "/" + Month.ToString("00") + "/" + Day.ToString("00");
    }
}

public sealed partial class Room3Rules
{
    public static readonly IReadOnlyList<Room3BoardLetter> BoardMovableOrder = Array.AsReadOnly(
        new[] { Room3BoardLetter.L, Room3BoardLetter.B, Room3BoardLetter.U, Room3BoardLetter.M });
    public static readonly IReadOnlyList<char> CabinetCandidates = Array.AsReadOnly(
        new[] { 'A', 'L', 'B', 'U', 'M', 'C', 'D', 'E', 'R' });
    public static readonly IReadOnlyList<char> CabinetInitialValues = Array.AsReadOnly(
        new[] { 'C', 'D', 'E', 'R', 'C' });
    public static readonly IReadOnlyList<char> CabinetSolutionValues = Array.AsReadOnly(
        new[] { 'A', 'L', 'B', 'U', 'M' });
    public static readonly IReadOnlyList<Room3Direction> DirectionCandidates = Array.AsReadOnly(
        new[] { Room3Direction.Up, Room3Direction.Right, Room3Direction.Down, Room3Direction.Left });
    public static readonly IReadOnlyList<Room3Direction> DirectionInitialValues = Array.AsReadOnly(
        new[] { Room3Direction.Up, Room3Direction.Up, Room3Direction.Up, Room3Direction.Up, Room3Direction.Up });
    public static readonly IReadOnlyList<Room3Direction> DirectionSolutionValues = Array.AsReadOnly(
        new[] { Room3Direction.Up, Room3Direction.Down, Room3Direction.Left, Room3Direction.Down, Room3Direction.Right });
    public static readonly Room3CalendarValue InitialCalendarValue = new Room3CalendarValue(0, 0, 0);
    public static readonly Room3CalendarValue ExitCalendarValue = new Room3CalendarValue(2015, 5, 20);

    private readonly bool[] sourceOpened = new bool[4];
    private readonly bool[] letterRevealed = new bool[5];
    private readonly bool[] letterAcquired = new bool[5];
    private readonly bool[] letterFixed = new bool[5];
    private readonly CyclingLock<char> cabinetLock;
    private readonly CyclingLock<Room3Direction> directionLock;

    public Room3Rules()
    {
        letterRevealed[(int)Room3BoardLetter.A] = true;
        letterAcquired[(int)Room3BoardLetter.A] = true;
        letterFixed[(int)Room3BoardLetter.A] = true;
        cabinetLock = new CyclingLock<char>(CabinetCandidates, CabinetInitialValues, CabinetSolutionValues);
        directionLock = new CyclingLock<Room3Direction>(DirectionCandidates, DirectionInitialValues, DirectionSolutionValues);
        CalendarValue = InitialCalendarValue;
    }

    public IReadOnlyList<char> CabinetLockValues => cabinetLock.Values;
    public IReadOnlyList<char> CabinetLockCandidates => cabinetLock.Candidates;
    public bool IsCabinetLockRetired => cabinetLock.IsRetired;
    public IReadOnlyList<Room3Direction> DirectionLockValues => directionLock.Values;
    public IReadOnlyList<Room3Direction> DirectionLockCandidates => directionLock.Candidates;
    public bool IsDirectionLockRetired => directionLock.IsRetired;
    public int BoardNextLetterIndex { get; private set; }
    public bool IsBoardComplete => BoardNextLetterIndex >= BoardMovableOrder.Count;
    public Room3CalendarValue CalendarValue { get; private set; }
    public bool IsCabinetUnlocked => cabinetLock.IsSolved;
    public bool IsAlbumInspected { get; private set; }
    public bool IsCutOutDiscovered => IsAlbumInspected;
    public bool IsPhotoCombinationEnabled => IsCutOutDiscovered;
    public bool IsCombinedPhotoCreated { get; private set; }
    public bool IsCombinedPhotoPlaced { get; private set; }
    public bool IsCompletedPhotoInspected { get; private set; }
    public bool IsGazeAvailable => IsCompletedPhotoInspected;
    public bool IsDrawerUnlocked => directionLock.IsSolved;
    public bool IsDrawerOpen { get; private set; }
    public bool IsNoticeInspected { get; private set; }
    // Compatibility for existing callers/save fixtures: this now records reading, not ownership.
    public bool IsNoticeAcquired => IsNoticeInspected;
    public bool IsTissueAcquired { get; private set; }
    public bool IsTissueConsumed { get; private set; }
    public bool IsMirrorCleaned { get; private set; }
    public bool IsMirrorEvidenceInspected { get; private set; }
    public bool IsFaceMatchEstablished { get; private set; }
    public bool IsExitOpen { get; private set; }
    public bool IsExitUsed { get; private set; }

    public Room3ActionResult OpenLetterSource(Room3LetterSource source)
    {
        if (!IsValidSource(source))
            return Room3ActionResult.IncorrectInput;

        int index = (int)source;
        if (sourceOpened[index])
            return Room3ActionResult.AlreadyComplete;

        sourceOpened[index] = true;
        letterRevealed[(int)GetLetterForSource(source)] = true;
        return Room3ActionResult.Success;
    }

    public bool IsSourceOpened(Room3LetterSource source)
    {
        return IsValidSource(source) && sourceOpened[(int)source];
    }

    public bool IsLetterRevealed(Room3BoardLetter letter)
    {
        return IsValidLetter(letter) && letterRevealed[(int)letter];
    }

    public bool WasLetterAcquired(Room3BoardLetter letter)
    {
        return IsValidLetter(letter) && letterAcquired[(int)letter];
    }

    public bool IsLetterFixed(Room3BoardLetter letter)
    {
        return IsValidLetter(letter) && letterFixed[(int)letter];
    }

    public Room3ActionResult CanAcquireLetter(Room3LetterSource source)
    {
        if (!IsValidSource(source))
            return Room3ActionResult.IncorrectInput;

        Room3BoardLetter letter = GetLetterForSource(source);
        if (!IsLetterRevealed(letter))
            return Room3ActionResult.MissingPrerequisite;

        return WasLetterAcquired(letter) || IsLetterFixed(letter)
            ? Room3ActionResult.AlreadyComplete
            : Room3ActionResult.Success;
    }

    public Room3ActionResult CommitLetterAcquired(Room3LetterSource source)
    {
        Room3ActionResult precheck = CanAcquireLetter(source);
        if (precheck != Room3ActionResult.Success)
            return precheck;

        letterAcquired[(int)GetLetterForSource(source)] = true;
        return Room3ActionResult.Success;
    }

    public Room3BoardLetter GetLetterForSource(Room3LetterSource source)
    {
        switch (source)
        {
            case Room3LetterSource.PictureFrame:
                return Room3BoardLetter.L;
            case Room3LetterSource.TvCabinetCompartment:
                return Room3BoardLetter.B;
            case Room3LetterSource.SofaCushion:
                return Room3BoardLetter.U;
            case Room3LetterSource.CoffeeTableMagazine:
                return Room3BoardLetter.M;
            default:
                throw new ArgumentOutOfRangeException(nameof(source));
        }
    }

    public bool TryGetNextExpectedBoardLetter(out Room3BoardLetter letter)
    {
        if (IsBoardComplete)
        {
            letter = default(Room3BoardLetter);
            return false;
        }

        letter = BoardMovableOrder[BoardNextLetterIndex];
        return true;
    }

    public Room3ActionResult CanPlaceBoardLetter(Room3BoardLetter letter, bool hasCurrentCarriedLetter)
    {
        if (!IsValidLetter(letter))
            return Room3ActionResult.IncorrectInput;

        if (IsLetterFixed(letter))
            return Room3ActionResult.AlreadyComplete;

        if (letter == Room3BoardLetter.A)
            return Room3ActionResult.IncorrectInput;

        if (!WasLetterAcquired(letter) || !hasCurrentCarriedLetter)
            return Room3ActionResult.MissingPrerequisite;

        if (!TryGetNextExpectedBoardLetter(out Room3BoardLetter expected) || letter != expected)
            return Room3ActionResult.IncorrectInput;

        return Room3ActionResult.Success;
    }

    public Room3ActionResult CommitBoardLetterPlaced(Room3BoardLetter letter)
    {
        Room3ActionResult invariantCheck = CanPlaceBoardLetter(letter, true);
        if (invariantCheck != Room3ActionResult.Success)
            return invariantCheck;

        letterFixed[(int)letter] = true;
        BoardNextLetterIndex++;
        return Room3ActionResult.Success;
    }

    public CyclingLockStepResult CycleCabinetLock(int positionIndex, int delta)
    {
        return cabinetLock.Cycle(positionIndex, delta);
    }

    public Room3ActionResult InspectAlbum()
    {
        if (!IsCabinetUnlocked)
            return Room3ActionResult.MissingPrerequisite;

        IsAlbumInspected = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult CanCreateCombinedPhoto(bool hasLeftOldPhotoPiece, bool hasRightOldPhotoPiece)
    {
        if (IsCombinedPhotoCreated)
            return Room3ActionResult.AlreadyComplete;

        if (!IsCutOutDiscovered || !hasLeftOldPhotoPiece || !hasRightOldPhotoPiece)
            return Room3ActionResult.MissingPrerequisite;

        return Room3ActionResult.Success;
    }

    public Room3ActionResult CommitCombinedPhotoCreated()
    {
        Room3ActionResult prerequisiteCheck = CanCreateCombinedPhoto(true, true);
        if (prerequisiteCheck != Room3ActionResult.Success)
            return prerequisiteCheck;

        IsCombinedPhotoCreated = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult CanPlaceCombinedPhoto(bool hasCombinedPhoto)
    {
        if (IsCombinedPhotoPlaced)
            return Room3ActionResult.AlreadyComplete;

        if (!IsCombinedPhotoCreated || !hasCombinedPhoto)
            return Room3ActionResult.MissingPrerequisite;

        return Room3ActionResult.Success;
    }

    public Room3ActionResult CommitCombinedPhotoPlaced()
    {
        Room3ActionResult prerequisiteCheck = CanPlaceCombinedPhoto(true);
        if (prerequisiteCheck != Room3ActionResult.Success)
            return prerequisiteCheck;

        IsCombinedPhotoPlaced = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult InspectCompletedPhoto()
    {
        if (!IsCombinedPhotoPlaced)
            return Room3ActionResult.MissingPrerequisite;

        IsCompletedPhotoInspected = true;
        UpdateFaceMatch();
        return Room3ActionResult.Success;
    }

    public CyclingLockStepResult CycleDirectionLock(int positionIndex, int delta)
    {
        return directionLock.Cycle(positionIndex, delta);
    }

    public Room3ActionResult OpenDrawer()
    {
        if (!IsDrawerUnlocked)
            return Room3ActionResult.MissingPrerequisite;
        if (IsDrawerOpen)
            return Room3ActionResult.AlreadyComplete;

        IsDrawerOpen = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult CloseDrawer()
    {
        if (!IsDrawerUnlocked || !IsDrawerOpen)
            return Room3ActionResult.MissingPrerequisite;

        IsDrawerOpen = false;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult CanAcquireNotice()
    {
        if (IsNoticeAcquired)
            return Room3ActionResult.AlreadyComplete;

        if (!IsDrawerUnlocked || !IsDrawerOpen)
            return Room3ActionResult.MissingPrerequisite;

        return Room3ActionResult.Success;
    }

    public Room3ActionResult CommitNoticeAcquired()
    {
        Room3ActionResult prerequisiteCheck = CanAcquireNotice();
        if (prerequisiteCheck != Room3ActionResult.Success)
            return prerequisiteCheck;

        IsNoticeInspected = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult InspectNotice()
    {
        if (!IsDrawerUnlocked || !IsDrawerOpen) return Room3ActionResult.MissingPrerequisite;
        IsNoticeInspected = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult CanAcquireTissue()
    {
        return IsTissueAcquired ? Room3ActionResult.AlreadyComplete : Room3ActionResult.Success;
    }

    public Room3ActionResult CommitTissueAcquired()
    {
        Room3ActionResult prerequisiteCheck = CanAcquireTissue();
        if (prerequisiteCheck != Room3ActionResult.Success)
            return prerequisiteCheck;

        IsTissueAcquired = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult CanCleanMirror(bool hasCurrentTissue)
    {
        if (IsMirrorCleaned)
            return Room3ActionResult.AlreadyComplete;

        if (!IsTissueAcquired || !hasCurrentTissue)
            return Room3ActionResult.MissingPrerequisite;

        return Room3ActionResult.Success;
    }

    public Room3ActionResult CommitMirrorCleaned()
    {
        Room3ActionResult prerequisiteCheck = CanCleanMirror(true);
        if (prerequisiteCheck != Room3ActionResult.Success)
            return prerequisiteCheck;

        IsTissueConsumed = true;
        IsMirrorCleaned = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult InspectMirrorEvidence()
    {
        if (!IsMirrorCleaned)
            return Room3ActionResult.MissingPrerequisite;

        IsMirrorEvidenceInspected = true;
        UpdateFaceMatch();
        return Room3ActionResult.Success;
    }

    public Room3ActionResult SetCalendar(Room3CalendarValue value)
    {
        if (!IsCalendarInRange(value))
            return Room3ActionResult.IncorrectInput;

        CalendarValue = value;
        if (value == ExitCalendarValue)
            IsExitOpen = true;
        return Room3ActionResult.Success;
    }

    public Room3ActionResult UseExit()
    {
        if (!IsExitOpen)
            return Room3ActionResult.MissingPrerequisite;

        if (IsExitUsed)
            return Room3ActionResult.AlreadyComplete;

        IsExitUsed = true;
        return Room3ActionResult.Success;
    }

    public static bool IsCalendarInRange(Room3CalendarValue value)
    {
        if (value.Year < 2014 || value.Year > 2016 || value.Month < 1 || value.Month > 12)
            return false;

        return value.Day >= 1 && value.Day <= DateTime.DaysInMonth(value.Year, value.Month);
    }

    private void UpdateFaceMatch()
    {
        IsFaceMatchEstablished = IsCompletedPhotoInspected && IsMirrorEvidenceInspected;
    }

    private static bool IsValidLetter(Room3BoardLetter letter)
    {
        return letter == Room3BoardLetter.A || letter == Room3BoardLetter.L || letter == Room3BoardLetter.B
            || letter == Room3BoardLetter.U || letter == Room3BoardLetter.M;
    }

    private static bool IsValidSource(Room3LetterSource source)
    {
        return source == Room3LetterSource.PictureFrame || source == Room3LetterSource.TvCabinetCompartment
            || source == Room3LetterSource.SofaCushion || source == Room3LetterSource.CoffeeTableMagazine;
    }
}
