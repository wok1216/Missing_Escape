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

            controller.CollectInterviewRecord();
            Require(controller.InterviewRecordCollected, "Interview record was not collected.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.InterviewRecord),
                "Interview record was not added to inventory.");
            Require(InventoryManager.Instance.PreviewItem(InventoryItemType.InterviewRecord),
                "Interview record inventory preview could not be opened.");
            Require(InventoryManager.Instance.IsItemPreviewOpen,
                "Inventory item preview overlay was not shown in Room 5.");
            InventoryManager.Instance.CloseItemPreview();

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

            controller.CollectStudentId();
            Require(controller.StudentIdCollected, "Student ID was not collected.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.StudentId),
                "Student ID was not added to inventory.");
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
