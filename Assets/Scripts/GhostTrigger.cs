using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class GhostTrigger : MonoBehaviour
{
    [Header("귀신 설정")]
    public GameObject ghostPrefab;
    public Transform ghostSpawnPoint;

    [Header("효과음 설정")]
    public AudioSource audioSource;
    public AudioClip screamSound;

    [Header("등장 애니메이션")]
    [Min(0f)] public float riseHeight = 1.5f;
    [Min(0f)] public float moveDuration = 0.35f;
    [Min(0f)] public float stayDuration = 1f;

    private Collider2D clickableCollider2D;
    private Collider clickableCollider3D;
    private Camera mainCamera;
    private bool isAnimating;

    private void Awake()
    {
        clickableCollider2D = GetComponent<Collider2D>();
        clickableCollider3D = GetComponent<Collider>();
        mainCamera = Camera.main;

        Debug.Log($"GhostTrigger 실행됨: {gameObject.name}", this);

        if (clickableCollider2D == null && clickableCollider3D == null)
            Debug.LogError("클릭하려면 Collider2D 또는 Collider가 필요합니다!", this);
    }

    private void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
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

        Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();
        Vector2 mouseWorldPosition = mainCamera.ScreenToWorldPoint(mouseScreenPosition);

        if (isAnimating || !IsPointerOverThisObject(mouseScreenPosition, mouseWorldPosition))
            return;

        SpawnGhost();
    }

    private bool IsPointerOverThisObject(Vector2 screenPosition, Vector2 worldPosition)
    {
        if (clickableCollider2D != null && clickableCollider2D.OverlapPoint(worldPosition))
            return true;

        if (clickableCollider3D != null)
        {
            Ray ray = mainCamera.ScreenPointToRay(screenPosition);
            return clickableCollider3D.Raycast(ray, out _, Mathf.Infinity);
        }

        return false;
    }

    private void SpawnGhost()
    {
        Debug.Log($"클릭 성공! 오브젝트: {gameObject.name}", this);

        if (ghostPrefab == null)
        {
            Debug.LogError("Ghost Prefab이 연결되지 않았습니다!", this);
            return;
        }

        if (ghostSpawnPoint == null)
        {
            Debug.LogError("Ghost Spawn Point가 연결되지 않았습니다!", this);
            return;
        }

        GameObject createdGhost = Instantiate(
            ghostPrefab,
            ghostSpawnPoint.position,
            ghostSpawnPoint.rotation
        );

        isAnimating = true;
        StartCoroutine(AnimateGhost(createdGhost));

        Debug.Log(
            $"귀신 생성 성공: {createdGhost.name}, 위치: {createdGhost.transform.position}",
            createdGhost
        );

        if (audioSource != null && screamSound != null)
            audioSource.PlayOneShot(screamSound);
    }

    private IEnumerator AnimateGhost(GameObject ghost)
    {
        Vector3 startPosition = ghost.transform.position;
        Vector3 topPosition = startPosition + Vector3.up * riseHeight;

        yield return MoveGhost(ghost.transform, startPosition, topPosition);
        yield return new WaitForSeconds(stayDuration);
        yield return MoveGhost(ghost.transform, topPosition, startPosition);

        Destroy(ghost);
        isAnimating = false;
    }

    private IEnumerator MoveGhost(Transform ghostTransform, Vector3 from, Vector3 to)
    {
        if (moveDuration <= 0f)
        {
            ghostTransform.position = to;
            yield break;
        }

        float elapsedTime = 0f;

        while (elapsedTime < moveDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / moveDuration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            ghostTransform.position = Vector3.Lerp(from, to, smoothProgress);
            yield return null;
        }

        ghostTransform.position = to;
    }
}
