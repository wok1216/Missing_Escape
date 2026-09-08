using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public sealed class CyclingLock<TCandidate>
{
    private readonly List<TCandidate> candidates;
    private readonly ReadOnlyCollection<TCandidate> readOnlyCandidates;
    private readonly TCandidate[] values;
    private readonly TCandidate[] initialValues;
    private readonly ReadOnlyCollection<TCandidate> readOnlyValues;
    private readonly TCandidate[] solution;
    private readonly EqualityComparer<TCandidate> comparer = EqualityComparer<TCandidate>.Default;

    public CyclingLock(IEnumerable<TCandidate> candidates, IEnumerable<TCandidate> initialValues, IEnumerable<TCandidate> solutionValues)
    {
        this.candidates = CopyRequired(candidates, nameof(candidates));
        if (this.candidates.Count == 0)
            throw new ArgumentException("Cycling lock candidates must not be empty.", nameof(candidates));
        ValidateCandidates(this.candidates);

        List<TCandidate> initialList = CopyRequired(initialValues, nameof(initialValues));
        List<TCandidate> solutionList = CopyRequired(solutionValues, nameof(solutionValues));
        if (initialList.Count == 0)
            throw new ArgumentException("Cycling lock initial values must not be empty.", nameof(initialValues));
        if (solutionList.Count == 0)
            throw new ArgumentException("Cycling lock solution values must not be empty.", nameof(solutionValues));
        if (initialList.Count != solutionList.Count)
            throw new ArgumentException("Cycling lock initial and solution values must have the same length.", nameof(solutionValues));

        ValidateValuesPresent(initialList, nameof(initialValues));
        ValidateValuesPresent(solutionList, nameof(solutionValues));

        this.initialValues = initialList.ToArray();
        values = initialList.ToArray();
        solution = solutionList.ToArray();
        readOnlyCandidates = new ReadOnlyCollection<TCandidate>(this.candidates);
        readOnlyValues = new ReadOnlyCollection<TCandidate>(values);

        IsSolved = ValuesMatchSolution();
        IsRetired = IsSolved;
    }

    public IReadOnlyList<TCandidate> Candidates => readOnlyCandidates;
    public IReadOnlyList<TCandidate> Values => readOnlyValues;
    public bool IsSolved { get; private set; }
    public bool IsRetired { get; private set; }

    public CyclingLockStepResult Cycle(int positionIndex, int delta)
    {
        if (positionIndex < 0 || positionIndex >= values.Length)
            return CyclingLockStepResult.CreateInvalidIndex(positionIndex, IsSolved, IsRetired);

        if (IsRetired)
            return CyclingLockStepResult.CreateRetired(positionIndex, IsSolved, IsRetired);

        if (delta == 0)
            return CyclingLockStepResult.CreateNoChange(positionIndex, IsSolved, IsRetired);

        TCandidate previousValue = values[positionIndex];
        int candidateIndex = IndexOfCandidate(previousValue);
        int boundedDelta = delta % candidates.Count;
        int nextIndex = Wrap(candidateIndex + boundedDelta, candidates.Count);
        TCandidate nextValue = candidates[nextIndex];
        if (comparer.Equals(previousValue, nextValue))
            return CyclingLockStepResult.CreateNoChange(positionIndex, IsSolved, IsRetired);

        values[positionIndex] = nextValue;
        bool wasSolved = IsSolved;
        IsSolved = ValuesMatchSolution();
        if (IsSolved)
            IsRetired = true;

        return IsSolved && !wasSolved
            ? CyclingLockStepResult.CreateUnlockedNow(positionIndex, IsSolved, IsRetired)
            : CyclingLockStepResult.CreateChanged(positionIndex, IsSolved, IsRetired);
    }

    public void RestoreSolvedState(bool solved)
    {
        Array.Copy(solved ? solution : initialValues, values, values.Length);
        IsSolved = solved;
        IsRetired = solved;
    }

    private static List<TCandidate> CopyRequired(IEnumerable<TCandidate> source, string parameterName)
    {
        if (source == null)
            throw new ArgumentNullException(parameterName);
        return new List<TCandidate>(source);
    }

    private void ValidateCandidates(IReadOnlyList<TCandidate> candidateValues)
    {
        for (int i = 0; i < candidateValues.Count; i++)
        {
            if (IsNull(candidateValues[i]))
                throw new ArgumentException("Cycling lock candidates must not contain null values.", nameof(candidates));

            for (int j = i + 1; j < candidateValues.Count; j++)
                if (comparer.Equals(candidateValues[i], candidateValues[j]))
                    throw new ArgumentException("Cycling lock candidates must not contain duplicate values.", nameof(candidates));
        }
    }

    private void ValidateValuesPresent(IReadOnlyList<TCandidate> checkedValues, string parameterName)
    {
        for (int i = 0; i < checkedValues.Count; i++)
        {
            if (IsNull(checkedValues[i]) || IndexOfCandidate(checkedValues[i]) < 0)
                throw new ArgumentException("Cycling lock values must all be present in the candidate pool.", parameterName);
        }
    }

    private int IndexOfCandidate(TCandidate value)
    {
        for (int i = 0; i < candidates.Count; i++)
            if (comparer.Equals(candidates[i], value))
                return i;
        return -1;
    }

    private bool ValuesMatchSolution()
    {
        for (int i = 0; i < values.Length; i++)
            if (!comparer.Equals(values[i], solution[i]))
                return false;
        return true;
    }

    private static int Wrap(int value, int length)
    {
        int wrapped = value % length;
        return wrapped < 0 ? wrapped + length : wrapped;
    }

    private static bool IsNull(TCandidate value)
    {
        return object.ReferenceEquals(value, null);
    }
}

