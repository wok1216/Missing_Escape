using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum InventoryItemType
{
    TornNewspaper,
    TornPiece,
    WholeNewspaper,
    Phone,
    USB,
    Newspaper,
    PhotoFragment
}

public class InventoryManager : MonoBehaviour
{
    private class InventoryEntry
    {
        public InventoryItemType type;
        public Sprite sprite;
    }

    public static InventoryManager Instance { get; private set; }

    public event Action<InventoryItemType> ItemAdded;
    public event Action<InventoryItemType> ItemCombined;
    public event Action<InventoryItemType> ItemUsed;

    [Header("완성 신문 설정 (비워두면 이름으로 자동 탐색)")]
    public SpriteRenderer wholeNewspaperRenderer;

    private const int Columns = 7;
    private const int Rows = 9;
    private const int SlotCount = Columns * Rows;

    private readonly List<InventoryEntry> items = new List<InventoryEntry>();
    private readonly List<Image> slotBackgrounds = new List<Image>();
    private readonly List<Image> slotIcons = new List<Image>();
    private readonly List<Text> slotLabels = new List<Text>();

    private int selectedIndex = -1;
    private Sprite wholeNewspaperSprite;
    private RectTransform inventoryButtonRect;
    private GameObject inventoryPanel;
    private Font inventoryFont;

    public bool IsOpen => inventoryPanel != null && inventoryPanel.activeSelf;
    public int ItemCount => items.Count;

    public static InventoryManager GetOrCreate()
    {
        if (Instance != null)
            return Instance;

        InventoryManager existingManager = FindFirstObjectByType<InventoryManager>();
        if (existingManager != null)
            return existingManager;

        GameObject managerObject = new GameObject("InventoryManager");
        return managerObject.AddComponent<InventoryManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        inventoryFont = CreateRuntimeFont();
        FindAndHideWholeNewspaper();
        CreateInventoryUI();
        RefreshUI();
    }

    private void Update()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();

        if (inventoryButtonRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(inventoryButtonRect, pointerPosition))
        {
            SetInventoryOpen(!IsOpen);
            return;
        }

        if (!IsOpen)
            return;

