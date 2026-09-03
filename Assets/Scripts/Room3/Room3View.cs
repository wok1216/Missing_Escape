using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public enum Room3ViewSurface
{
    Overview,
    LeftWall,
    CenterWall,
    RightWall,
    CoffeeTable
}

public sealed class Room3View : MonoBehaviour
{
    private sealed class Hotspot
    {
        public Room3ViewSurface surface;
        public string id;
        public RectTransform rect;
        public Button button;
        public Image highlight;
        public Func<bool> enabled;
        public Action action;
        public string hint;
    }

    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;

    private readonly List<Hotspot> hotspots = new List<Hotspot>();
    private ContextualImageSurface<Room3ViewSurface, RectTransform> contextualSurface;
    private Room3GameController controller;
    private InventoryManager inventory;
    private Room3ImageLibrary library;
    private Canvas canvas;
    private RectTransform imageFrame;
    private Image background;
    private Image placeholderPanel;
    private Text title;
    private Text hintText;
    private Text message;
    private RectTransform backButton;
    private FieldChoiceModal fieldChoiceModal;
    private bool roomPointerGestureBlocked;
    private bool initialized;
    private bool controllerDisposed;

    public Room3ViewSurface CurrentSurface => contextualSurface != null && contextualSurface.HasCurrentSurface
        ? contextualSurface.CurrentSurface
        : Room3ViewSurface.Overview;
    public int HistoryDepth => contextualSurface != null ? contextualSurface.HistoryDepth : 0;
    public bool IsInitialized => initialized;
    public Sprite CurrentBackgroundSprite => background != null ? background.sprite : null;
    public bool IsBackgroundPlaceholderVisible => placeholderPanel != null && placeholderPanel.gameObject.activeSelf;
    public bool IsFieldModalOpen => fieldChoiceModal != null && fieldChoiceModal.IsOpen;
    public bool FieldModalBlocksRaycasts => fieldChoiceModal != null && fieldChoiceModal.BlocksRaycasts;
    public string MessageText => message != null ? message.text : string.Empty;
    public string StatusText => MessageText;
    public ItemUseResult LastDragReleaseResult { get; private set; }
    public bool HasAnyHighlightVisible => HasVisibleHighlight();
    public bool HasBackControl => backButton != null && backButton.gameObject.activeInHierarchy;
    public IReadOnlyList<string> ActiveHotspotIds => GetActiveHotspotIds();

    public void Initialize(Room3GameController roomController, InventoryManager inventoryManager, Room3ImageLibrary imageLibrary)
    {
        if (roomController == null)
            throw new ArgumentNullException(nameof(roomController));

        if (initialized)
        {
            if (!ReferenceEquals(controller, roomController) || !ReferenceEquals(inventory, inventoryManager))
                throw new InvalidOperationException("Room3View cannot be rebound after initialization.");

            library = imageLibrary;
            Refresh();
            return;
        }

        controller = roomController;
        inventory = inventoryManager;
        library = imageLibrary;
        CreateUi();
        contextualSurface = new ContextualImageSurface<Room3ViewSurface, RectTransform>(IsRoomInteractionBlockedForHotspots);
        contextualSurface.SetHighlightClearer(ClearHotspotHighlightById);
        contextualSurface.SetRefreshAction(Refresh);
        RegisterHotspots();
        if (inventory != null)
            inventory.ItemDragReleased += HandleInventoryItemDragReleased;
        initialized = true;
        Navigate(Room3ViewSurface.Overview, false);
    }

    private void Update()
    {
        if (Pointer.current == null || inventory == null)
            return;

        bool blockedNow = inventory.ConsumedPointerDownThisFrame ||
            inventory.IsPointerOverInventory(Pointer.current.position.ReadValue());
        if (Pointer.current.press.wasPressedThisFrame && blockedNow)
            roomPointerGestureBlocked = true;

        if (inventory.IsDraggingItem)
        {
            roomPointerGestureBlocked = true;
            ClearHotspotHighlights();
        }
        else if (roomPointerGestureBlocked || blockedNow)
        {
            ClearHotspotHighlights();
        }

        if (roomPointerGestureBlocked && !Pointer.current.press.isPressed &&
            !Pointer.current.press.wasReleasedThisFrame)
        {
            roomPointerGestureBlocked = false;
            RefreshHotspots();
        }
    }

    public bool IsPointerBlockedByInventory(Vector2 screenPosition)
    {
        return inventory != null &&
            (inventory.ConsumedPointerDownThisFrame || inventory.IsPointerOverInventory(screenPosition) ||
             inventory.IsDraggingItem);
    }

    public void Navigate(Room3ViewSurface surface)
    {
        Navigate(surface, true);
    }

