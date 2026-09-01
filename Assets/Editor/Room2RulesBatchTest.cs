#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class Room2RulesBatchTest
{
    [MenuItem("Tools/Room 2/Run Rules Test")]
    public static void Run()
    {
        int exitCode = 0;

        try
        {
            TestComputerAndUsb();
            TestHookAndSink();
            TestSinkPhotos();
            TestRightOldPhotoPiece();
            TestExitKeypad();
            TestOnwardEligibility();
            Debug.Log("[Room2RulesBatchTest] PASS - all ROOM2 rule behaviors completed.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestComputerAndUsb()
    {
        Room2Rules rules = new Room2Rules();

        Require(rules.UseUsb(false) == Room2ActionResult.MissingPrerequisite,
            "Computer use without USB was not refused as a missing prerequisite.");
        Require(!rules.IsMemoAvailable, "Computer use without USB revealed the memo.");
        Require(rules.UseUsb(true) == Room2ActionResult.Success,
            "Available USB did not reveal the memo.");
        Require(rules.IsMemoAvailable, "Memo availability was not observable after USB use.");
        Require(rules.UseUsb(true) == Room2ActionResult.AlreadyComplete,
            "Repeated USB use did not report an already-available memo.");
        Require(rules.IsMemoAvailable, "Repeated USB use rolled memo availability backward.");
    }

    private static void TestHookAndSink()
    {
        Room2Rules rules = new Room2Rules();

        Require(rules.TryDrainSinkByHand() == Room2ActionResult.IncorrectInput,
            "A hand drain attempt did not report incorrect input.");
        Require(!rules.IsSinkDrained, "A hand drain attempt drained the sink.");
        Require(rules.TryDrainSinkWithHook() == Room2ActionResult.MissingPrerequisite,
            "Hook drain without acquiring the hook was not refused.");
        Require(!rules.IsSinkDrained, "A refused hook drain drained the sink.");
        Require(rules.CollectHook() == Room2ActionResult.Success,
            "Hook could not be collected.");
        Require(rules.HasHook, "Hook acquisition was not observable.");
        Require(rules.CollectHook() == Room2ActionResult.AlreadyComplete,
            "Repeated hook collection did not report already complete.");
        Require(rules.TryDrainSinkWithHook() == Room2ActionResult.Success,
            "Acquired hook did not drain the sink.");
        Require(rules.IsSinkDrained, "Drained sink state was not observable.");
        Require(rules.TryDrainSinkByHand() == Room2ActionResult.AlreadyComplete,
            "A hand attempt on the drained sink did not preserve completed state.");
        Require(rules.TryDrainSinkWithHook() == Room2ActionResult.AlreadyComplete,
            "Repeated hook drain did not report already drained.");
        Require(rules.IsSinkDrained, "Repeated drain interactions rolled sink state backward.");
    }

    private static void TestSinkPhotos()
    {
        Room2Rules rules = new Room2Rules();

        Require(rules.CollectSinkPhotos() == Room2ActionResult.MissingPrerequisite,
            "Photos were collectible before the sink drained.");
        Require(!rules.AreSinkPhotosCollected, "Refused photo collection created progress.");
        Require(rules.InspectPhoto(Room2Photo.X) == Room2ActionResult.MissingPrerequisite,
            "An uncollected photo could be inspected.");
        Require(!rules.IsPhotoRevealed(Room2Photo.X),
            "Inspecting an uncollected photo fabricated a reveal.");
        Require(!rules.TryGetPhotoMapping(Room2Photo.X, out int unavailableMapping) &&
                unavailableMapping == 0,
            "An uncollected photo exposed a mapping.");

        Require(rules.CollectHook() == Room2ActionResult.Success, "Photo setup could not collect hook.");
        Require(rules.TryDrainSinkWithHook() == Room2ActionResult.Success,
            "Photo setup could not drain sink.");
        Require(rules.CollectSinkPhotos() == Room2ActionResult.Success,
            "Drained sink did not provide its four photos.");
        Require(rules.AreSinkPhotosCollected, "Photo collection state was not observable.");
        Require(rules.IsPhotoAvailable(Room2Photo.X) && rules.IsPhotoAvailable(Room2Photo.Y) &&
                rules.IsPhotoAvailable(Room2Photo.Z) && rules.IsPhotoAvailable(Room2Photo.W),
            "Collection did not make four distinct X/Y/Z/W photos available.");
        Require(rules.CollectSinkPhotos() == Room2ActionResult.AlreadyComplete,
            "Repeated photo collection did not report already complete.");
        Require(!rules.TryGetPhotoMapping(Room2Photo.X, out int unrevealedMapping) &&
                unrevealedMapping == 0,
            "A collected but unrevealed photo exposed a mapping.");

        AssertPhoto(rules, Room2Photo.X, 1);
        AssertPhoto(rules, Room2Photo.Y, 2);
        AssertPhoto(rules, Room2Photo.Z, 3);
        AssertPhoto(rules, Room2Photo.W, 4);

        Room2Photo invalid = (Room2Photo)999;
        Require(!rules.IsPhotoAvailable(invalid), "Invalid photo identity appeared available.");
        Require(rules.InspectPhoto(invalid) == Room2ActionResult.IncorrectInput,
            "Invalid photo identity was not rejected.");
        Require(!rules.IsPhotoRevealed(invalid), "Invalid photo identity created reveal progress.");
        Require(!rules.TryGetPhotoMapping(invalid, out int invalidMapping),
            "Invalid photo identity fabricated a mapping.");
        Require(invalidMapping == 0, "Invalid mapping query did not return a safe default.");
        Require(rules.IsPhotoRevealed(Room2Photo.X) && rules.IsPhotoRevealed(Room2Photo.Y) &&
                rules.IsPhotoRevealed(Room2Photo.Z) && rules.IsPhotoRevealed(Room2Photo.W),
            "Invalid photo interaction rolled valid reveal state backward.");
    }

    private static void AssertPhoto(Room2Rules rules, Room2Photo photo, int expectedMapping)
    {
        Require(rules.InspectPhoto(photo) == Room2ActionResult.Success,
            photo + " could not be independently revealed after collection.");
        Require(rules.IsPhotoRevealed(photo), photo + " reveal was not observable.");
        Require(rules.TryGetPhotoMapping(photo, out int mapping) && mapping == expectedMapping,
            photo + " did not expose the specified mapping " + expectedMapping + ".");
        Require(rules.InspectPhoto(photo) == Room2ActionResult.AlreadyComplete,
            photo + " reinspection did not report an already-visible reveal.");
        Require(rules.IsPhotoRevealed(photo), photo + " reveal did not remain reinspectable.");
    }

    private static void TestRightOldPhotoPiece()
    {
        Room2Rules rules = new Room2Rules();

        Require(rules.CollectRightOldPhotoPiece() == Room2ActionResult.Success,
            "Right old-photo piece could not be collected.");
        Require(rules.HasRightOldPhotoPiece,
            "Right old-photo piece was not an independent observable fact.");
        Require(rules.CollectRightOldPhotoPiece() == Room2ActionResult.AlreadyComplete,
            "Repeated right-piece collection did not report already complete.");
        Require(rules.HasRightOldPhotoPiece,
            "Repeated right-piece collection rolled acquisition backward.");
    }

    private static void TestExitKeypad()
    {
        Room2Rules rules = new Room2Rules();

        Require(Room2Rules.ExpectedExitCode == "3412",
            "The observable expected exit code does not match the ROOM2 Spec literal.");
        Require(rules.SubmitExitCode(null) == Room2ActionResult.IncorrectInput,
            "Null keypad input was not rejected.");
        Require(rules.SubmitExitCode(string.Empty) == Room2ActionResult.IncorrectInput,
            "Empty keypad input was not rejected.");
        Require(rules.SubmitExitCode("341") == Room2ActionResult.IncorrectInput,
            "Wrong-length keypad input was not rejected.");
        Require(rules.SubmitExitCode("0000") == Room2ActionResult.IncorrectInput,
            "Wrong keypad code was accepted.");
        Require(!rules.IsExitUnlocked, "Malformed or wrong input unlocked the exit.");
        Require(rules.SubmitExitCode("3412") == Room2ActionResult.Success,
            "The ROOM2 Spec code 3412 did not unlock the exit.");
        Require(rules.IsExitUnlocked, "Exit unlock was not observable.");
        Require(rules.SubmitExitCode("3412") == Room2ActionResult.AlreadyComplete,
            "Repeated correct code did not report already unlocked.");
        Require(rules.IsExitUnlocked, "Repeated keypad submission relocked the exit.");
    }

    private static void TestOnwardEligibility()
    {
        Room2Rules missingRightRules = new Room2Rules();
        Require(missingRightRules.CheckOnwardEligibility(true) == Room2OnwardResult.MissingRightPiece,
            "Eligibility did not distinguish a missing right piece.");
        Require(!missingRightRules.HasRightOldPhotoPiece,
            "Eligibility check fabricated the missing right piece.");

        Room2Rules missingLeftRules = new Room2Rules();
        Require(missingLeftRules.CollectRightOldPhotoPiece() == Room2ActionResult.Success,
            "Eligibility setup could not collect the right piece.");
        Require(missingLeftRules.CheckOnwardEligibility(false) == Room2OnwardResult.MissingLeftPiece,
            "Eligibility did not distinguish a missing left piece.");
        Require(missingLeftRules.HasRightOldPhotoPiece,
            "Missing-left eligibility check removed the right piece.");
        Require(missingLeftRules.CheckOnwardEligibility(true) == Room2OnwardResult.Eligible,
            "Both actual old-photo pieces did not produce onward eligibility.");

        Room2Rules unlockedWithoutPieces = new Room2Rules();
        Require(unlockedWithoutPieces.SubmitExitCode("3412") == Room2ActionResult.Success,
            "Continuity setup could not unlock keypad.");
        Require(unlockedWithoutPieces.CheckOnwardEligibility(true) == Room2OnwardResult.MissingRightPiece,
            "Keypad acceptance incorrectly implied onward eligibility.");
        Require(unlockedWithoutPieces.IsExitUnlocked,
            "Onward refusal rolled keypad acceptance backward.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
