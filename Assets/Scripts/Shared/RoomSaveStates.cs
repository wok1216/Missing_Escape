using System;
using UnityEngine;

// Explicit persisted fields. No scene objects, reflection, input buffers or action replay.
public partial class Room1GameController
{
    [Serializable] public sealed class SaveState
    {
        public bool newspaperRead, leftOpen, rightOpen, leftDone, rightDone, phoneUnlocked, doorUnlocked, cleared;
    }
    public SaveState CaptureSaveState() => new SaveState {
        newspaperRead = NewspaperRead, leftOpen = LeftDrawerOpen, rightOpen = RightDrawerOpen,
        leftDone = LeftDrawerCompleted, rightDone = RightDrawerCompleted, phoneUnlocked = PhoneUnlocked,
        doorUnlocked = DoorUnlocked, cleared = RoomCleared };
    public void RestoreSaveState(SaveState s)
    {
        NewspaperRead = s.newspaperRead; LeftDrawerOpen = s.leftOpen; RightDrawerOpen = s.rightOpen;
        LeftDrawerCompleted = s.leftDone; RightDrawerCompleted = s.rightDone;
        PhoneUnlocked = s.phoneUnlocked; DoorUnlocked = s.doorUnlocked; RoomCleared = s.cleared;
        if (RoomCleared && RoomCountdownTimer.SharedRemainingSeconds > 0f) roomUI?.ShowRoomClear();
    }
    public bool IsSaveReady => roomUI != null && countdownTimer != null;
}

public sealed partial class Room2Rules
{
    [Serializable] public sealed class SaveState
    {
        public bool memo, hook, drained, photos, rightPiece, unlocked;
        public bool[] revealed;
    }
    public SaveState CaptureSaveState() => new SaveState {
        memo = IsMemoAvailable, hook = HasHook, drained = IsSinkDrained, photos = AreSinkPhotosCollected,
        rightPiece = HasRightOldPhotoPiece, unlocked = IsExitUnlocked, revealed = (bool[])revealedPhotos.Clone() };
    public void RestoreSaveState(SaveState s)
    {
        if (s?.revealed == null || s.revealed.Length != 4) throw new ArgumentException("Invalid Room2 save.");
        IsMemoAvailable = s.memo; HasHook = s.hook; IsSinkDrained = s.drained; AreSinkPhotosCollected = s.photos;
        HasRightOldPhotoPiece = s.rightPiece; IsExitUnlocked = s.unlocked;
        Array.Copy(s.revealed, revealedPhotos, 4);
    }
}

public sealed partial class Room3Rules
{
    [Serializable] public sealed class SaveState
    {
        public bool[] sources, revealed, acquired, fixedLetters;
        public int boardIndex;
        public bool cabinet, album, photoCreated, photoPlaced, photoInspected, drawerUnlocked, drawerOpen,
            notice, tissue, tissueConsumed, mirrorClean, mirrorEvidence, faceMatch, exitOpen, exitUsed;
    }
    public SaveState CaptureSaveState() => new SaveState {
        sources = (bool[])sourceOpened.Clone(), revealed = (bool[])letterRevealed.Clone(),
        acquired = (bool[])letterAcquired.Clone(), fixedLetters = (bool[])letterFixed.Clone(), boardIndex = BoardNextLetterIndex,
        cabinet = IsCabinetUnlocked, album = IsAlbumInspected, photoCreated = IsCombinedPhotoCreated,
        photoPlaced = IsCombinedPhotoPlaced, photoInspected = IsCompletedPhotoInspected,
        drawerUnlocked = IsDrawerUnlocked, drawerOpen = IsDrawerOpen, notice = IsNoticeAcquired,
        tissue = IsTissueAcquired, tissueConsumed = IsTissueConsumed, mirrorClean = IsMirrorCleaned,
        mirrorEvidence = IsMirrorEvidenceInspected, faceMatch = IsFaceMatchEstablished, exitOpen = IsExitOpen, exitUsed = IsExitUsed };
    public void RestoreSaveState(SaveState s)
    {
        if (s == null || s.sources?.Length != 4 || s.revealed?.Length != 5 || s.acquired?.Length != 5 ||
            s.fixedLetters?.Length != 5 || s.boardIndex < 0 || s.boardIndex > 4) throw new ArgumentException("Invalid Room3 save.");
        Array.Copy(s.sources, sourceOpened, 4); Array.Copy(s.revealed, letterRevealed, 5);
        Array.Copy(s.acquired, letterAcquired, 5); Array.Copy(s.fixedLetters, letterFixed, 5);
        BoardNextLetterIndex = s.boardIndex;
        cabinetLock.RestoreSolvedState(s.cabinet); directionLock.RestoreSolvedState(s.drawerUnlocked);
        IsAlbumInspected = s.album; IsCombinedPhotoCreated = s.photoCreated; IsCombinedPhotoPlaced = s.photoPlaced;
        IsCompletedPhotoInspected = s.photoInspected; IsDrawerOpen = s.drawerOpen; IsNoticeInspected = s.notice;
        IsTissueAcquired = s.tissue; IsTissueConsumed = s.tissueConsumed; IsMirrorCleaned = s.mirrorClean;
        IsMirrorEvidenceInspected = s.mirrorEvidence; IsFaceMatchEstablished = s.faceMatch;
        IsExitOpen = s.exitOpen; IsExitUsed = s.exitUsed;
        CalendarValue = s.exitOpen ? ExitCalendarValue : InitialCalendarValue;
    }
}