    public bool RequestNavigate(Room3ViewSurface surface)
    {
        if (!CanProcessRoomUiAction())
            return false;
        Navigate(surface, true);
        return true;
    }

    public bool NavigateBack()
    {
        return GoBack();
    }

    public bool ActivateHotspot(string id)
    {
        Hotspot hotspot = FindHotspot(id);
        if (hotspot == null || !IsHotspotActive(hotspot))
            return false;
        hotspot.button.onClick.Invoke();
        return true;
    }

    public Button GetHotspotButton(string id)
    {
        Hotspot hotspot = FindHotspot(id);
        return hotspot != null ? hotspot.button : null;
    }

    public Button GetBackButton()
    {
        return backButton != null ? backButton.GetComponent<Button>() : null;
    }

    public RectTransform GetHotspotRect(string id)
    {
        Hotspot hotspot = FindHotspot(id);
        return hotspot != null ? hotspot.rect : null;
    }

    public void OpenTestModal()
    {
        fieldChoiceModal.Bind("테스트 모달", "나중 상호작용을 위한 선택 창이다.",
            "확인한다", CloseFieldModal,
            "획득한다", CloseFieldModal,
            "취소", CloseFieldModal);
        fieldChoiceModal.Open();
        RefreshHotspots();
    }

    public void CloseFieldModal()
    {
        if (fieldChoiceModal != null)
            fieldChoiceModal.Close();
        RefreshHotspots();
    }

    public ItemUseResult HandleInventoryReleaseForTesting(InventoryItemType itemType, Vector2 screenPosition)
    {
        HandleInventoryItemDragReleased(itemType, screenPosition);
        return LastDragReleaseResult;
    }

    public void Refresh()
    {
        if (background == null)
            return;

        Sprite sprite = library != null ? library.BaseSurfaceFor(CurrentSurface) : null;
        background.sprite = sprite;
        background.color = sprite != null ? Color.white : new Color(.028f, .025f, .032f, 1f);
        background.preserveAspect = sprite != null;
        if (placeholderPanel != null)
            placeholderPanel.gameObject.SetActive(sprite == null);
        title.text = GetTitle(CurrentSurface);
        hintText.text = GetDefaultHint(CurrentSurface);
        RefreshHotspots();
    }

    private void CreateUi()
    {
        EnsureEventSystem();
        Font font = CreateRuntimeFont();

        GameObject canvasObject = new GameObject("Room3Canvas");
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ImageWidth, ImageHeight);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        Image letterbox = CreateImage(canvasRect, "LetterboxBackground", Color.black, false);
        Stretch(letterbox.rectTransform);

        GameObject frameObject = new GameObject("ImageFrame", typeof(RectTransform), typeof(AspectRatioFitter));
        frameObject.transform.SetParent(canvasRect, false);
        imageFrame = frameObject.GetComponent<RectTransform>();
        Stretch(imageFrame);
        AspectRatioFitter fitter = frameObject.GetComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = ImageWidth / ImageHeight;

        background = CreateImage(imageFrame, "RoomImage", new Color(.028f, .025f, .032f, 1f), false);
        Stretch(background.rectTransform);

        placeholderPanel = CreateImage(imageFrame, "NullArtPlaceholder", new Color(.015f, .014f, .019f, .74f), false);
        SetPixelRect(placeholderPanel.rectTransform, 398f, 330f, 740f, 260f);
        Text placeholderText = CreateText(placeholderPanel.rectTransform, "Label", "임시 배경 placeholder", 34,
            TextAnchor.MiddleCenter, new Color(.94f, .78f, .42f, 1f), font);
        Stretch(placeholderText.rectTransform, 8f);

        title = CreateText(imageFrame, "ScreenTitle", string.Empty, 31, TextAnchor.MiddleCenter,
            new Color(.94f, .9f, .78f, 1f), font);
        SetPixelRect(title.rectTransform, 460f, 22f, 616f, 62f);
        hintText = CreateText(imageFrame, "ContextHint", string.Empty, 23, TextAnchor.MiddleCenter,
            new Color(.86f, .82f, .72f, 1f), font);
        SetPixelRect(hintText.rectTransform, 250f, 930f, 1036f, 46f);
        message = CreateText(imageFrame, "Message", string.Empty, 24, TextAnchor.MiddleCenter,
            new Color(.96f, .91f, .82f, 1f), font);
        SetPixelRect(message.rectTransform, 250f, 860f, 1036f, 62f);

        Image back = CreateImage(imageFrame, "BackButton", new Color(.02f, .02f, .025f, .78f), true);
        backButton = back.rectTransform;
        SetPixelRect(backButton, 34f, 28f, 154f, 64f);
        Button backComponent = back.gameObject.AddComponent<Button>();
        backComponent.targetGraphic = back;
        backComponent.onClick.AddListener(() => { if (CanProcessRoomUiAction()) GoBack(); });
        Text backText = CreateText(backButton, "Label", "← 뒤로", 24, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(backText.rectTransform, 8f);

        fieldChoiceModal = new FieldChoiceModal(imageFrame, font);
    }

