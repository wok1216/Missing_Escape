#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class RoomTimerGradientBatchTest
{
    [MenuItem("Tools/Room Timer/Run Gradient Test")]
    public static void Run()
    {
        int exitCode = 0;
        GameObject root = null;
        try
        {
            var settings = Resources.Load<RoomTimerSettings>("RoomTimerSettings");
            Require(settings != null && settings.IsReady, "Timer settings/artwork missing.");
            Require(Mathf.Approximately(settings.gaugeOpacity, 0.2f), "Artwork opacity changed.");
            root = new GameObject("GradientTest", typeof(RectTransform), typeof(Image));
            var image = root.GetComponent<Image>();
            image.color = settings.redBarColor;
            var gradient = root.AddComponent<RoomTimerBarGradient>();
            float[] elapsed = { 0f, 0.25f, 0.5f, 0.75f, 1f };
            Color32[] expectedLeft = {
                new Color32(216, 58, 50, 191), new Color32(178, 41, 40, 191),
                new Color32(139, 23, 29, 191), new Color32(96, 15, 21, 191)
            };
            for (int sample = 0; sample < elapsed.Length; sample++)
            {
                float progress = elapsed[sample];
                image.rectTransform.sizeDelta = new Vector2(400f * (1f - progress), 34f);
                gradient.Configure(settings.redBarMiddleColor, settings.redBarEndColor, progress);
                using (var mesh = new VertexHelper())
                {
                    gradient.ModifyMesh(mesh);
                    int count = progress < 0.5f ? 8 : progress < 1f ? 4 : 0;
                    Require(mesh.currentVertCount == count, "Unexpected segment count at " + progress);
                    if (count == 0) continue;
                    UIVertex first = new UIVertex(), last = new UIVertex();
                    mesh.PopulateUIVertex(ref first, 0);
                    mesh.PopulateUIVertex(ref last, count - 1);
                    RequireColor(first.color, expectedLeft[sample]);
                    RequireColor(last.color, new Color32(53, 7, 12, 191));
                    Require(Mathf.Abs(first.position.x - image.rectTransform.rect.xMin) < 0.01f &&
                        Mathf.Abs(last.position.x - image.rectTransform.rect.xMax) < 0.01f,
                        "Gradient does not cover the remaining bar.");
                    if (count == 8)
                    {
                        UIVertex midpoint = new UIVertex();
                        mesh.PopulateUIVertex(ref midpoint, 2);
                        RequireColor(midpoint.color, new Color32(139, 23, 29, 191));
                        float globalX = progress * 400f + midpoint.position.x - first.position.x;
                        Require(Mathf.Abs(globalX - 200f) < 0.01f, "Midpoint moved along the track.");
                    }
                }
            }
            Debug.Log("[RoomTimerGradientBatchTest] PASS - fixed gradient colors, opacity, midpoint, remaining width and empty bar.");
        }
        catch (Exception exception) { Debug.LogException(exception); exitCode = 1; }
        finally { if (root != null) UnityEngine.Object.DestroyImmediate(root); }
        if (Application.isBatchMode) EditorApplication.Exit(exitCode);
    }

    private static void RequireColor(Color32 actual, Color32 expected)
    {
        Require(Mathf.Abs(actual.r - expected.r) <= 1 && Mathf.Abs(actual.g - expected.g) <= 1 &&
            Mathf.Abs(actual.b - expected.b) <= 1 && Mathf.Abs(actual.a - expected.a) <= 1,
            "Unexpected gradient color: " + actual + " expected " + expected);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
