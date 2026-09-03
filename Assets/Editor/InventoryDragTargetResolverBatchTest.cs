#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class InventoryDragTargetResolverBatchTest
{
    private enum TestItem
    {
        Key,
        Hook,
        Photo
    }

    private enum TestTarget
    {
        Door,
        Sink,
        Enlarger
    }

    private struct TestBounds
    {
        public TestBounds(float xMin, float xMax)
        {
            XMin = xMin;
            XMax = xMax;
        }

        public float XMin;
        public float XMax;
    }

    [MenuItem("Tools/Inventory/Run Drag Target Resolver Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            TestActivePredicateAndCompatibilityFiltering();
            TestStableTargetResolutionAndOutsideRefusal();
            TestWrongItemAndInactiveTargetRefusal();
            Debug.Log("[InventoryDragTargetResolverBatchTest] PASS - mechanical drag target resolver verified.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestActivePredicateAndCompatibilityFiltering()
    {
        bool sinkActive = true;
        bool enlargerActive = false;
        InventoryDragTargetResolver<TestItem, TestBounds, TestTarget> resolver = new InventoryDragTargetResolver<TestItem, TestBounds, TestTarget>();
        resolver.Register("Door", new TestBounds(0f, 10f), TestTarget.Door, () => true, item => item == TestItem.Key);
        resolver.Register("Sink", new TestBounds(10f, 20f), TestTarget.Sink, () => sinkActive, item => item == TestItem.Hook);
        resolver.Register("Enlarger", new TestBounds(20f, 30f), TestTarget.Enlarger, () => enlargerActive, item => item == TestItem.Photo);

        Require(resolver.IsActiveAndCompatible("Door", TestItem.Key), "Active compatible target was not reported compatible.");
        Require(!resolver.IsActiveAndCompatible("Door", TestItem.Hook), "Wrong item was reported compatible.");
        Require(!resolver.IsActiveAndCompatible("Missing", TestItem.Key), "Missing target id reported compatible.");
        Require(!resolver.IsActiveAndCompatible("Enlarger", TestItem.Photo), "Inactive target reported compatible.");

        IReadOnlyList<InventoryDragTarget<TestItem, TestBounds, TestTarget>> hookTargets =
            resolver.GetCompatibleActiveTargets(TestItem.Hook);
        Require(hookTargets.Count == 1 && hookTargets[0].Id == "Sink",
            "Compatible active targets did not filter by active predicate and item.");

        bool duplicateRejected = false;
        try
        {
            resolver.Register("Door", new TestBounds(30f, 40f), TestTarget.Enlarger, () => true, item => true);
        }
        catch (InvalidOperationException)
        {
            duplicateRejected = true;
        }
        Require(duplicateRejected, "Duplicate stable target id was accepted.");

        sinkActive = false;
        Require(resolver.GetCompatibleActiveTargets(TestItem.Hook).Count == 0, "Active predicate changes were not honored dynamically.");
    }

    private static void TestStableTargetResolutionAndOutsideRefusal()
    {
        InventoryDragTargetResolver<TestItem, TestBounds, TestTarget> resolver = new InventoryDragTargetResolver<TestItem, TestBounds, TestTarget>();
        resolver.Register("First", new TestBounds(0f, 100f), TestTarget.Door, () => true, item => item == TestItem.Key);
        resolver.Register("Second", new TestBounds(0f, 100f), TestTarget.Sink, () => true, item => item == TestItem.Key);

        Require(resolver.TryResolve(TestItem.Key, bounds => Contains(bounds, 50f), out TestTarget target) && target == TestTarget.Door,
            "Overlapping targets did not resolve in stable registration order.");
        Require(!resolver.TryResolve(TestItem.Key, bounds => Contains(bounds, 150f), out _),
            "Outside release resolved a target.");
    }

    private static void TestWrongItemAndInactiveTargetRefusal()
    {
        bool active = true;
        InventoryDragTargetResolver<TestItem, TestBounds, TestTarget> resolver = new InventoryDragTargetResolver<TestItem, TestBounds, TestTarget>();
        resolver.Register("Door", new TestBounds(0f, 100f), TestTarget.Door, () => active, item => item == TestItem.Key);

        Require(resolver.ContainsActiveTarget(bounds => Contains(bounds, 50f)), "Active target containment was not queryable for view refusal messaging.");
        Require(!resolver.TryResolve(TestItem.Hook, bounds => Contains(bounds, 50f), out _),
            "Wrong item resolved solely by geometry.");
        active = false;
        Require(!resolver.ContainsActiveTarget(bounds => Contains(bounds, 50f)), "Inactive target appeared in active containment query.");
        Require(!resolver.TryResolve(TestItem.Key, bounds => Contains(bounds, 50f), out _),
            "Inactive target resolved.");
    }

    private static bool Contains(TestBounds bounds, float x)
    {
        return x >= bounds.XMin && x <= bounds.XMax;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