    private void RegisterHotspots()
    {
        AddHotspot(Room3ViewSurface.Overview, "GoLeftWall", 55f, 145f, 375f, 730f, "왼쪽 벽을 본다", () => Navigate(Room3ViewSurface.LeftWall));
        AddHotspot(Room3ViewSurface.Overview, "GoCenterWall", 485f, 95f, 560f, 720f, "가운데 벽과 장식장을 본다", () => Navigate(Room3ViewSurface.CenterWall));
        AddHotspot(Room3ViewSurface.Overview, "GoRightWall", 1085f, 145f, 395f, 730f, "오른쪽 벽을 본다", () => Navigate(Room3ViewSurface.RightWall));
        AddHotspot(Room3ViewSurface.Overview, "GoCoffeeTable", 505f, 650f, 520f, 300f, "커피 테이블을 본다", () => Navigate(Room3ViewSurface.CoffeeTable));

        AddHotspot(Room3ViewSurface.LeftWall, "LeftToOverview", 600f, 830f, 330f, 130f, "방 전체로 시선을 돌린다", () => Navigate(Room3ViewSurface.Overview));
        AddHotspot(Room3ViewSurface.CenterWall, "CenterToOverview", 600f, 830f, 330f, 130f, "방 전체로 시선을 돌린다", () => Navigate(Room3ViewSurface.Overview));
        AddHotspot(Room3ViewSurface.RightWall, "RightToOverview", 600f, 830f, 330f, 130f, "방 전체로 시선을 돌린다", () => Navigate(Room3ViewSurface.Overview));
        AddHotspot(Room3ViewSurface.CoffeeTable, "CoffeeToOverview", 600f, 830f, 330f, 130f, "방 전체로 시선을 돌린다", () => Navigate(Room3ViewSurface.Overview));
    }