public partial class Room4GameController
{
    [Serializable] public sealed class SaveState
    {
        public bool drawerOpen, drawerUnlocked, film, filmPlaced, filmVisible, door, cleared;
        public bool mapInitialized;
        public Vector2[] route;
    }
    public bool IsSaveReady => roomUI != null && countdownTimer != null;
    public SaveState CaptureSaveState() => new SaveState {
        drawerOpen = DrawerOpened, drawerUnlocked = DrawerUnlocked, film = FilmCollected, filmPlaced = FilmPlacedOnMap,
        filmVisible = FilmOverlayVisible, door = DoorUnlocked, cleared = RoomCleared,
        mapInitialized = roomUI.MapExampleInitialized, route = roomUI.CaptureMapRoute() };
    public void RestoreSaveState(SaveState s)
    {
        DrawerOpened = s.drawerOpen; DrawerUnlocked = s.drawerUnlocked; FilmCollected = s.film;
        FilmPlacedOnMap = s.filmPlaced; FilmOverlayVisible = s.filmVisible; DoorUnlocked = s.door; RoomCleared = s.cleared;
        roomUI.RestoreMapRoute(s.mapInitialized, s.route);
        roomUI.RefreshCurrentView();
        if (RoomCleared && RoomCountdownTimer.SharedRemainingSeconds > 0f) roomUI.ShowRoomClear();
    }
}

public partial class Room5GameController
{
    [Serializable] public sealed class SaveState
    {
        public bool blackboard, record, doyunOpen, doyunUnlocked, openedDoyun, minjunOpen, note, minjunUnlocked, studentId, ending;
        public int lastDesk;
        public bool[] desks;
    }
    public bool IsSaveReady => roomUI != null && countdownTimer != null;
    public SaveState CaptureSaveState() => new SaveState {
        blackboard = BlackboardOpened, record = InterviewRecordCollected, doyunOpen = DoyunLockerOpened,
        doyunUnlocked = DoyunLockerUnlocked, openedDoyun = HasOpenedDoyunLocker, minjunOpen = MinjunLockerOpened,
        note = BetrayalNoteCollected, minjunUnlocked = MinjunLockerUnlocked, studentId = StudentIdInspected,
        ending = EndingStarted, lastDesk = LastMovedDesk, desks = (bool[])movedDesks.Clone() };
    public void RestoreSaveState(SaveState s)
    {
        if (s?.desks == null || s.desks.Length != 6 || s.lastDesk < 0 || s.lastDesk > 5) throw new ArgumentException("Invalid Room5 save.");
        BlackboardOpened = s.blackboard; InterviewRecordCollected = s.record; DoyunLockerOpened = s.doyunOpen;
        DoyunLockerUnlocked = s.doyunUnlocked; HasOpenedDoyunLocker = s.openedDoyun; MinjunLockerOpened = s.minjunOpen;
        BetrayalNoteCollected = s.note; MinjunLockerUnlocked = s.minjunUnlocked; StudentIdInspected = s.studentId;
        EndingStarted = s.ending; LastMovedDesk = s.lastDesk; Array.Copy(s.desks, movedDesks, 6);
        roomUI?.RefreshCurrentView();
        if (EndingStarted) { countdownTimer?.StopTimer(); roomUI?.ShowEnding(); }
    }
}
