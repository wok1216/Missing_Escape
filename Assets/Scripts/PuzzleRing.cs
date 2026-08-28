using UnityEngine;

public class PuzzleRing : MonoBehaviour
{
    [Header("글자 배치")]
    [Tooltip("이 원에 같은 간격으로 배치된 글자 수입니다.")]
    [Min(1)] public int letterCount = 8;

    [Tooltip("첫 번째 스냅 위치의 회전각입니다.")]
    public float snapOffsetAngle;

    [Tooltip("정답 글자가 3시 방향에 왔을 때 이 오브젝트의 Z 회전값입니다.")]
    public float correctAngle;

    [Header("선택 범위 (월드 좌표 기준)")]
    [Tooltip("이 원을 잡을 수 있는 안쪽 반지름입니다.")]
    [Min(0f)] public float innerRadius;

    [Tooltip("이 원을 잡을 수 있는 바깥쪽 반지름입니다.")]
    [Min(0.01f)] public float outerRadius = 1f;

    [Header("정답 판정")]
    [Min(0.1f)] public float angleTolerance = 1f;

    private float previousPointerAngle;
    private float initialAngle;

    public float RingWidth => outerRadius - innerRadius;

    private float StepAngle => 360f / Mathf.Max(1, letterCount);

    private void Awake()
    {
        initialAngle = NormalizeAngle(transform.localEulerAngles.z);
    }

    public bool ContainsPoint(Vector2 puzzleCenter, Vector2 worldPoint)
    {
        float distance = Vector2.Distance(puzzleCenter, worldPoint);
        return distance >= innerRadius && distance <= outerRadius;
    }

    public void BeginDrag(Vector2 puzzleCenter, Vector2 worldPoint)
    {
        previousPointerAngle = PointerAngle(puzzleCenter, worldPoint);
    }

    public void Drag(Vector2 puzzleCenter, Vector2 worldPoint)
    {
        float currentPointerAngle = PointerAngle(puzzleCenter, worldPoint);
        float deltaAngle = Mathf.DeltaAngle(previousPointerAngle, currentPointerAngle);
        float nextAngle = transform.localEulerAngles.z + deltaAngle;

        transform.localRotation = Quaternion.Euler(0f, 0f, nextAngle);
        previousPointerAngle = currentPointerAngle;
    }

    public void EndDragAndSnap()
    {
        float currentAngle = NormalizeAngle(transform.localEulerAngles.z);
        float offsetFromFirstStep = Mathf.DeltaAngle(snapOffsetAngle, currentAngle);
        int nearestStep = Mathf.RoundToInt(offsetFromFirstStep / StepAngle);
        float snappedAngle = snapOffsetAngle + nearestStep * StepAngle;

        SetAngle(snappedAngle);
    }

    public bool IsSolved()
    {
        return Mathf.Abs(Mathf.DeltaAngle(transform.localEulerAngles.z, correctAngle))
               <= angleTolerance;
    }

    public void ResetRing()
    {
        SetAngle(initialAngle);
    }

    public void SetToCorrectAngle()
    {
        SetAngle(correctAngle);
    }

    public void Shuffle()
    {
        int randomStep = Random.Range(0, Mathf.Max(1, letterCount));
        SetAngle(snapOffsetAngle + randomStep * StepAngle);

        if (letterCount > 1 && IsSolved())
            SetAngle(snapOffsetAngle + ((randomStep + 1) % letterCount) * StepAngle);
    }

    private void SetAngle(float angle)
    {
        transform.localRotation = Quaternion.Euler(0f, 0f, NormalizeAngle(angle));
    }

    private static float PointerAngle(Vector2 center, Vector2 point)
    {
        Vector2 direction = point - center;
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    private static float NormalizeAngle(float angle)
    {
        angle %= 360f;
        return angle < 0f ? angle + 360f : angle;
    }

    private void OnValidate()
    {
        letterCount = Mathf.Max(1, letterCount);
        innerRadius = Mathf.Max(0f, innerRadius);
        outerRadius = Mathf.Max(innerRadius + 0.01f, outerRadius);
        angleTolerance = Mathf.Max(0.1f, angleTolerance);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.95f, 0.7f, 0.15f, 0.9f);
        DrawWireCircle(transform.position, innerRadius);
        DrawWireCircle(transform.position, outerRadius);
    }

    private static void DrawWireCircle(Vector3 center, float radius)
    {
        if (radius <= 0f)
            return;

        const int segmentCount = 64;
        Vector3 previousPoint = center + Vector3.right * radius;

        for (int i = 1; i <= segmentCount; i++)
        {
            float angle = i * Mathf.PI * 2f / segmentCount;
            Vector3 nextPoint = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Gizmos.DrawLine(previousPoint, nextPoint);
            previousPoint = nextPoint;
        }
    }
}
