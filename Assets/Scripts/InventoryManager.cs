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
    PhotoFragment,
    InterviewRecord,
    BetrayalNote,
    StudentId,
    Film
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
    public event Action<InventoryItemType> ItemActivated;

    [Header("완성 신문 설정 (비워두면 이름으로 자동 탐색)")]
    public SpriteRenderer wholeNewspaperRenderer;

    private const int Columns = 7;
    private const int Rows = 9;
    private const int SlotCount = Columns * Rows;
    private const float DoubleClickInterval = 0.35f;

    private readonly List<InventoryEntry> items = new List<InventoryEntry>();
    private readonly List<Image> slotBackgrounds = new List<Image>();
    private readonly List<Image> slotIcons = new List<Image>();
    private readonly List<Text> slotLabels = new List<Text>();

    private int selectedIndex = -1;
    private int lastClickedIndex = -1;
    private float lastClickTime = float.NegativeInfinity;
    private int pointerConsumedFrame = -1;
    private bool isDraggingInventory;
    private Vector2 inventoryDragOffset;
    private Sprite wholeNewspaperSprite;
    private RectTransform inventoryCanvasRect;
    private RectTransform inventoryPanelRect;
    private RectTransform inventoryButtonRect;
    private RectTransform inventoryHeaderRect;
    private RectTransform inventoryCloseButtonRect;
    private GameObject inventoryPanel;
    private GameObject itemPreviewOverlay;
    private Image itemPreviewImage;
    private Text itemPreviewTitle;
    private Text itemPreviewHint;
    private Font inventoryFont;

    public bool IsOpen => inventoryPanel != null && inventoryPanel.activeSelf;
    public bool IsItemPreviewOpen => itemPreviewOverlay != null && itemPreviewOverlay.activeSelf;
    public bool HasDraggableHeader => inventoryHeaderRect != null;
    public bool HasCloseButton => inventoryCloseButtonRect != null;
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
        if (Pointer.current == null)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();

        if (isDraggingInventory)
        {
            if (Pointer.current.press.isPressed)
                UpdateInventoryDrag(pointerPosition);
            else
                isDraggingInventory = false;

            pointerConsumedFrame = Time.frameCount;
            return;
        }

        if (!Pointer.current.press.wasPressedThisFrame)
            return;

        if (IsItemPreviewOpen)
        {
            CloseItemPreview();
            pointerConsumedFrame = Time.frameCount;
            return;
        }

        if (inventoryButtonRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(inventoryButtonRect, pointerPosition))
        {
            SetInventoryOpen(!IsOpen);
            return;
        }

        if (!IsOpen)
            return;

        if (inventoryCloseButtonRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(inventoryCloseButtonRect, pointerPosition))
        {
            CloseInventory();
            pointerConsumedFrame = Time.frameCount;
            return;
        }

        if (inventoryHeaderRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(inventoryHeaderRect, pointerPosition))
        {
            BeginInventoryDrag(pointerPosition);
            pointerConsumedFrame = Time.frameCount;
            return;
        }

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
        if (IsItemPreviewOpen || isDraggingInventory || pointerConsumedFrame == Time.frameCount)
            return true;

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

    public bool RemoveItem(InventoryItemType type)
    {
        int removedCount = items.RemoveAll(entry => entry.type == type);
        if (removedCount == 0)
            return false;

        selectedIndex = -1;
        RefreshUI();
        return true;
    }

    public void CloseInventory()
    {
        SetInventoryOpen(false);
        CloseItemPreview();
    }

    public void OpenInventory()
    {
        CloseItemPreview();
        SetInventoryOpen(true);
    }

    public bool PreviewItem(InventoryItemType type)
    {
        InventoryEntry entry = items.Find(item => item.type == type);
        if (entry == null)
            return false;

        ShowItemPreview(entry);
        return true;
    }

    public bool OpenItem(InventoryItemType type)
    {
        InventoryEntry entry = items.Find(item => item.type == type);
        if (entry == null)
            return false;

        OpenInventoryEntry(entry);
        return true;
    }

    public void CloseItemPreview()
    {
        if (itemPreviewOverlay != null)
            itemPreviewOverlay.SetActive(false);
    }

    private void SelectSlot(int index)
    {
        if (index < 0 || index >= items.Count)
            return;

        float clickTime = Time.unscaledTime;
        bool isDoubleClick = index == lastClickedIndex &&
            clickTime - lastClickTime <= DoubleClickInterval;
        lastClickedIndex = index;
        lastClickTime = clickTime;

        if (isDoubleClick)
        {
            InventoryEntry entry = items[index];
            selectedIndex = -1;
            RefreshUI();
            OpenInventoryEntry(entry);
            return;
        }

        if (selectedIndex < 0)
        {
            selectedIndex = index;
            RefreshUI();
            return;
        }

        if (selectedIndex == index)
            return;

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
        ResetClickTracking();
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
        inventoryCanvasRect = canvasObject.GetComponent<RectTransform>();

        inventoryPanel = new GameObject("InventoryWindow");
        inventoryPanel.transform.SetParent(canvasObject.transform, false);

        inventoryPanelRect = inventoryPanel.AddComponent<RectTransform>();
        inventoryPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        inventoryPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        inventoryPanelRect.pivot = new Vector2(0.5f, 0.5f);
        inventoryPanelRect.anchoredPosition = Vector2.zero;
        inventoryPanelRect.sizeDelta = new Vector2(690f, 980f);

        Image panelImage = inventoryPanel.AddComponent<Image>();
        panelImage.color = new Color(0.035f, 0.035f, 0.045f, 0.96f);

        GameObject gridObject = new GameObject("SlotGrid");
        gridObject.transform.SetParent(inventoryPanelRect, false);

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

        CreateInventoryHeader();
        CreateInventoryButton(canvasObject.transform);
        CreateItemPreview(canvasObject.transform);
        inventoryPanel.SetActive(false);
    }

    private void CreateInventoryHeader()
    {
        GameObject headerObject = new GameObject("InventoryDragHeader");
        headerObject.transform.SetParent(inventoryPanelRect, false);

        inventoryHeaderRect = headerObject.AddComponent<RectTransform>();
        inventoryHeaderRect.anchorMin = new Vector2(0f, 1f);
        inventoryHeaderRect.anchorMax = new Vector2(1f, 1f);
        inventoryHeaderRect.pivot = new Vector2(0.5f, 1f);
        inventoryHeaderRect.anchoredPosition = Vector2.zero;
        inventoryHeaderRect.sizeDelta = new Vector2(0f, 76f);

        Image headerBackground = headerObject.AddComponent<Image>();
        headerBackground.color = new Color(0.095f, 0.09f, 0.11f, 1f);

        Text title = CreateText(
            inventoryHeaderRect,
            "InventoryTitle",
            "INVENTORY   ·   상단 바를 잡아 이동",
            24,
            TextAnchor.MiddleLeft);
        title.rectTransform.anchorMin = Vector2.zero;
        title.rectTransform.anchorMax = Vector2.one;
        title.rectTransform.offsetMin = new Vector2(26f, 0f);
        title.rectTransform.offsetMax = new Vector2(-84f, 0f);

        GameObject closeObject = new GameObject("InventoryCloseButton");
        closeObject.transform.SetParent(inventoryHeaderRect, false);

        inventoryCloseButtonRect = closeObject.AddComponent<RectTransform>();
        inventoryCloseButtonRect.anchorMin = new Vector2(1f, 0.5f);
        inventoryCloseButtonRect.anchorMax = new Vector2(1f, 0.5f);
        inventoryCloseButtonRect.pivot = new Vector2(1f, 0.5f);
        inventoryCloseButtonRect.anchoredPosition = new Vector2(-12f, 0f);
        inventoryCloseButtonRect.sizeDelta = new Vector2(54f, 54f);

        Image closeBackground = closeObject.AddComponent<Image>();
        closeBackground.color = new Color(0.48f, 0.12f, 0.12f, 1f);

        Text closeText = CreateText(
            inventoryCloseButtonRect,
            "Label",
            "X",
            30,
            TextAnchor.MiddleCenter);
        closeText.rectTransform.anchorMin = Vector2.zero;
        closeText.rectTransform.anchorMax = Vector2.one;
        closeText.rectTransform.offsetMin = Vector2.zero;
        closeText.rectTransform.offsetMax = Vector2.zero;

        headerObject.transform.SetAsLastSibling();
    }

    private Text CreateText(
        RectTransform parent,
        string objectName,
        string content,
        int fontSize,
        TextAnchor alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        RectTransform textRect = textObject.AddComponent<RectTransform>();

        Text text = textObject.AddComponent<Text>();
        text.font = inventoryFont;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.text = content;
        text.raycastTarget = false;
        return text;
    }

    private void BeginInventoryDrag(Vector2 screenPosition)
    {
        if (inventoryCanvasRect == null || inventoryPanelRect == null)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                inventoryCanvasRect, screenPosition, null, out Vector2 localPoint))
            return;

        inventoryDragOffset = inventoryPanelRect.anchoredPosition - localPoint;
        isDraggingInventory = true;
    }

    private void UpdateInventoryDrag(Vector2 screenPosition)
    {
        if (inventoryCanvasRect == null || inventoryPanelRect == null)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                inventoryCanvasRect, screenPosition, null, out Vector2 localPoint))
            return;

        inventoryPanelRect.anchoredPosition = ClampInventoryPosition(localPoint + inventoryDragOffset);
    }

    private Vector2 ClampInventoryPosition(Vector2 position)
    {
        Rect canvasBounds = inventoryCanvasRect.rect;
        Vector2 panelSize = inventoryPanelRect.rect.size;
        float halfWidth = panelSize.x * inventoryPanelRect.pivot.x;
        float halfHeight = panelSize.y * inventoryPanelRect.pivot.y;
        float minX = canvasBounds.xMin + halfWidth;
        float maxX = canvasBounds.xMax - (panelSize.x - halfWidth);
        float minY = canvasBounds.yMin + halfHeight;
        float maxY = canvasBounds.yMax - (panelSize.y - halfHeight);

        position.x = minX <= maxX ? Mathf.Clamp(position.x, minX, maxX) : 0f;
        position.y = minY <= maxY ? Mathf.Clamp(position.y, minY, maxY) : 0f;
        return position;
    }

    private void CreateItemPreview(Transform canvasTransform)
    {
        itemPreviewOverlay = new GameObject("ItemPreviewOverlay");
        itemPreviewOverlay.transform.SetParent(canvasTransform, false);

        RectTransform overlayRect = itemPreviewOverlay.AddComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image backdrop = itemPreviewOverlay.AddComponent<Image>();
        backdrop.color = new Color(0f, 0f, 0f, 0.38f);

        GameObject imageObject = new GameObject("ItemImage");
        imageObject.transform.SetParent(overlayRect, false);

        RectTransform imageRect = imageObject.AddComponent<RectTransform>();
        imageRect.anchorMin = new Vector2(0.12f, 0.16f);
        imageRect.anchorMax = new Vector2(0.88f, 0.84f);
        imageRect.pivot = new Vector2(0.5f, 0.5f);
        imageRect.offsetMin = Vector2.zero;
        imageRect.offsetMax = Vector2.zero;

        itemPreviewImage = imageObject.AddComponent<Image>();
        itemPreviewImage.preserveAspect = true;
        itemPreviewImage.raycastTarget = false;

        itemPreviewTitle = CreatePreviewText(
            overlayRect,
            "ItemTitle",
            new Vector2(0.1f, 0.86f),
            new Vector2(0.9f, 0.96f),
            38);

        itemPreviewHint = CreatePreviewText(
            overlayRect,
            "CloseHint",
            new Vector2(0.1f, 0.04f),
            new Vector2(0.9f, 0.13f),
            25);
        itemPreviewHint.text = "화면을 누르면 닫힙니다";
        itemPreviewHint.color = new Color(1f, 1f, 1f, 0.82f);

        itemPreviewOverlay.transform.SetAsLastSibling();
        itemPreviewOverlay.SetActive(false);
    }

    private Text CreatePreviewText(
        RectTransform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        int fontSize)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        RectTransform textRect = textObject.AddComponent<RectTransform>();
        textRect.anchorMin = anchorMin;
        textRect.anchorMax = anchorMax;
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textObject.AddComponent<Text>();
        text.font = inventoryFont;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }

    private void ShowItemPreview(InventoryEntry entry)
    {
        if (itemPreviewOverlay == null)
            return;

        SetInventoryOpen(false);
        itemPreviewImage.sprite = entry.sprite;
        itemPreviewImage.enabled = entry.sprite != null;
        itemPreviewTitle.text = entry.sprite != null
            ? GetItemLabel(entry.type).Replace("\n", " ")
            : $"{GetItemLabel(entry.type).Replace("\n", " ")}\n이미지가 아직 연결되지 않았습니다";
        itemPreviewOverlay.SetActive(true);
        itemPreviewOverlay.transform.SetAsLastSibling();

        if (entry.sprite == null)
            Debug.LogWarning($"{entry.type}의 인벤토리 누끼 이미지가 연결되지 않았습니다.", this);
    }

    private void OpenInventoryEntry(InventoryEntry entry)
    {
        SetInventoryOpen(false);
        CloseItemPreview();

        if ((entry.type == InventoryItemType.Phone || entry.type == InventoryItemType.Film) &&
            ItemActivated != null)
        {
            ItemActivated.Invoke(entry.type);
            return;
        }

        ShowItemPreview(entry);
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
        isDraggingInventory = false;

        if (!shouldOpen)
        {
            selectedIndex = -1;
            ResetClickTracking();
            RefreshUI();
        }
    }

    private void ResetClickTracking()
    {
        lastClickedIndex = -1;
        lastClickTime = float.NegativeInfinity;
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
            case InventoryItemType.InterviewRecord: return "면담\n기록";
            case InventoryItemType.BetrayalNote: return "배신\n쪽지";
            case InventoryItemType.StudentId: return "민준\n학생증";
            case InventoryItemType.Film: return "투명\n필름";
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
