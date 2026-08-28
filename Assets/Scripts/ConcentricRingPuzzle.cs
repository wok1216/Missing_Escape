using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class ConcentricRingPuzzle : MonoBehaviour
{
    [Header("퍼즐 중심")]
    [Tooltip("비워두면 이 오브젝트의 위치를 중심으로 사용합니다.")]
    public Transform puzzleCenter;

    [Header("시작 설정")]
    public bool shuffleOnStart;

    [Header("클리어 시 실행")]
    public UnityEvent onPuzzleCleared;

    private PuzzleRing[] rings;
    private PuzzleRing selectedRing;
    private Camera mainCamera;
    private bool isCleared;

    private Vector2 CenterPosition => puzzleCenter != null
        ? puzzleCenter.position
        : transform.position;

    private void Awake()
    {
        mainCamera = Camera.main;
        RefreshRings();

        if (shuffleOnStart)
        {
            foreach (PuzzleRing ring in rings)
                ring.Shuffle();
        }
    }

    private void Update()
    {
        if (isCleared || Pointer.current == null)
            return;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("MainCamera 태그가 지정된 카메라를 찾을 수 없습니다!", this);
                return;
            }
        }

        Vector2 screenPosition = Pointer.current.position.ReadValue();

        if (InventoryManager.Instance != null &&
            InventoryManager.Instance.IsPointerOverInventory(screenPosition))
            return;

        Vector2 worldPosition = mainCamera.ScreenToWorldPoint(screenPosition);

        if (Pointer.current.press.wasPressedThisFrame)
        {
            selectedRing = FindRingAt(worldPosition);
            if (selectedRing != null)
                selectedRing.BeginDrag(CenterPosition, worldPosition);
        }

        if (selectedRing != null && Pointer.current.press.isPressed)
            selectedRing.Drag(CenterPosition, worldPosition);

        if (selectedRing != null && Pointer.current.press.wasReleasedThisFrame)
        {
            selectedRing.EndDragAndSnap();
            selectedRing = null;
            CheckSolution();
        }
    }

    public void RefreshRings()
    {
        rings = GetComponentsInChildren<PuzzleRing>(true);

        // 선택 범위가 겹칠 경우 폭이 좁은 원을 먼저 선택합니다.
        Array.Sort(rings, (first, second) => first.RingWidth.CompareTo(second.RingWidth));
    }

    public void CheckSolution()
    {
        if (isCleared || rings == null || rings.Length == 0)
            return;

        foreach (PuzzleRing ring in rings)
        {
            if (!ring.IsSolved())
                return;
        }

        isCleared = true;
        Debug.Log("원형 글자 퍼즐 클리어!", this);
        onPuzzleCleared?.Invoke();
    }

    public void ResetPuzzle()
    {
        RefreshRings();

        foreach (PuzzleRing ring in rings)
            ring.ResetRing();

        selectedRing = null;
        isCleared = false;
    }

    public void ShufflePuzzle()
    {
        RefreshRings();

        foreach (PuzzleRing ring in rings)
            ring.Shuffle();

        selectedRing = null;
        isCleared = false;
    }

    private PuzzleRing FindRingAt(Vector2 worldPosition)
    {
        foreach (PuzzleRing ring in rings)
        {
            if (ring.isActiveAndEnabled && ring.ContainsPoint(CenterPosition, worldPosition))
                return ring;
        }

        return null;
    }
}
