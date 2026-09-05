#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class Room3RulesBatchTest
{
    [MenuItem("Tools/Room3/Run Room3 Rules Batch Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            TestApprovedConstantsAndInitialFacts();
            TestSourceOpeningRevealAndLetterAcquisitionHistory();
            TestLetterBoardStrictOrderAndNoCabinetUnlockSideEffect();
            TestCabinetLockExactConfigurationUnlockAndRetirement();
            TestAlbumPhotoAndGazePrerequisites();
            TestDirectionLockExactConfigurationUnlockAndRetirement();
            TestNoticeAcquisitionAndReinspection();
            TestTissueMirrorAndFaceMatchBranchOrders();
            TestCalendarAndExitTransitions();
            Debug.Log("[Room3RulesBatchTest] PASS - ROOM3 pure domain rules verified.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestApprovedConstantsAndInitialFacts()
    {
        Room3Rules rules = new Room3Rules();

        Require(rules.GetLetterForSource(Room3LetterSource.PictureFrame) == Room3BoardLetter.L, "Picture frame must reveal L.");
        Require(rules.GetLetterForSource(Room3LetterSource.TvCabinetCompartment) == Room3BoardLetter.B, "TV compartment must reveal B.");
        Require(rules.GetLetterForSource(Room3LetterSource.SofaCushion) == Room3BoardLetter.U, "Sofa cushion must reveal U.");
        Require(rules.GetLetterForSource(Room3LetterSource.CoffeeTableMagazine) == Room3BoardLetter.M, "Coffee-table magazine must reveal M.");
        RequireSequence(Room3Rules.BoardMovableOrder, new[] { Room3BoardLetter.L, Room3BoardLetter.B, Room3BoardLetter.U, Room3BoardLetter.M }, "Board movable order changed.");
        Require(IsReadOnly(Room3Rules.BoardMovableOrder) && IsReadOnly(Room3Rules.CabinetCandidates)
            && IsReadOnly(Room3Rules.CabinetInitialValues) && IsReadOnly(Room3Rules.CabinetSolutionValues)
            && IsReadOnly(Room3Rules.DirectionCandidates) && IsReadOnly(Room3Rules.DirectionInitialValues)
            && IsReadOnly(Room3Rules.DirectionSolutionValues), "Published puzzle configuration must be read-only.");
        Require(rules.IsLetterFixed(Room3BoardLetter.A) && rules.WasLetterAcquired(Room3BoardLetter.A), "A must start fixed/acquired.");
        Require(!rules.IsBoardComplete && rules.TryGetNextExpectedBoardLetter(out Room3BoardLetter next) && next == Room3BoardLetter.L, "Board must start expecting L.");
        RequireSequence(rules.CabinetLockCandidates, new[] { 'A', 'L', 'B', 'U', 'M', 'C', 'D', 'E', 'R' }, "Cabinet candidates changed.");
        RequireSequence(rules.CabinetLockValues, new[] { 'C', 'D', 'E', 'R', 'C' }, "Cabinet initial values changed.");
        RequireSequence(rules.DirectionLockCandidates, new[] { Room3Direction.Up, Room3Direction.Right, Room3Direction.Down, Room3Direction.Left }, "Direction candidates changed.");
        RequireSequence(rules.DirectionLockValues, new[] { Room3Direction.Up, Room3Direction.Up, Room3Direction.Up, Room3Direction.Up, Room3Direction.Up }, "Direction initial values changed.");
        Require(rules.CalendarValue == new Room3CalendarValue(2014, 8, 3), "Calendar must start at 2014/08/03.");
    }

    private static void TestSourceOpeningRevealAndLetterAcquisitionHistory()
    {
        Room3Rules rules = new Room3Rules();

        Require(rules.OpenLetterSource((Room3LetterSource)99) == Room3ActionResult.IncorrectInput,
            "Unknown source must be refused without mutation.");
        Require(rules.CanAcquireLetter(Room3LetterSource.PictureFrame) == Room3ActionResult.MissingPrerequisite, "Hidden L cannot be acquired.");
        Require(!rules.WasLetterAcquired(Room3BoardLetter.L), "Hidden L cannot be recorded acquired.");
        Require(rules.OpenLetterSource(Room3LetterSource.PictureFrame) == Room3ActionResult.Success, "Opening frame should succeed.");
        Require(rules.IsSourceOpened(Room3LetterSource.PictureFrame) && rules.IsLetterRevealed(Room3BoardLetter.L), "Opening frame should persist and reveal L.");
        Require(rules.OpenLetterSource(Room3LetterSource.PictureFrame) == Room3ActionResult.AlreadyComplete, "Repeat opening should be AlreadyComplete.");
        Require(rules.IsSourceOpened(Room3LetterSource.PictureFrame) && rules.IsLetterRevealed(Room3BoardLetter.L), "Repeat opening regressed reveal state.");
        Require(rules.CommitLetterAcquired(Room3LetterSource.PictureFrame) == Room3ActionResult.Success, "Commit acquired L should succeed after reveal.");
        Require(rules.WasLetterAcquired(Room3BoardLetter.L), "Acquisition history should persist.");
        Require(rules.CommitLetterAcquired(Room3LetterSource.PictureFrame) == Room3ActionResult.AlreadyComplete, "Duplicate acquisition should not duplicate.");
        Require(rules.WasLetterAcquired(Room3BoardLetter.L), "Duplicate acquisition regressed history.");
    }

    private static void TestLetterBoardStrictOrderAndNoCabinetUnlockSideEffect()
    {
        Room3Rules rules = CreateRulesWithAllLettersAcquired();

        Require(rules.CanPlaceBoardLetter(Room3BoardLetter.B, true) == Room3ActionResult.IncorrectInput, "B must be refused before L.");
        Require(!rules.IsLetterFixed(Room3BoardLetter.B), "Wrong board input mutated B.");
        Require(rules.CanPlaceBoardLetter(Room3BoardLetter.L, false) == Room3ActionResult.MissingPrerequisite, "Acquired history alone is not current possession.");
        Require(rules.CommitBoardLetterPlaced(Room3BoardLetter.A) == Room3ActionResult.AlreadyComplete, "Already-fixed A should be refused without mutation.");
        Require(rules.CommitBoardLetterPlaced(Room3BoardLetter.L) == Room3ActionResult.Success, "L placement should succeed.");
        Require(rules.CommitBoardLetterPlaced(Room3BoardLetter.L) == Room3ActionResult.AlreadyComplete, "Repeat L placement should be AlreadyComplete.");
        Require(rules.TryGetNextExpectedBoardLetter(out Room3BoardLetter next) && next == Room3BoardLetter.B, "Board should advance to B.");
        Require(rules.CommitBoardLetterPlaced(Room3BoardLetter.B) == Room3ActionResult.Success, "B placement should succeed.");
        Require(rules.CommitBoardLetterPlaced(Room3BoardLetter.U) == Room3ActionResult.Success, "U placement should succeed.");
        Require(rules.CommitBoardLetterPlaced(Room3BoardLetter.M) == Room3ActionResult.Success, "M placement should succeed.");
        Require(rules.IsBoardComplete, "ALBUM board should complete after L/B/U/M.");
        Require(!rules.IsCabinetUnlocked, "Completing board must not unlock cabinet by itself.");

        Room3Rules unacquired = new Room3Rules();
        unacquired.OpenLetterSource(Room3LetterSource.PictureFrame);
        Require(unacquired.CanPlaceBoardLetter(Room3BoardLetter.L, true) == Room3ActionResult.MissingPrerequisite, "Unacquired revealed L should be refused.");
        Require(!unacquired.IsLetterFixed(Room3BoardLetter.L), "Unacquired board refusal mutated state.");
    }

    private static void TestCabinetLockExactConfigurationUnlockAndRetirement()
    {
        Room3Rules rules = new Room3Rules();

        CyclingLockStepResult wrong = rules.CycleCabinetLock(0, 1);
        Require(wrong.Status == CyclingLockStepStatus.Changed && !rules.IsCabinetUnlocked, "Wrong cabinet value should remain adjustable and locked.");
        Require(rules.CycleCabinetLock(0, -1).Status == CyclingLockStepStatus.Changed, "Wrong cabinet value should be adjustable back.");
        Require(rules.CycleCabinetLock(0, 4).Status == CyclingLockStepStatus.Changed, "Cabinet position 0 should cycle C to A.");
        Require(rules.CycleCabinetLock(1, 4).Status == CyclingLockStepStatus.Changed, "Cabinet position 1 should cycle D to L.");
        Require(rules.CycleCabinetLock(2, 4).Status == CyclingLockStepStatus.Changed, "Cabinet position 2 should cycle E to B.");
        Require(rules.CycleCabinetLock(3, 4).Status == CyclingLockStepStatus.Changed, "Cabinet position 3 should cycle R to U.");
        CyclingLockStepResult unlock = rules.CycleCabinetLock(4, 8);
        Require(unlock.Status == CyclingLockStepStatus.UnlockedNow && rules.IsCabinetUnlocked && rules.IsCabinetLockRetired, "ALBUM must unlock and retire cabinet once.");
        RequireSequence(rules.CabinetLockValues, new[] { 'A', 'L', 'B', 'U', 'M' }, "Cabinet solution values changed.");
        Require(rules.CycleCabinetLock(0, 1).Status == CyclingLockStepStatus.Retired, "Retired cabinet should refuse repeats.");
        RequireSequence(rules.CabinetLockValues, new[] { 'A', 'L', 'B', 'U', 'M' }, "Retired cabinet relocked or mutated.");
    }

    private static void TestAlbumPhotoAndGazePrerequisites()
    {
        Room3Rules rules = new Room3Rules();

        Require(rules.InspectAlbum() == Room3ActionResult.MissingPrerequisite, "Album requires unlocked cabinet.");
        SolveCabinet(rules);
        Require(rules.InspectAlbum() == Room3ActionResult.Success, "Unlocked album inspection should succeed.");
        Require(rules.IsAlbumInspected && rules.IsCutOutDiscovered && rules.IsPhotoCombinationEnabled, "Album must enable cut-out/photo combination facts.");
        Require(rules.InspectAlbum() == Room3ActionResult.Success, "Album should be reinspectable.");
        Require(rules.CanCreateCombinedPhoto(false, true) == Room3ActionResult.MissingPrerequisite, "Combination requires actual left piece.");
        Require(rules.CanCreateCombinedPhoto(true, false) == Room3ActionResult.MissingPrerequisite, "Combination requires actual right piece.");
        Require(rules.CommitCombinedPhotoCreated() == Room3ActionResult.Success, "Combined-photo commit should succeed after cut-out discovery.");
        Require(rules.CommitCombinedPhotoCreated() == Room3ActionResult.AlreadyComplete, "Combined photo is one-time.");
        Require(rules.CanPlaceCombinedPhoto(false) == Room3ActionResult.MissingPrerequisite, "Placement requires current combined-photo possession.");
        Require(rules.InspectCompletedPhoto() == Room3ActionResult.MissingPrerequisite, "Photo inspection requires placement.");
        Require(!rules.IsGazeAvailable && !rules.IsFaceMatchEstablished, "Placement missing should not expose gaze/match.");
        Require(rules.CommitCombinedPhotoPlaced() == Room3ActionResult.Success, "Combined-photo placement should succeed.");
        Require(!rules.IsGazeAvailable && !rules.IsFaceMatchEstablished, "Placement alone must not expose gaze/match.");
        Require(rules.InspectCompletedPhoto() == Room3ActionResult.Success, "Completed-photo inspection should succeed after placement.");
        Require(rules.IsCompletedPhotoInspected && rules.IsGazeAvailable, "Completed-photo inspection must expose gaze.");
    }

    private static void TestDirectionLockExactConfigurationUnlockAndRetirement()
    {
        Room3Rules rules = new Room3Rules();

        CyclingLockStepResult wrong = rules.CycleDirectionLock(1, 1);
        Require(wrong.Status == CyclingLockStepStatus.Changed && !rules.IsDrawerUnlocked, "Wrong direction value should remain adjustable and locked.");
        Require(rules.CycleDirectionLock(1, -1).Status == CyclingLockStepStatus.Changed, "Wrong direction value should be adjustable back.");
        Require(rules.CycleDirectionLock(1, 2).Status == CyclingLockStepStatus.Changed, "Direction position 1 should cycle Up to Down.");
        Require(rules.CycleDirectionLock(2, -1).Status == CyclingLockStepStatus.Changed, "Direction position 2 should cycle Up to Left.");
        Require(rules.CycleDirectionLock(3, 2).Status == CyclingLockStepStatus.Changed, "Direction position 3 should cycle Up to Down.");
        CyclingLockStepResult unlock = rules.CycleDirectionLock(4, 1);
        Require(unlock.Status == CyclingLockStepStatus.UnlockedNow && rules.IsDrawerUnlocked && rules.IsDirectionLockRetired, "Up/Down/Left/Down/Right must unlock and retire drawer once.");
        RequireSequence(rules.DirectionLockValues, new[] { Room3Direction.Up, Room3Direction.Down, Room3Direction.Left, Room3Direction.Down, Room3Direction.Right }, "Direction solution values changed.");
        Require(rules.CycleDirectionLock(0, 1).Status == CyclingLockStepStatus.Retired, "Retired drawer should refuse repeats.");
        RequireSequence(rules.DirectionLockValues, new[] { Room3Direction.Up, Room3Direction.Down, Room3Direction.Left, Room3Direction.Down, Room3Direction.Right }, "Retired drawer relocked or mutated.");
    }

    private static void TestNoticeAcquisitionAndReinspection()
    {
        Room3Rules rules = new Room3Rules();

        Require(rules.CanAcquireNotice() == Room3ActionResult.MissingPrerequisite, "Notice requires open drawer.");
        Require(rules.InspectNotice() == Room3ActionResult.MissingPrerequisite, "Hidden notice cannot be reinspected.");
        SolveDirectionLock(rules);
        Require(!rules.IsDrawerOpen && rules.CommitNoticeAcquired() == Room3ActionResult.MissingPrerequisite,
            "Unlocking must not open the drawer or expose the notice automatically.");
        Require(rules.OpenDrawer() == Room3ActionResult.Success && rules.IsDrawerOpen,
            "Unlocked drawer should open explicitly.");
        Require(rules.CommitNoticeAcquired() == Room3ActionResult.Success, "Notice acquisition should succeed from the open drawer.");
        Require(rules.IsNoticeAcquired, "Notice acquisition fact should persist.");
        Require(rules.CommitNoticeAcquired() == Room3ActionResult.AlreadyComplete, "Notice acquisition should be one-time.");
        Require(rules.InspectNotice() == Room3ActionResult.Success, "Acquired notice should be reinspectable.");
        Require(rules.CloseDrawer() == Room3ActionResult.Success && !rules.IsDrawerOpen, "Open drawer should close explicitly.");
        Require(rules.OpenDrawer() == Room3ActionResult.Success && rules.IsDrawerOpen, "Empty drawer should reopen explicitly.");
    }

    private static void TestTissueMirrorAndFaceMatchBranchOrders()
    {
        Room3Rules mirrorFirst = CreateRulesWithCompletedPhotoPlaced();
        Require(mirrorFirst.InspectMirrorEvidence() == Room3ActionResult.MissingPrerequisite, "Dirty mirror cannot be inspected for evidence.");
        Require(mirrorFirst.CanCleanMirror(false) == Room3ActionResult.MissingPrerequisite, "Cleaning requires current tissue possession.");
        Require(mirrorFirst.CommitTissueAcquired() == Room3ActionResult.Success, "Tissue acquisition should succeed once.");
        Require(mirrorFirst.CommitTissueAcquired() == Room3ActionResult.AlreadyComplete, "Tissue acquisition should be one-time.");
        Require(mirrorFirst.CommitMirrorCleaned() == Room3ActionResult.Success, "Mirror cleaning commit should succeed with acquired tissue.");
        Require(mirrorFirst.IsTissueConsumed && mirrorFirst.IsMirrorCleaned, "Cleaning should consume tissue fact and clean mirror.");
        Require(!mirrorFirst.IsMirrorEvidenceInspected && !mirrorFirst.IsFaceMatchEstablished, "Cleaning alone must not establish evidence or match.");
        Require(mirrorFirst.InspectMirrorEvidence() == Room3ActionResult.Success, "Cleaned mirror evidence inspection should succeed.");
        Require(mirrorFirst.IsMirrorEvidenceInspected && !mirrorFirst.IsFaceMatchEstablished, "Mirror evidence alone must not establish match.");
        Require(mirrorFirst.InspectCompletedPhoto() == Room3ActionResult.Success, "Completed photo inspection after mirror should succeed.");
        Require(mirrorFirst.IsFaceMatchEstablished, "Mirror-first order should establish face match after photo inspection.");

        Room3Rules photoFirst = CreateRulesWithCompletedPhotoPlaced();
        Require(photoFirst.InspectCompletedPhoto() == Room3ActionResult.Success, "Completed photo inspection first should succeed.");
        Require(!photoFirst.IsFaceMatchEstablished, "Photo alone must not establish match.");
        photoFirst.CommitTissueAcquired();
        photoFirst.CommitMirrorCleaned();
        Require(!photoFirst.IsFaceMatchEstablished, "Cleaning after photo still must not establish match until mirror evidence inspection.");
        Require(photoFirst.InspectMirrorEvidence() == Room3ActionResult.Success, "Mirror evidence inspection after photo should succeed.");
        Require(photoFirst.IsFaceMatchEstablished, "Photo-first order should establish face match after mirror inspection.");
        Require(photoFirst.CommitMirrorCleaned() == Room3ActionResult.AlreadyComplete, "Mirror cleaning should be one-time.");
    }

    private static void TestCalendarAndExitTransitions()
    {
        Room3Rules rules = new Room3Rules();

        Require(!rules.IsExitOpen && rules.CalendarValue == new Room3CalendarValue(2014, 8, 3), "Initial calendar date should be closed.");
        Require(rules.UseExit() == Room3ActionResult.MissingPrerequisite, "Closed exit use should be refused.");
        Require(rules.SetCalendar(new Room3CalendarValue(2013, 5, 20)) == Room3ActionResult.IncorrectInput, "Year below range should reject.");
        Require(rules.CalendarValue == new Room3CalendarValue(2014, 8, 3), "Out-of-range year mutated calendar.");
        Require(rules.SetCalendar(new Room3CalendarValue(2015, 0, 20)) == Room3ActionResult.IncorrectInput, "Month below range should reject.");
        Require(rules.CalendarValue == new Room3CalendarValue(2014, 8, 3), "Out-of-range month mutated calendar.");
        Require(rules.SetCalendar(new Room3CalendarValue(2015, 5, 32)) == Room3ActionResult.IncorrectInput, "Day above range should reject.");
        Require(rules.SetCalendar(new Room3CalendarValue(2015, 2, 30)) == Room3ActionResult.IncorrectInput, "Impossible month/day should reject.");
        Require(rules.CalendarValue == new Room3CalendarValue(2014, 8, 3), "Out-of-range day mutated calendar.");
        Require(rules.SetCalendar(new Room3CalendarValue(2014, 12, 31)) == Room3ActionResult.Success, "Wrong in-range date should be accepted.");
        Require(rules.CalendarValue == new Room3CalendarValue(2014, 12, 31) && !rules.IsExitOpen, "Wrong in-range date should stay closed.");
        Require(rules.SetCalendar(new Room3CalendarValue(2015, 5, 17)) == Room3ActionResult.Success, "Creation-date trap should be accepted.");
        Require(!rules.IsExitOpen, "2015/05/17 must remain closed.");
        Require(rules.SetCalendar(new Room3CalendarValue(2015, 5, 20)) == Room3ActionResult.Success, "Actual interview date should be accepted.");
        Require(rules.IsExitOpen, "2015/05/20 must open exit permanently.");
        Require(rules.SetCalendar(new Room3CalendarValue(2014, 1, 1)) == Room3ActionResult.Success, "Calendar should remain adjustable after opening.");
        Require(rules.IsExitOpen, "Exit should stay open permanently after solution date.");
        Require(rules.UseExit() == Room3ActionResult.Success, "Open exit use should complete.");
        Require(rules.UseExit() == Room3ActionResult.AlreadyComplete, "Exit completion should be idempotent.");
    }

    private static Room3Rules CreateRulesWithAllLettersAcquired()
    {
        Room3Rules rules = new Room3Rules();
        Room3LetterSource[] sources = {
            Room3LetterSource.SofaCushion,
            Room3LetterSource.CoffeeTableMagazine,
            Room3LetterSource.PictureFrame,
            Room3LetterSource.TvCabinetCompartment
        };
        for (int i = 0; i < sources.Length; i++)
        {
            Require(rules.OpenLetterSource(sources[i]) == Room3ActionResult.Success, "Source opening fixture failed.");
            Require(rules.CommitLetterAcquired(sources[i]) == Room3ActionResult.Success, "Letter acquisition fixture failed.");
        }
        return rules;
    }

    private static Room3Rules CreateRulesWithCompletedPhotoPlaced()
    {
        Room3Rules rules = new Room3Rules();
        SolveCabinet(rules);
        rules.InspectAlbum();
        rules.CommitCombinedPhotoCreated();
        rules.CommitCombinedPhotoPlaced();
        return rules;
    }

    private static void SolveCabinet(Room3Rules rules)
    {
        rules.CycleCabinetLock(0, 4);
        rules.CycleCabinetLock(1, 4);
        rules.CycleCabinetLock(2, 4);
        rules.CycleCabinetLock(3, 4);
        rules.CycleCabinetLock(4, 8);
    }

    private static void SolveDirectionLock(Room3Rules rules)
    {
        rules.CycleDirectionLock(1, 2);
        rules.CycleDirectionLock(2, -1);
        rules.CycleDirectionLock(3, 2);
        rules.CycleDirectionLock(4, 1);
    }

    private static void RequireSequence<T>(System.Collections.Generic.IReadOnlyList<T> actual, T[] expected, string message)
    {
        Require(actual.Count == expected.Length, message + " Count mismatch.");
        for (int i = 0; i < expected.Length; i++)
            Require(object.Equals(actual[i], expected[i]), message + " Index " + i + " expected " + expected[i] + " but was " + actual[i] + ".");
    }

    private static bool IsReadOnly<T>(System.Collections.Generic.IReadOnlyList<T> values)
    {
        return !(values is System.Collections.Generic.IList<T> mutable) || mutable.IsReadOnly;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
