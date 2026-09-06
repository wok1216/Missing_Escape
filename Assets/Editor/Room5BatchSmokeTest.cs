#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Room5BatchSmokeTest
{
    private static int updateCount;
    private static bool exitEditorWhenFinished;

    [MenuItem("Tools/Room 5/Run Smoke Test")]
    public static void Run()
    {
        exitEditorWhenFinished = Application.isBatchMode;
        EditorSceneManager.OpenScene("Assets/Scenes/Room5.unity");
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        EditorApplication.isPlaying = true;
    }

    private static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode)
            return;

        updateCount = 0;
        EditorApplication.update += ValidateAfterStartup;
    }

    private static void ValidateAfterStartup()
    {
        updateCount++;
        if (updateCount < 5)
            return;

        EditorApplication.update -= ValidateAfterStartup;

        try
        {
            Room5GameController controller = UnityEngine.Object.FindFirstObjectByType<Room5GameController>();
            Require(controller != null, "Room5GameController was not created.");
            Require(GameObject.Find("Room5Canvas") != null, "Room5Canvas was not created.");
            Require(InventoryManager.Instance != null, "InventoryManager was not created.");
            Require(UnityEngine.Object.FindFirstObjectByType<RoomCountdownTimer>() != null,
                "Shared room timer was not created.");
            Require(Mathf.Abs(RoomCountdownTimer.SharedTotalSeconds - 3600f) < 0.1f,
                "Shared timer duration is not one hour in Room 5.");

            Require(!controller.BlackboardOpened, "Blackboard started in the opened state.");
            controller.OpenBlackboard();
            Require(controller.BlackboardOpened, "Blackboard did not open.");

            Room5ImageNavigationUI roomUI = UnityEngine.Object.FindFirstObjectByType<Room5ImageNavigationUI>();
            roomUI.ShowDesks();
            Require(roomUI.IsInterviewRecordObjectVisible, "Separate document object is missing before desk movement.");
            RectTransform documentRect = GameObject.Find("InterviewRecordObject").GetComponent<RectTransform>();
            Vector2 beforeDocumentAnchor = documentRect.anchorMin;
            controller.MoveDesk(4);
            Require(roomUI.IsInterviewRecordObjectVisible && documentRect.anchorMin != beforeDocumentAnchor,
                "Document must remain available and follow the moved lower-center desk.");
            controller.CollectInterviewRecord();
            Require(controller.InterviewRecordCollected && !roomUI.IsInterviewRecordObjectVisible,
                "Acquisition after desk movement must remove the document object and target.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.InterviewRecord),
                "Interview record was not added to inventory.");
            Require(InventoryManager.Instance.PreviewItem(InventoryItemType.InterviewRecord),
                "Interview record inventory preview could not be opened.");
            Require(InventoryManager.Instance.IsItemPreviewOpen,
                "Inventory item preview overlay was not shown in Room 5.");
            InventoryManager.Instance.CloseItemPreview();
            Require(InventoryManager.Instance.OpenCardForOwnedItem(InventoryItemType.InterviewRecord),
                "Could not select the acquired interview record.");
            InventoryManager.Instance.ConfirmCard();
            Require(roomUI.IsInterviewRecordReadingOpen && InventoryManager.Instance.HasItem(InventoryItemType.InterviewRecord),
                "Inventory confirmation must open the full record without consuming it.");

            Require(!controller.SubmitDoyunPassword("0000"), "Wrong locker password was accepted.");
            Require(controller.SubmitDoyunPassword("3142"), "Correct locker password was rejected.");
            controller.CollectBetrayalNote();
            Require(InventoryManager.Instance.HasItem(InventoryItemType.BetrayalNote),
                "Betrayal note was not added to inventory.");

            float beforePenalty = controller.RemainingSeconds;
            Require(!controller.MoveDesk(1), "Wrong desk was accepted as Minjun's desk.");
            Require(controller.RemainingSeconds <= beforePenalty - 59.9f,
                "Wrong desk did not deduct one minute.");
            Require(controller.MoveDesk(3), "Minjun's desk was rejected.");
            Require(controller.MinjunLockerUnlocked, "Minjun's locker did not unlock.");
            int completedDesk = controller.LastMovedDesk;
            controller.MoveDesk(2);
            Require(controller.LastMovedDesk == completedDesk && !controller.HasMovedDesk(2),
                "A solved desk puzzle must not accept further desk movement.");

            int historyBeforeCabinet = roomUI.NavigationHistoryDepth;
            controller.OpenMinjunLocker();
            Require(controller.MinjunLockerOpened && !roomUI.IsCabinetOpen && roomUI.NavigationHistoryDepth == historyBeforeCabinet,
                "Cabinet must open in place without opening a cabinet-detail overlay or pushing history.");
            controller.CloseMinjunLocker();
            Require(!controller.MinjunLockerOpened && controller.MinjunLockerUnlocked && roomUI.NavigationHistoryDepth == historyBeforeCabinet,
                "Closing the cabinet must preserve unlock state and navigation history.");
            controller.OpenMinjunLocker();
            Require(controller.MinjunLockerOpened, "Unlocked cabinet could not reopen.");
            controller.BeginEnding();
            Require(!controller.EndingStarted, "Ending started before student ID inspection.");
            controller.InspectStudentId();
            Require(controller.StudentIdInspected && !controller.EndingStarted, "Inspection should not automatically start the ending.");
            Require(!InventoryManager.Instance.HasItem(InventoryItemType.StudentId),
                "Field-only student ID was incorrectly added to inventory.");
            controller.BeginEnding();
            Require(controller.EndingStarted, "Ending did not start.");

            Debug.Log("[Room5SmokeTest] PASS - Room 5 full state flow completed.");
            Exit(0);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            Exit(1);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Exit(int exitCode)
    {
        EditorApplication.update -= ValidateAfterStartup;
        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;

        if (exitEditorWhenFinished)
            EditorApplication.Exit(exitCode);
        else
            EditorApplication.isPlaying = false;
    }
}
#endif