public enum CyclingLockStepStatus
{
    Changed,
    UnlockedNow,
    Retired,
    InvalidIndex,
    NoChange
}

public readonly struct CyclingLockStepResult
{
    private CyclingLockStepResult(
        CyclingLockStepStatus status,
        int positionIndex,
        bool isSolved,
        bool isRetired)
    {
        Status = status;
        PositionIndex = positionIndex;
        IsSolved = isSolved;
        IsRetired = isRetired;
    }

    public CyclingLockStepStatus Status { get; }
    public int PositionIndex { get; }
    public bool IsSolved { get; }
    public bool IsRetired { get; }
    public bool IsChanged => Status == CyclingLockStepStatus.Changed || Status == CyclingLockStepStatus.UnlockedNow;
    public bool UnlockedNow => Status == CyclingLockStepStatus.UnlockedNow;

    public static CyclingLockStepResult CreateChanged(int positionIndex, bool isSolved, bool isRetired)
    {
        return new CyclingLockStepResult(CyclingLockStepStatus.Changed, positionIndex, isSolved, isRetired);
    }

    public static CyclingLockStepResult CreateUnlockedNow(int positionIndex, bool isSolved, bool isRetired)
    {
        return new CyclingLockStepResult(CyclingLockStepStatus.UnlockedNow, positionIndex, isSolved, isRetired);
    }

    public static CyclingLockStepResult CreateRetired(int positionIndex, bool isSolved, bool isRetired)
    {
        return new CyclingLockStepResult(CyclingLockStepStatus.Retired, positionIndex, isSolved, isRetired);
    }

    public static CyclingLockStepResult CreateInvalidIndex(int positionIndex, bool isSolved, bool isRetired)
    {
        return new CyclingLockStepResult(CyclingLockStepStatus.InvalidIndex, positionIndex, isSolved, isRetired);
    }

    public static CyclingLockStepResult CreateNoChange(int positionIndex, bool isSolved, bool isRetired)
    {
        return new CyclingLockStepResult(CyclingLockStepStatus.NoChange, positionIndex, isSolved, isRetired);
    }
}
