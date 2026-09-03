#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class FieldChoiceModalBatchTest
{
    [MenuItem("Tools/Shared/Run Field Choice Modal Batch Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            RunAssertionsOnly();
            Debug.Log("[FieldChoiceModalBatchTest] PASS - shared field-choice modal shell preserves presentation behavior.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    public static void RunAssertionsOnly()
    {
        GameObject canvasObject = new GameObject("FieldChoiceModalBatchTest_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        RectTransform root = canvasObject.GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(800f, 600f);

        FieldChoiceModal modal = new FieldChoiceModal(root, null);
        int inspectCount = 0;
        int acquireCount = 0;
        int cancelCount = 0;

        modal.Bind("낡은 금속 고리", "바닥에 떨어져 있다.",
            "확인한다", () => inspectCount++,
            "획득한다", () => acquireCount++,
            "취소", () => cancelCount++);
        modal.Open();

        Require(modal.IsOpen, "Open did not make the modal active.");
        Require(modal.BlocksRaycasts, "Open modal blocker does not intercept raycasts.");
        Require(modal.Title == "낡은 금속 고리", "Title binding failed.");
        Require(modal.Description == "바닥에 떨어져 있다.", "Description binding failed.");
        Require(modal.GetActionLabel(0) == "확인한다" && modal.GetActionLabel(1) == "획득한다" && modal.GetActionLabel(2) == "취소",
            "The three action labels were not bound in order.");
        Require(modal.RootTransform.GetSiblingIndex() == root.childCount - 1, "Open did not move the modal to the top sibling.");

        modal.InvokeAction(0);
        modal.InvokeAction(1);
        modal.InvokeAction(2);
        Require(inspectCount == 1 && acquireCount == 1 && cancelCount == 1,
            "Each modal callback should fire exactly once per explicit action invocation.");

        int oldInspectCount = inspectCount;
        int reboundAcquireCount = 0;
        modal.Bind("다른 물건", "다시 묶는다.",
            "확인한다", () => inspectCount += 10,
            "사용한다", () => reboundAcquireCount++,
            "취소", null);
        modal.InvokeAction(0);
        modal.InvokeAction(1);
        modal.InvokeAction(2);
        Require(inspectCount == oldInspectCount + 10, "Rebound action did not replace the old inspect callback.");
        Require(acquireCount == 1 && reboundAcquireCount == 1,
            "Rebind retained an old callback or failed to invoke the new callback.");
        Require(cancelCount == 1, "Null rebound callback should not retain the previous cancel action.");
        Require(modal.GetActionLabel(1) == "사용한다", "Rebind did not refresh action labels.");

        modal.Close();
        Require(!modal.IsOpen, "Close did not disable the shell.");
        Require(!modal.BlocksRaycasts, "Closed modal should not report active raycast blocking.");
        UnityEngine.Object.DestroyImmediate(canvasObject);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new Exception(message);
    }
}
#endif
