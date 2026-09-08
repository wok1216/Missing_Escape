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
        if (updateCount < 5 || SceneEntryInputGuard.IsBlocked)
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
            float timeBeforeBlockedDesk = controller.RemainingSeconds;
            Require(!controller.MoveDesk(4) && !controller.HasMovedDesk(4) &&
                    Mathf.Abs(controller.RemainingSeconds - timeBeforeBlockedDesk) < .1f,
                "Desk movement/penalty occurred before the locked cabinet was opened.");
            Require(!controller.SubmitDoyunPassword("0000"), "Wrong locker password was accepted.");
            var privateInstance = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            typeof(Room5ImageNavigationUI).GetMethod("OpenDoyunLocker", privateInstance).Invoke(roomUI, null);
            Require(roomUI.IsCabinetOpen, "Regression fixture must open the real lock inspection overlay.");
            Require(controller.SubmitDoyunPassword("3142") && !controller.DoyunLockerOpened && !controller.CanMoveDesks,
                "Unlock alone should not enable desks before cabinet opening.");
            // Execute the real post-delay path, including CloseCabinet; a direct controller open misses the bug.
            var finishUnlock = (System.Collections.IEnumerator)typeof(Room5ImageNavigationUI)
                .GetMethod("FinishLockerUnlock", privateInstance).Invoke(roomUI, null);
            Require(finishUnlock.MoveNext() && finishUnlock.Current is WaitForSecondsRealtime,
                "Unlock completion must retain its realtime feedback delay.");
            Require(!finishUnlock.MoveNext() && !roomUI.IsCabinetOpen,
                "Unlock completion failed to close the lock overlay.");
            Require(controller.CanMoveDesks, "Opening Doyun cabinet did not enable desk movement.");
            Require(!roomUI.IsDeskInstructionVisible, "Unlock/open must not show the instruction before note acquisition.");
            controller.MoveDesk(4);
            Require(roomUI.IsInterviewRecordObjectVisible && documentRect.anchorMin != beforeDocumentAnchor,
                "Document must remain available and follow the moved lower-center desk.");
            roomUI.ShowInterviewRecord();
            Require(roomUI.IsInterviewRecordReadingOpen, "Pickup must simultaneously enlarge the record.");
            var scroll = (UnityEngine.UI.ScrollRect)typeof(Room5ImageNavigationUI).GetField("recordScroll",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(roomUI);
            Require(UnityEngine.EventSystems.EventSystem.current != null &&
                    UnityEngine.EventSystems.EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() != null,
                "Record scrolling requires an EventSystem and Input System UI module, including direct Room5 startup.");
            Require(scroll.gameObject.activeInHierarchy && scroll.vertical && !scroll.horizontal &&
                    scroll.content.rect.height > scroll.viewport.rect.height && scroll.content.rect.width == 1000f,
                "Record must enlarge to viewport width and overflow vertically for scrolling.");
            scroll.content.anchoredPosition = new Vector2(0f, 200f);
            Require(roomUI.ProcessInspectionPointer(new Vector2(-10000f, -10000f)), "Outside record click did not dismiss.");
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
            Require(scroll.gameObject.activeInHierarchy && scroll.content.anchoredPosition == Vector2.zero,
                "Inventory record reading must reuse the scroll view and reopen at the top.");

            Require(roomUI.ProcessInspectionPointer(new Vector2(-10000f, -10000f)) && InventoryManager.Instance.IsOpen,
                "Inventory record reading must close back to inventory.");
            roomUI.ShowNote();
            Require(roomUI.IsDeskInstructionVisible && Room5ImageNavigationUI.DeskInstructionDuration == 15f,
                "Successful note pickup must show the instruction for 15 realtime seconds.");
            var instruction = (UnityEngine.UI.Text)typeof(Room5ImageNavigationUI).GetField("messageText", privateInstance).GetValue(roomUI);
            Require(instruction.text == "민준의 책상을 움직이시오.\n다른 사람 책상을 움직이면 시간이 1분 차감됩니다." &&
                    instruction.resizeTextForBestFit && instruction.verticalOverflow == VerticalWrapMode.Overflow,
                "Bottom instruction must include both complete sentences without vertical truncation.");
            float instructionUntil = (float)typeof(Room5ImageNavigationUI).GetField("deskInstructionUntil", privateInstance).GetValue(roomUI);
            roomUI.ShowMessage("This ordinary hint must stay hidden.");
            Require(roomUI.IsDeskInstructionVisible, "An ordinary message cancelled the required instruction.");
            Require(roomUI.ProcessInspectionPointer(new Vector2(-10000f, -10000f)), "Outside note click did not dismiss.");
            controller.CloseDoyunLocker();
            Require(!controller.DoyunLockerOpened && controller.CanMoveDesks, "Closing an empty cabinet should preserve earned desk access.");
            controller.OpenDoyunLocker();
            controller.CollectBetrayalNote();
            Require((float)typeof(Room5ImageNavigationUI).GetField("deskInstructionUntil", privateInstance).GetValue(roomUI) == instructionUntil,
                "Reopening or duplicate pickup must not restart the note-acquisition instruction.");
            Require(InventoryManager.Instance.HasItem(InventoryItemType.BetrayalNote),
                "Betrayal note was not added to inventory.");
            Require(InventoryManager.Instance.OpenCardForOwnedItem(InventoryItemType.BetrayalNote), "Note card could not open.");
            InventoryManager.Instance.ConfirmCard();
            var notePreview = (UnityEngine.UI.Image)typeof(Room5ImageNavigationUI).GetField("inspectionImage",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(roomUI);
            Require(notePreview.gameObject.activeInHierarchy && notePreview.sprite.texture == Resources.Load<Room5ImageLibrary>("Room5ImageLibrary").noteDetail.texture,
                "Inventory note confirmation did not show the newly mapped artwork.");
            Require(roomUI.ProcessInspectionPointer(new Vector2(-10000f, -10000f)), "Inventory note did not dismiss on outside click.");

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
            Require(controller.StudentIdInspected && controller.EndingStarted, "Student ID click must immediately start the ending.");
            Require(!InventoryManager.Instance.HasItem(InventoryItemType.StudentId),
                "Field-only student ID was incorrectly added to inventory.");
            controller.BeginEnding();
            Require(controller.EndingStarted, "Ending did not start.");
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var presentation = GamePresentation.GetOrCreate();
            Require(presentation.State == GamePresentation.ScreenState.PoliceReveal && GamePresentation.InputBlocked,
                "ID confirmation must reveal the police before the video, with gameplay input blocked.");
            var timer = UnityEngine.Object.FindFirstObjectByType<RoomCountdownTimer>();
            var walker = (UnityEngine.UI.Image)typeof(RoomCountdownTimer).GetField("walker", flags).GetValue(timer);
            Require(!timer.IsRunning && walker.sprite.texture == Resources.Load<Texture2D>("Presentation/police"),
                "ID confirmation must stop time and replace the gauge character with the police sheet.");
            var knocks = (AudioSource)typeof(GamePresentation).GetField("doorKnocks", flags).GetValue(presentation);
            Require(knocks != null && knocks.clip != null && !knocks.loop && !knocks.playOnAwake && knocks.spatialBlend == 0f,
                "Police reveal must have the one-shot, non-positional door-knock clip configured.");
            Require(!roomUI.ProcessInspectionPointer(new Vector2(-10000f, -10000f)), "Ending must not dismiss like a pickup preview.");
            float knockDeadline = (float)typeof(GamePresentation).GetField("deadline", flags).GetValue(presentation);
            Require(knockDeadline - Time.realtimeSinceStartup >= knocks.clip.length - .2f,
                "Police view must wait for the full knock clip rather than a fixed 1.5-second reveal.");
            typeof(GamePresentation).GetMethod("Update", flags).Invoke(presentation, null);
            Require(presentation.State == GamePresentation.ScreenState.PoliceReveal,
                "Flashback started while the knock clip was still due to play.");
            presentation.BeginEnding();
            Require(presentation.State == GamePresentation.ScreenState.PoliceReveal &&
                    (float)typeof(GamePresentation).GetField("deadline", flags).GetValue(presentation) == knockDeadline,
                "Duplicate ending trigger changed the phase or restarted the knock wait.");
            // Video decoding/completion and visible layout are deliberately outside this state smoke test.
            var screenTitle = (UnityEngine.UI.Text)typeof(Room5ImageNavigationUI).GetField("screenTitle", flags).GetValue(roomUI);
            Require(!screenTitle.transform.parent.gameObject.activeSelf, "Room 5 screen-name tag is still visible.");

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
