using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public class InventoryCollectible : MonoBehaviour
{
    [Header("인벤토리 아이템 설정")]
    public InventoryItemType itemType;

    [Header("더블클릭 설정")]
    [Min(0.1f)] public float doubleClickInterval = 0.35f;

    private Camera mainCamera;
    private Collider2D itemCollider;
    private SpriteRenderer itemRenderer;
    private InventoryManager inventoryManager;
    private float lastClickTime = -10f;

    private void Awake()
    {
        mainCamera = Camera.main;
        itemCollider = GetComponent<Collider2D>();
        itemRenderer = GetComponent<SpriteRenderer>();
        inventoryManager = InventoryManager.GetOrCreate();

        if (itemRenderer == null)
        {
            Debug.LogError("인벤토리 아이템에는 SpriteRenderer가 필요합니다!", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame)
            return;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
                return;
        }

        Vector2 screenPosition = Pointer.current.position.ReadValue();

        if (inventoryManager.IsPointerOverInventory(screenPosition))
            return;

        Vector2 worldPosition = mainCamera.ScreenToWorldPoint(screenPosition);

        if (!itemCollider.OverlapPoint(worldPosition))
            return;

        float currentTime = Time.unscaledTime;

        if (currentTime - lastClickTime <= doubleClickInterval)
        {
            lastClickTime = -10f;

            if (inventoryManager.AddItem(itemType, itemRenderer.sprite))
                gameObject.SetActive(false);

            return;
        }

        lastClickTime = currentTime;
        Debug.Log($"{gameObject.name}: 한 번 더 클릭하면 인벤토리에 들어갑니다.", this);
    }
}
