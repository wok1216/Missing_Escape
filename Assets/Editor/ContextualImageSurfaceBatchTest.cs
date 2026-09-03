#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ContextualImageSurfaceBatchTest
{
    private enum TestSurface
    {
        Overview,
        Desk,
        Closeup
    }

    [MenuItem("Tools/Shared/Run Contextual Image Surface Batch Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            RunAssertionsOnly();
            Debug.Log("[ContextualImageSurfaceBatchTest] PASS - shared contextual image surface preserves history and active hotspot filtering.");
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
        ContextualImageSurface<TestSurface, string> surface =
            new ContextualImageSurface<TestSurface, string>(() => blocked);
        List<string> cleared = new List<string>();
        int refreshCount = 0;
        bool enabled = true;
        blocked = false;

        surface.RegisterHotspot(new ContextualImageHotspot<TestSurface, string>(
            TestSurface.Overview,
            "DeskRoute",
            "desk-rect",
            () => enabled,
            () => { },
            "Desk route"));
        surface.RegisterHotspot(new ContextualImageHotspot<TestSurface, string>(
            TestSurface.Desk,
            "CloseupRoute",
            "closeup-rect",
            null,
            () => { },
            "Closeup route"));
        surface.RegisterHotspot(new ContextualImageHotspot<TestSurface, string>(
            TestSurface.Overview,
            "DisabledRoute",
            "disabled-rect",
            () => false,
            () => { },
            "Disabled route"));

        surface.SetHighlightClearer(id => cleared.Add(id));
        surface.SetRefreshAction(() => refreshCount++);
        surface.Navigate(TestSurface.Overview, false);

        Require(surface.HasCurrentSurface && surface.CurrentSurface == TestSurface.Overview, "Initial navigation did not set the typed surface.");
        Require(!surface.CanGoBack && surface.HistoryDepth == 0, "Initial no-remember navigation should not create Back history.");
        Require(Ids(surface.ActiveHotspots) == "DeskRoute", "Active hotspots were not filtered to current enabled surface.");

        surface.Navigate(TestSurface.Desk, true);
        Require(surface.CurrentSurface == TestSurface.Desk && surface.CanGoBack && surface.HistoryDepth == 1,
            "Remember navigation did not push exactly one Back entry.");
        Require(cleared.Count == 6 && refreshCount == 2, "Navigation should clear registered highlights and refresh through public seams.");
        Require(Ids(surface.ActiveHotspots) == "CloseupRoute", "Desk active hotspot was not exposed after navigation.");

        surface.Navigate(TestSurface.Desk, true);
        Require(surface.HistoryDepth == 1, "Duplicate same-surface navigation pushed duplicate history.");

        surface.Navigate(TestSurface.Closeup, false);
        Require(surface.HistoryDepth == 1 && surface.CurrentSurface == TestSurface.Closeup,
            "No-remember replacement did not preserve existing Back history.");
        Require(surface.GoBack() && surface.CurrentSurface == TestSurface.Overview && !surface.CanGoBack,
            "Back did not restore the remembered prior surface.");

        blocked = true;
        Require(Ids(surface.ActiveHotspots) == string.Empty, "External blocked predicate did not suppress active hotspots.");
        blocked = false;
        enabled = false;
        Require(Ids(surface.ActiveHotspots) == string.Empty, "Hotspot enabled predicate did not suppress active hotspot.");
    }

    private static bool blocked;

    private static string Ids(IReadOnlyList<ContextualImageHotspot<TestSurface, string>> hotspots)
    {
        List<string> ids = new List<string>();
        foreach (ContextualImageHotspot<TestSurface, string> hotspot in hotspots)
            ids.Add(hotspot.Id);
        return string.Join(",", ids.ToArray());
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