    private void AddHotspot(Room3ViewSurface surface, string id, float x, float y, float width, float height, string hint, Action action, Func<bool> enabled = null)
    {
        GameObject go = new GameObject("Hotspot_" + surface + "_" + id, typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
        go.transform.SetParent(imageFrame, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        Image image = go.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        SetPixelRect(rect, x, y, width, height);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        Hotspot hotspot = new Hotspot { surface = surface, id = id, rect = rect, button = button, highlight = image, enabled = enabled, action = action, hint = hint };
        button.onClick.AddListener(() => { if (IsHotspotActive(hotspot) && CanProcessRoomUiAction()) action(); });
        contextualSurface.RegisterHotspot(new ContextualImageHotspot<Room3ViewSurface, RectTransform>(
            surface, id, rect, enabled, action, hotspot));
        EventTrigger trigger = go.GetComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (IsHotspotActive(hotspot)) { image.color = new Color(.95f, .72f, .25f, .16f); hintText.text = hint; } });
        trigger.triggers.Add(enter);
        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => { image.color = Color.clear; if (CurrentSurface == surface) hintText.text = GetDefaultHint(surface); });
        trigger.triggers.Add(exit);
        hotspots.Add(hotspot);
    }

    private void Navigate(Room3ViewSurface surface, bool remember)
    {
        CloseFieldModalWithoutRefresh();
        contextualSurface.Navigate(surface, remember);
    }

    private bool GoBack()
    {
        if (contextualSurface == null || !contextualSurface.CanGoBack)
            return false;

        CloseFieldModalWithoutRefresh();
        return contextualSurface.GoBack();
    }

    private void RefreshHotspots()
    {
        if (contextualSurface == null)
            return;
        foreach (Hotspot hotspot in hotspots)
        {
            bool active = IsHotspotActive(hotspot);
            hotspot.button.gameObject.SetActive(active);
            hotspot.highlight.color = Color.clear;
        }
        if (backButton != null)
            backButton.gameObject.SetActive(contextualSurface.CanGoBack && !IsFieldModalOpen);
    }

    private bool IsHotspotActive(Hotspot hotspot)
    {
        if (contextualSurface == null)
            return false;
        foreach (ContextualImageHotspot<Room3ViewSurface, RectTransform> registered in contextualSurface.AllHotspots)
            if (ReferenceEquals(registered.Metadata, hotspot))
                return contextualSurface.IsHotspotActive(registered);
        return false;
    }

    private bool CanProcessRoomUiAction()
    {
        if (roomPointerGestureBlocked || IsFieldModalOpen)
            return false;
        if (Pointer.current == null)
            return true;
        return !IsPointerBlockedByInventory(Pointer.current.position.ReadValue());
    }

    private bool IsRoomInteractionBlockedForHotspots()
    {
        return IsFieldModalOpen || roomPointerGestureBlocked;
    }

    private void HandleInventoryItemDragReleased(InventoryItemType itemType, Vector2 screenPosition)
    {
        roomPointerGestureBlocked = true;
        ClearHotspotHighlights();
        LastDragReleaseResult = ItemUseResult.WrongItem;
        ShowItemUseResult(LastDragReleaseResult);
        Refresh();
    }

    private void ShowItemUseResult(ItemUseResult result)
    {
        if (result == ItemUseResult.WrongItem)
            ShowMessage("그 물건으로는 맞지 않는다.");
        else if (result == ItemUseResult.MissingPrerequisite)
            ShowMessage("아직 필요한 조건이 갖춰지지 않았다.");
        else if (result == ItemUseResult.AlreadyComplete)
            ShowMessage("이미 처리했다.");
        else
            ShowMessage("확인했다.");
    }

    private IReadOnlyList<string> GetActiveHotspotIds()
    {
        List<string> active = new List<string>();
        if (contextualSurface == null)
            return active;
        foreach (ContextualImageHotspot<Room3ViewSurface, RectTransform> hotspot in contextualSurface.ActiveHotspots)
            active.Add(hotspot.Id);
        return active;
    }

    private Hotspot FindHotspot(string id)
    {
        for (int i = 0; i < hotspots.Count; i++)
            if (hotspots[i].id == id)
                return hotspots[i];
        return null;
    }

    private bool HasVisibleHighlight()
    {
        foreach (Hotspot hotspot in hotspots)
            if (hotspot.highlight != null && hotspot.highlight.color.a > .01f)
                return true;
        return false;
    }

    private void ClearHotspotHighlights()
    {
        if (contextualSurface != null)
            contextualSurface.ClearHighlights();
    }

    private void ClearHotspotHighlightById(string id)
    {
        Hotspot hotspot = FindHotspot(id);
        if (hotspot != null && hotspot.highlight != null)
            hotspot.highlight.color = Color.clear;
    }

    private void CloseFieldModalWithoutRefresh()
    {
        if (fieldChoiceModal != null)
            fieldChoiceModal.Close();
    }

    private void ShowMessage(string value)
    {
        if (message != null)
            message.text = value ?? string.Empty;
    }

    private static string GetTitle(Room3ViewSurface surface)
    {
        switch (surface)
        {
            case Room3ViewSurface.Overview: return "3번 방 · 학생회실";
            case Room3ViewSurface.LeftWall: return "왼쪽 벽";
            case Room3ViewSurface.CenterWall: return "가운데 벽";
            case Room3ViewSurface.RightWall: return "오른쪽 벽";
            case Room3ViewSurface.CoffeeTable: return "커피 테이블";
            default: return string.Empty;
        }
    }

    private static string GetDefaultHint(Room3ViewSurface surface)
    {
        switch (surface)
        {
            case Room3ViewSurface.Overview: return "살펴볼 곳을 고르자.";
            case Room3ViewSurface.LeftWall: return "액자와 소파가 놓인 벽이다.";
            case Room3ViewSurface.CenterWall: return "글자판과 잠긴 장식장이 보인다.";
            case Room3ViewSurface.RightWall: return "TV장과 서랍, 달력이 보인다.";
            case Room3ViewSurface.CoffeeTable: return "잡지와 작은 물건들이 놓여 있다.";
            default: return string.Empty;
        }
    }

    private Image CreateImage(RectTransform parent, string name, Color color, bool raycastTarget)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    private Text CreateText(RectTransform parent, string name, string value, int size, TextAnchor alignment, Color color, Font font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static void SetPixelRect(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = new Vector2(x / ImageWidth, 1f - (y + height) / ImageHeight);
        rect.anchorMax = new Vector2((x + width) / ImageWidth, 1f - y / ImageHeight);
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect, float margin = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = new Vector2(margin, margin);
        rect.offsetMax = new Vector2(-margin, -margin);
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            if (EventSystem.current.GetComponent<InputSystemUIInputModule>() == null)
                EventSystem.current.gameObject.AddComponent<InputSystemUIInputModule>();
            return;
        }
        GameObject eventSystemObject = new GameObject("Room3EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static Font CreateRuntimeFont() => Font.CreateDynamicFontFromOSFont(
        new[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "Arial Unicode MS", "Arial" }, 32);

    private void OnDestroy()
    {
        if (inventory != null)
            inventory.ItemDragReleased -= HandleInventoryItemDragReleased;
        if (!controllerDisposed && controller != null)
        {
            controller.Dispose();
            controllerDisposed = true;
        }
    }
}