        for (int i = 0; i < slotBackgrounds.Count; i++)
        {
            RectTransform slotRect = slotBackgrounds[i].rectTransform;

            if (RectTransformUtility.RectangleContainsScreenPoint(slotRect, pointerPosition))
            {
                SelectSlot(i);
                return;
            }
        }
    }

    public bool IsPointerOverInventory(Vector2 screenPosition)
    {
        if (inventoryButtonRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(inventoryButtonRect, screenPosition))
            return true;

        if (!IsOpen || inventoryPanel == null)
            return false;

        RectTransform panelRect = inventoryPanel.GetComponent<RectTransform>();
        return RectTransformUtility.RectangleContainsScreenPoint(panelRect, screenPosition);
    }

    public bool AddItem(InventoryItemType type, Sprite sprite)
    {
        if (items.Count >= SlotCount)
        {
            Debug.LogWarning("인벤토리가 가득 찼습니다!", this);
            return false;
        }

        items.Add(new InventoryEntry
        {
            type = type,
            sprite = sprite
        });

        selectedIndex = -1;
        RefreshUI();
        Debug.Log($"인벤토리에 추가: {type}", this);
        ItemAdded?.Invoke(type);
        return true;
    }

    public bool HasItem(InventoryItemType type)
    {
        return items.Exists(entry => entry.type == type);
    }

    private void SelectSlot(int index)
    {
        if (index < 0 || index >= items.Count)
            return;

        if (selectedIndex < 0)
        {
            selectedIndex = index;
            RefreshUI();
            return;
        }

        if (selectedIndex == index)
        {
            InventoryItemType selectedType = items[index].type;
            selectedIndex = -1;
            RefreshUI();

            ItemUsed?.Invoke(selectedType);

            return;
        }

        InventoryItemType firstType = items[selectedIndex].type;
        InventoryItemType secondType = items[index].type;

        if (CanCombineNewspaper(firstType, secondType))
        {
            CombineNewspaper(selectedIndex, index);
            return;
        }

        selectedIndex = index;
        RefreshUI();
    }

    private static bool CanCombineNewspaper(InventoryItemType first, InventoryItemType second)
    {
        return (first == InventoryItemType.TornNewspaper && second == InventoryItemType.TornPiece) ||
               (first == InventoryItemType.TornPiece && second == InventoryItemType.TornNewspaper);
    }

    private void CombineNewspaper(int firstIndex, int secondIndex)
    {
        if (wholeNewspaperSprite == null)
            FindAndHideWholeNewspaper();

        if (wholeNewspaperSprite == null)
        {
            Debug.LogError("Whole_newspaper의 Sprite를 찾을 수 없습니다!", this);
            return;
        }

        int higherIndex = Mathf.Max(firstIndex, secondIndex);
        int lowerIndex = Mathf.Min(firstIndex, secondIndex);

        items.RemoveAt(higherIndex);
        items.RemoveAt(lowerIndex);
        items.Add(new InventoryEntry
        {
            type = InventoryItemType.WholeNewspaper,
            sprite = wholeNewspaperSprite
        });

        selectedIndex = -1;
        RefreshUI();
        Debug.Log("인벤토리에서 신문을 완성했습니다!", this);
        ItemCombined?.Invoke(InventoryItemType.WholeNewspaper);
    }

    private void FindAndHideWholeNewspaper()
    {
        if (wholeNewspaperRenderer == null)
        {
            GameObject wholeNewspaper = GameObject.Find("Whole_newspaper");
            if (wholeNewspaper != null)
                wholeNewspaperRenderer = wholeNewspaper.GetComponent<SpriteRenderer>();
        }

        if (wholeNewspaperRenderer == null)
            return;

        wholeNewspaperSprite = wholeNewspaperRenderer.sprite;
        wholeNewspaperRenderer.gameObject.SetActive(false);
    }

    private void CreateInventoryUI()
    {
        GameObject canvasObject = new GameObject("InventoryCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1080f, 1920f);
        canvasScaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        inventoryPanel = new GameObject("InventoryWindow");
        inventoryPanel.transform.SetParent(canvasObject.transform, false);

        RectTransform panelRect = inventoryPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(690f, 980f);

        Image panelImage = inventoryPanel.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.035f, 0.045f, 0.96f);

        GameObject gridObject = new GameObject("SlotGrid");
        gridObject.transform.SetParent(panelRect, false);

        RectTransform gridRect = gridObject.AddComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.5f, 0.5f);
        gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.pivot = new Vector2(0.5f, 0.5f);
        gridRect.anchoredPosition = new Vector2(0f, -8f);
        gridRect.sizeDelta = new Vector2(626f, 814f);

        GridLayoutGroup gridLayout = gridObject.AddComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(80f, 80f);
        gridLayout.spacing = new Vector2(11f, 11f);
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = Columns;
        gridLayout.childAlignment = TextAnchor.MiddleCenter;

        for (int i = 0; i < SlotCount; i++)
            CreateSlot(gridRect, i);

        CreateInventoryButton(canvasObject.transform);
        inventoryPanel.SetActive(false);
    }

    private void CreateSlot(RectTransform gridRect, int index)
    {
        GameObject slotObject = new GameObject($"Slot {index + 1}");
        slotObject.transform.SetParent(gridRect, false);

        RectTransform slotRect = slotObject.AddComponent<RectTransform>();
        slotRect.sizeDelta = new Vector2(80f, 80f);

        Image slotBackground = slotObject.AddComponent<Image>();
        slotBackground.color = NormalSlotColor();
        slotBackgrounds.Add(slotBackground);

        GameObject iconObject = new GameObject("Icon");
        iconObject.transform.SetParent(slotObject.transform, false);

        RectTransform iconRect = iconObject.AddComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(7f, 7f);
        iconRect.offsetMax = new Vector2(-7f, -7f);

        Image iconImage = iconObject.AddComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.enabled = false;
        slotIcons.Add(iconImage);

        GameObject labelObject = new GameObject("ItemLabel");
        labelObject.transform.SetParent(slotObject.transform, false);
        RectTransform labelRect = labelObject.AddComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(4f, 4f);
        labelRect.offsetMax = new Vector2(-4f, -4f);

        Text label = labelObject.AddComponent<Text>();
        label.font = inventoryFont;
        label.fontSize = 11;
        label.alignment = TextAnchor.LowerCenter;
        label.color = Color.white;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.raycastTarget = false;
        label.enabled = false;
        slotLabels.Add(label);
    }

    private void CreateInventoryButton(Transform canvasTransform)
    {
        GameObject buttonObject = new GameObject("InventoryButton");
        buttonObject.transform.SetParent(canvasTransform, false);

        inventoryButtonRect = buttonObject.AddComponent<RectTransform>();
        inventoryButtonRect.anchorMin = new Vector2(1f, 1f);
        inventoryButtonRect.anchorMax = new Vector2(1f, 1f);
        inventoryButtonRect.pivot = new Vector2(1f, 1f);
        inventoryButtonRect.anchoredPosition = new Vector2(-34f, -34f);
        inventoryButtonRect.sizeDelta = new Vector2(104f, 104f);

        Image buttonBackground = buttonObject.AddComponent<Image>();
        buttonBackground.color = new Color(0.12f, 0.12f, 0.15f, 0.96f);

        // 별도 이미지 에셋 없이 가방 모양 아이콘을 만듭니다.
        CreateIconPart(buttonObject.transform, "BagBody", new Vector2(58f, 50f),
            new Vector2(0f, -8f), new Color(0.87f, 0.68f, 0.2f, 1f));
        CreateIconPart(buttonObject.transform, "BagHandle", new Vector2(30f, 15f),
            new Vector2(0f, 24f), new Color(0.87f, 0.68f, 0.2f, 1f));
        CreateIconPart(buttonObject.transform, "BagStripe", new Vector2(58f, 8f),
            new Vector2(0f, -2f), new Color(0.98f, 0.9f, 0.56f, 1f));

        buttonObject.transform.SetAsLastSibling();
    }

    private static void CreateIconPart(
        Transform parent,
        string objectName,
        Vector2 size,
        Vector2 position,
        Color color)
    {
        GameObject partObject = new GameObject(objectName);
        partObject.transform.SetParent(parent, false);

        RectTransform partRect = partObject.AddComponent<RectTransform>();
        partRect.anchorMin = new Vector2(0.5f, 0.5f);
        partRect.anchorMax = new Vector2(0.5f, 0.5f);
        partRect.pivot = new Vector2(0.5f, 0.5f);
        partRect.anchoredPosition = position;
        partRect.sizeDelta = size;

        Image partImage = partObject.AddComponent<Image>();
        partImage.color = color;
        partImage.raycastTarget = false;
    }

    private void SetInventoryOpen(bool shouldOpen)
    {
        if (inventoryPanel == null)
            return;

        inventoryPanel.SetActive(shouldOpen);

        if (!shouldOpen)
        {
            selectedIndex = -1;
            RefreshUI();
        }
    }

    private void RefreshUI()
    {
        for (int i = 0; i < SlotCount; i++)
        {
            bool hasItem = i < items.Count;
            slotIcons[i].enabled = hasItem;
            slotIcons[i].sprite = hasItem ? items[i].sprite : null;
            slotLabels[i].enabled = hasItem;
            slotLabels[i].text = hasItem ? GetItemLabel(items[i].type) : string.Empty;
            slotLabels[i].fontSize = hasItem && items[i].sprite == null ? 15 : 11;
            slotLabels[i].alignment = hasItem && items[i].sprite == null
                ? TextAnchor.MiddleCenter
                : TextAnchor.LowerCenter;
            slotBackgrounds[i].color = i == selectedIndex ? SelectedSlotColor() : NormalSlotColor();
        }
    }

    private static string GetItemLabel(InventoryItemType type)
    {
        switch (type)
        {
            case InventoryItemType.Phone: return "휴대폰";
            case InventoryItemType.USB: return "USB";
            case InventoryItemType.Newspaper: return "신문";
            case InventoryItemType.PhotoFragment: return "사진\n조각";
            case InventoryItemType.TornNewspaper: return "찢어진\n신문";
            case InventoryItemType.TornPiece: return "신문\n조각";
            case InventoryItemType.WholeNewspaper: return "완성된\n신문";
            default: return type.ToString();
        }
    }

    private static Font CreateRuntimeFont()
    {
        string[] preferredFonts =
        {
            "Apple SD Gothic Neo",
            "Malgun Gothic",
            "Noto Sans CJK KR",
            "Arial Unicode MS",
            "Arial"
        };

        return Font.CreateDynamicFontFromOSFont(preferredFonts, 18);
    }

    private static Color NormalSlotColor()
    {
        return new Color(0.22f, 0.22f, 0.25f, 0.95f);
    }

    private static Color SelectedSlotColor()
    {
        return new Color(0.8f, 0.63f, 0.18f, 1f);
    }
}
