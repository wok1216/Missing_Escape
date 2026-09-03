#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

public static class CyclingLockBatchTest
{
    private enum TestDirection
    {
        Up,
        Right,
        Down,
        Left
    }

    [MenuItem("Tools/Shared/Run Cycling Lock Batch Test")]
    public static void Run()
    {
        int exitCode = 0;
        try
        {
            TestDeterministicCandidateOrderAndCopiedReadOnlyValues();
            TestNextPreviousAndMultiStepWrap();
            TestIndependentPositionsAndWrongArrangementsRemainAdjustable();
            TestExactSolutionUnlocksOnlyOnTransitionAndRetires();
            TestInvalidIndexRefusesWithoutMutation();
            TestMalformedConstructorInputsRejectClearly();
            TestInitiallySolvedLockStartsRetired();
            TestGenericDirectionEnumReuse();
            Debug.Log("[CyclingLockBatchTest] PASS - shared cycling lock mechanics verified.");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            Debug.LogException(exception);
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(exitCode);
    }

    private static void TestDeterministicCandidateOrderAndCopiedReadOnlyValues()
    {
        char[] candidates = { 'A', 'B', 'C' };
        char[] initial = { 'A', 'B' };
        char[] solution = { 'C', 'C' };
        CyclingLock<char> lockState = new CyclingLock<char>(candidates, initial, solution);

        candidates[1] = 'Z';
        initial[0] = 'Z';
        solution[0] = 'Z';

        Require(lockState.Candidates.Count == 3, "Candidate count changed after caller mutation.");
        Require(lockState.Candidates[0] == 'A' && lockState.Candidates[1] == 'B' && lockState.Candidates[2] == 'C',
            "Candidate order was not stable or copied.");
        Require(lockState.Values[0] == 'A' && lockState.Values[1] == 'B', "Initial values were not copied.");

        bool valuesAreReadOnly = !(lockState.Values is System.Collections.Generic.IList<char> mutableValues) || mutableValues.IsReadOnly;
        bool candidatesAreReadOnly = !(lockState.Candidates is System.Collections.Generic.IList<char> mutableCandidates) || mutableCandidates.IsReadOnly;
        Require(valuesAreReadOnly && candidatesAreReadOnly, "Exposed lists should be read-only to callers.");
    }

    private static void TestNextPreviousAndMultiStepWrap()
    {
        CyclingLock<char> lockState = new CyclingLock<char>(new[] { 'A', 'B', 'C', 'D' }, new[] { 'A' }, new[] { 'D' });

        CyclingLockStepResult step = lockState.Cycle(0, 1);
        Require(step.Status == CyclingLockStepStatus.Changed && lockState.Values[0] == 'B', "Next step did not advance one candidate.");

        step = lockState.Cycle(0, -1);
        Require(step.Status == CyclingLockStepStatus.Changed && lockState.Values[0] == 'A', "Previous step did not move back one candidate.");

        step = lockState.Cycle(0, -2);
        Require(step.Status == CyclingLockStepStatus.Changed && lockState.Values[0] == 'C', "Negative multi-step wrap failed.");

        step = lockState.Cycle(0, 6);
        Require(step.Status == CyclingLockStepStatus.Changed && lockState.Values[0] == 'A', "Positive multi-step wrap failed.");

        CyclingLock<char> extremeDeltaLock = new CyclingLock<char>(
            new[] { 'A', 'B', 'C' }, new[] { 'C' }, new[] { 'B' });
        step = extremeDeltaLock.Cycle(0, int.MaxValue);
        Require(step.Status == CyclingLockStepStatus.Changed && extremeDeltaLock.Values[0] == 'A',
            "Extreme positive delta overflowed before mathematical wrap.");
    }

    private static void TestIndependentPositionsAndWrongArrangementsRemainAdjustable()
    {
        CyclingLock<char> lockState = new CyclingLock<char>(new[] { 'A', 'B', 'C' }, new[] { 'A', 'A', 'A' }, new[] { 'B', 'C', 'B' });

        CyclingLockStepResult step = lockState.Cycle(1, 2);
        Require(step.Status == CyclingLockStepStatus.Changed, "Wrong non-solution arrangement should remain adjustable.");
        Require(lockState.Values[0] == 'A' && lockState.Values[1] == 'C' && lockState.Values[2] == 'A',
            "Cycling one position mutated another position.");
        Require(!lockState.IsSolved && !lockState.IsRetired, "Wrong arrangement should not solve or retire.");

        step = lockState.Cycle(2, 1);
        Require(step.Status == CyclingLockStepStatus.Changed && lockState.Values[2] == 'B', "Independent third position did not adjust.");
        Require(!lockState.IsSolved && !lockState.IsRetired, "Partial solution should remain adjustable.");
    }

    private static void TestExactSolutionUnlocksOnlyOnTransitionAndRetires()
    {
        CyclingLock<char> lockState = new CyclingLock<char>(new[] { 'A', 'B', 'C' }, new[] { 'A', 'B' }, new[] { 'C', 'B' });

        CyclingLockStepResult step = lockState.Cycle(0, 2);
        Require(step.Status == CyclingLockStepStatus.UnlockedNow, "Exact solution should report UnlockedNow on the solving transition.");
        Require(step.UnlockedNow && step.IsSolved && step.IsRetired, "Solving result did not carry solved/retired flags.");
        Require(lockState.IsSolved && lockState.IsRetired, "Solved lock did not auto-retire.");
        Require(lockState.Values[0] == 'C' && lockState.Values[1] == 'B', "Solved values are incorrect.");

        step = lockState.Cycle(0, 1);
        Require(step.Status == CyclingLockStepStatus.Retired && !step.UnlockedNow, "Retired lock should not report a second unlock transition.");
        Require(lockState.Values[0] == 'C' && lockState.Values[1] == 'B', "Retired cycle mutated values.");
    }

    private static void TestInvalidIndexRefusesWithoutMutation()
    {
        CyclingLock<char> lockState = new CyclingLock<char>(new[] { 'A', 'B' }, new[] { 'A', 'B' }, new[] { 'B', 'B' });

        CyclingLockStepResult negative = lockState.Cycle(-1, 1);
        CyclingLockStepResult tooLarge = lockState.Cycle(2, 1);
        Require(negative.Status == CyclingLockStepStatus.InvalidIndex && tooLarge.Status == CyclingLockStepStatus.InvalidIndex,
            "Invalid index should be refused by typed status.");
        Require(lockState.Values[0] == 'A' && lockState.Values[1] == 'B' && !lockState.IsSolved && !lockState.IsRetired,
            "Invalid index mutated lock state.");
    }

    private static void TestMalformedConstructorInputsRejectClearly()
    {
        RequireThrows<ArgumentNullException>(() => new CyclingLock<char>(null, new[] { 'A' }, new[] { 'A' }), "Null candidates should reject.");
        RequireThrows<ArgumentException>(() => new CyclingLock<char>(new char[0], new[] { 'A' }, new[] { 'A' }), "Empty candidates should reject.");
        RequireThrows<ArgumentException>(() => new CyclingLock<char>(new[] { 'A', 'A' }, new[] { 'A' }, new[] { 'A' }), "Duplicate candidates should reject.");
        RequireThrows<ArgumentNullException>(() => new CyclingLock<char>(new[] { 'A' }, null, new[] { 'A' }), "Null initial values should reject.");
        RequireThrows<ArgumentNullException>(() => new CyclingLock<char>(new[] { 'A' }, new[] { 'A' }, null), "Null solution values should reject.");
        RequireThrows<ArgumentException>(() => new CyclingLock<char>(new[] { 'A' }, new char[0], new char[0]), "Empty values should reject.");
        RequireThrows<ArgumentException>(() => new CyclingLock<char>(new[] { 'A' }, new[] { 'A' }, new[] { 'A', 'A' }), "Mismatched lengths should reject.");
        RequireThrows<ArgumentException>(() => new CyclingLock<char>(new[] { 'A' }, new[] { 'B' }, new[] { 'A' }), "Initial value absent from candidates should reject.");
        RequireThrows<ArgumentException>(() => new CyclingLock<char>(new[] { 'A' }, new[] { 'A' }, new[] { 'B' }), "Solution value absent from candidates should reject.");
        RequireThrows<ArgumentException>(() => new CyclingLock<string>(new[] { "A", null }, new[] { "A" }, new[] { "A" }), "Null reference candidate entry should reject clearly.");
        RequireThrows<ArgumentException>(() => new CyclingLock<int?>(new int?[] { 1, null }, new int?[] { 1 }, new int?[] { 1 }), "Null nullable candidate entry should reject clearly.");
    }

    private static void TestInitiallySolvedLockStartsRetired()
    {
        CyclingLock<char> lockState = new CyclingLock<char>(new[] { 'A', 'B' }, new[] { 'B', 'A' }, new[] { 'B', 'A' });

        Require(lockState.IsSolved && lockState.IsRetired, "Initially solved lock should start solved and retired.");
        CyclingLockStepResult step = lockState.Cycle(0, 1);
        Require(step.Status == CyclingLockStepStatus.Retired && lockState.Values[0] == 'B' && lockState.Values[1] == 'A',
            "Initially retired lock should refuse cycling without mutation.");
    }

    private static void TestGenericDirectionEnumReuse()
    {
        CyclingLock<TestDirection> lockState = new CyclingLock<TestDirection>(
            new[] { TestDirection.Up, TestDirection.Right, TestDirection.Down, TestDirection.Left },
            new[] { TestDirection.Up, TestDirection.Up },
            new[] { TestDirection.Left, TestDirection.Down });

        CyclingLockStepResult first = lockState.Cycle(0, -1);
        CyclingLockStepResult second = lockState.Cycle(1, 2);
        Require(first.Status == CyclingLockStepStatus.Changed, "Direction enum previous wrap failed.");
        Require(second.Status == CyclingLockStepStatus.UnlockedNow, "Direction enum exact solution did not unlock.");
        Require(lockState.Values[0] == TestDirection.Left && lockState.Values[1] == TestDirection.Down,
            "Direction enum values were not cycled correctly.");
        Require(lockState.IsSolved && lockState.IsRetired, "Direction enum lock did not retire on solve.");
    }

    private static void RequireThrows<TException>(Action action, string message) where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif
