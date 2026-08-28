using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public class NewspaperPuzzle : MonoBehaviour
{
    [Header("신문 오브젝트 연결")]
    [Tooltip("Hierarchy의 Torn newspaper를 연결하세요.")]
    public GameObject tornNewspaper;

    [Tooltip("Hierarchy의 Whole newspaper를 연결하세요.")]
    public GameObject wholeNewspaper;

    [Header("결합 설정")]
    [Tooltip("Collider가 겹치지 않아도 이 거리 이내면 결합합니다.")]
    [Min(0f)] public float snapDistance = 0.5f;

    private Camera mainCamera;
    private Collider2D pieceCollider;
    private Collider2D newspaperCollider;
    private bool isDragging;
    private bool isComplete;
    private Vector3 dragOffset;
    private float pieceZ;

    private void Awake()
    {
        // 인벤토리 습득 방식을 사용하면 기존 월드 드래그 퍼즐은 실행하지 않습니다.
        if (GetComponent<InventoryCollectible>() != null)
        {
            enabled = false;
            return;
        }

        mainCamera = Camera.main;
        pieceCollider = GetComponent<Collider2D>();
        pieceZ = transform.position.z;

        if (pieceCollider == null)
        {
            Debug.LogError("Torn piece에 Collider2D가 필요합니다!", this);
            enabled = false;
            return;
        }

        if (tornNewspaper != null)
            newspaperCollider = tornNewspaper.GetComponent<Collider2D>();

        // 완성된 신문은 퍼즐을 맞추기 전까지 숨깁니다.
        if (wholeNewspaper != null)
            wholeNewspaper.SetActive(false);
    }

    private void Update()
    {
        if (isComplete || Pointer.current == null)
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

        Vector2 pointerScreenPosition = Pointer.current.position.ReadValue();
        Vector3 pointerWorldPosition = mainCamera.ScreenToWorldPoint(pointerScreenPosition);
        pointerWorldPosition.z = pieceZ;

        if (Pointer.current.press.wasPressedThisFrame &&
            pieceCollider.OverlapPoint(pointerWorldPosition))
        {
            isDragging = true;
            dragOffset = transform.position - pointerWorldPosition;
        }

        if (isDragging && Pointer.current.press.isPressed)
            transform.position = pointerWorldPosition + dragOffset;

        if (isDragging && Pointer.current.press.wasReleasedThisFrame)
        {
            isDragging = false;
            TryCompletePuzzle();
        }
    }

    private void TryCompletePuzzle()
    {
        if (tornNewspaper == null)
        {
            Debug.LogError("Torn Newspaper가 연결되지 않았습니다!", this);
            return;
        }

        if (wholeNewspaper == null)
        {
            Debug.LogError("Whole Newspaper가 연결되지 않았습니다!", this);
            return;
        }

        bool collidersOverlap = newspaperCollider != null &&
                                pieceCollider.bounds.Intersects(newspaperCollider.bounds);

        float distance = Vector2.Distance(transform.position, tornNewspaper.transform.position);

        if (!collidersOverlap && distance > snapDistance)
        {
            Debug.Log($"아직 신문 조각이 맞는 위치에 닿지 않았습니다. 거리: {distance:F2}", this);
            return;
        }

        isComplete = true;

        wholeNewspaper.SetActive(true);
        tornNewspaper.SetActive(false);
        gameObject.SetActive(false);

        Debug.Log("신문 완성!", wholeNewspaper);
    }
}
