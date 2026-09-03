using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public enum Room2ViewSurface
{
    Overview,
    ComputerArea,
    ComputerCloseup,
    SinkArea,
    SinkCloseup,
    EnlargerCloseup,
    EnlargerReveal,
    DoorCloseup,
    Keypad
}

public enum Room2FieldChoice
{
    None,
    Hook,
    RightOldPhotoPiece,
    SinkPhotos,
    EnlargerObject
}

public sealed class Room2View : MonoBehaviour
{
    private sealed class Hotspot
    {
        public Room2ViewSurface surface;
        public string id;
        public RectTransform rect;
        public Button button;
        public Image highlight;
        public Func<bool> enabled;
        public Action action;
        public string hint;
    }

    private const float ImageWidth = 1402f;
    private const float ImageHeight = 1122f;

    private readonly List<Hotspot> hotspots = new List<Hotspot>();
    private ContextualImageSurface<Room2ViewSurface, RectTransform> contextualSurface;
    private Room2FieldChoiceFlow fieldChoiceFlow;
    private Room2InventoryDropFlow inventoryDropFlow;

    private Room2GameController controller;
    private InventoryManager inventory;
    private Room2ImageLibrary library;
    private Canvas canvas;
    private RectTransform imageFrame;
    private Image background;
    private Text title;
    private Text hintText;
    private Text message;
    private RectTransform backButton;
    private FieldChoiceModal fieldChoiceModal;
    private Room2KeypadPanel keypadPanel;
    private Room2PresentationLayers presentationLayers;
    private Room2SurfacePresentation surfacePresentation;
    private bool roomPointerGestureBlocked;
    private bool ownsPhonePresentationOverride;

    public Room2ViewSurface CurrentSurface { get; private set; }
    public Room2FieldChoice PendingChoice => fieldChoiceFlow != null ? fieldChoiceFlow.PendingChoice : Room2FieldChoice.None;
    public bool IsDrawerVisualOpen => controller != null && controller.IsDrawerOpen;
    public bool IsSinkDrainedVisual => controller != null && controller.Rules.IsSinkDrained;
    public bool IsKeypadUnlockedVisual => controller != null && controller.Rules.IsExitUnlocked;
    public bool IsHookLayerVisible => presentationLayers != null && presentationLayers.IsHookLayerVisible;
    public bool IsHookPlaceholderVisible => presentationLayers != null && presentationLayers.IsHookPlaceholderVisible;
    public Sprite HookLayerSprite => presentationLayers != null ? presentationLayers.HookLayerSprite : null;
    public bool IsDrawerLayerVisible => presentationLayers != null && presentationLayers.IsDrawerLayerVisible;
    public bool IsComputerMemoLayerVisible => presentationLayers != null && presentationLayers.IsComputerMemoLayerVisible;
    public bool IsSinkDrainedLayerVisible => presentationLayers != null && presentationLayers.IsSinkDrainedLayerVisible;
    public bool IsRevealedMappingLayerVisible => presentationLayers != null && presentationLayers.IsRevealedMappingLayerVisible;
    public bool IsFieldModalOpen => fieldChoiceFlow != null && fieldChoiceFlow.IsOpen;
    public bool FieldModalBlocksRaycasts => fieldChoiceFlow != null && fieldChoiceFlow.BlocksRaycasts;
    public Sprite CurrentBackgroundSprite => background != null ? background.sprite : null;
    public string ActiveMappingLabel => presentationLayers != null ? presentationLayers.ActiveMappingLabel : string.Empty;
    public Room2EnlargerWorkspaceKind ActiveEnlargerWorkspaceKind => controller != null ? controller.EnlargerWorkspace.Kind : Room2EnlargerWorkspaceKind.Closed;
    public bool IsEnlargerWorkspaceOpen => controller != null && controller.EnlargerWorkspace.IsOpen;
    public bool IsEnlargerResultUsingFallback => controller != null && controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo) &&
        library != null && library.EnlargerResultFor(photo) == null;
    public string MessageText => message != null ? message.text : string.Empty;
    public string KeypadInputText => keypadPanel != null ? keypadPanel.InputText : string.Empty;
    public IReadOnlyList<string> ActiveHotspotIds => GetActiveHotspotIds();
    public bool HasBackControl => backButton != null && backButton.gameObject.activeInHierarchy;
    public int HistoryDepth => contextualSurface != null ? contextualSurface.HistoryDepth : 0;

    public void Initialize(Room2GameController roomController, InventoryManager inventoryManager, Room2ImageLibrary imageLibrary)
    {
        controller = roomController ?? throw new ArgumentNullException(nameof(roomController));
        inventory = inventoryManager;
        library = imageLibrary;
        surfacePresentation = new Room2SurfacePresentation(controller, library);
        CreateUi();
        fieldChoiceFlow = new Room2FieldChoiceFlow(fieldChoiceModal, controller, ShowMessage, Refresh, Navigate);
        contextualSurface = new ContextualImageSurface<Room2ViewSurface, RectTransform>(IsRoomInteractionBlockedForHotspots);
        contextualSurface.SetHighlightClearer(ClearHotspotHighlightById);
        inventoryDropFlow = new Room2InventoryDropFlow(
            controller,
            () => CurrentSurface,
            () => IsFieldModalOpen,
            ContainsScreenPoint,
            ClearHotspotHighlights,
            ShowMessage,
            presentationLayers.RefreshActiveMapping,
            Refresh,
            Navigate,
            () => ActiveMappingLabel);
        RegisterHotspots();
        InstallRoom2InventoryPresentationPolicy();
        if (inventory != null)
            inventory.ItemDragReleased += HandleInventoryItemDragReleased;
        Navigate(Room2ViewSurface.Overview, false);
    }

    private void Update()
    {
        if (Pointer.current == null || inventory == null || canvas == null)
            return;

        bool blockedNow = inventory.ConsumedPointerDownThisFrame ||
            inventory.IsPointerOverInventory(Pointer.current.position.ReadValue());
        if (Pointer.current.press.wasPressedThisFrame && blockedNow)
            roomPointerGestureBlocked = true;

        if (inventory.IsDraggingItem)
        {
            roomPointerGestureBlocked = true;
            RefreshDragTargetAffordances(inventory.DraggedItemType);
        }
        else if (roomPointerGestureBlocked || blockedNow)
        {
            ClearHotspotHighlights();
        }

        // Keep the gesture blocked through the release frame, when Button.onClick fires.
        if (roomPointerGestureBlocked && !Pointer.current.press.isPressed &&
            !Pointer.current.press.wasReleasedThisFrame)
        {
            roomPointerGestureBlocked = false;
            // Refresh() ran during the drag-release callback while room clicks were still
            // intentionally blocked. Rebind the newly valid controls once that gesture ends.
            RefreshHotspots();
        }
    }

    public bool IsPointerBlockedByInventory(Vector2 screenPosition)
    {
        return inventory != null &&
            (inventory.ConsumedPointerDownThisFrame || inventory.IsPointerOverInventory(screenPosition) ||
             inventory.IsDraggingItem);
    }

    public ItemUseResult UseItemOnTargetAtScreenPosition(InventoryItemType itemType, Vector2 screenPosition)
    {
        return inventoryDropFlow != null
            ? inventoryDropFlow.HandleRelease(itemType, screenPosition)
            : ItemUseResult.WrongItem;
    }

    public void Navigate(Room2ViewSurface surface)
    {
        Navigate(surface, true);
    }

    public void NavigateBack()
    {
        GoBack();
    }

    public bool IsDragTargetAffordanceVisible(string id)
    {
        return inventoryDropFlow != null && inventoryDropFlow.IsAffordanceVisible(id);
    }

    public void RefreshDragTargetAffordancesForTesting(InventoryItemType itemType)
    {
        RefreshDragTargetAffordances(itemType);
    }

    public bool ActivateHotspot(string id)
    {
        for (int i = hotspots.Count - 1; i >= 0; i--)
        {
            Hotspot hotspot = hotspots[i];
            if (hotspot.id == id && IsHotspotActive(hotspot))
            {
                hotspot.action();
                return true;
            }
        }

        return false;
    }

    public void Refresh()
    {
        if (background == null)
            return;

        background.sprite = surfacePresentation.GetBackground(CurrentSurface);
        title.text = surfacePresentation.GetTitle(CurrentSurface);
        hintText.text = surfacePresentation.GetDefaultHint(CurrentSurface);
        presentationLayers?.Refresh(CurrentSurface);
        RefreshHotspots();
        keypadPanel?.Refresh(CurrentSurface == Room2ViewSurface.Keypad, controller.Rules.IsExitUnlocked);
    }

    public void BeginCollection(Room2FieldChoice choice)
    {
        fieldChoiceFlow?.Begin(choice);
    }

    public Room2ActionResult InspectCollection()
    {
        return fieldChoiceFlow != null ? fieldChoiceFlow.Inspect() : Room2ActionResult.IncorrectInput;
    }

    public Room2ActionResult ConfirmCollection()
    {
        return fieldChoiceFlow != null ? fieldChoiceFlow.Confirm() : Room2ActionResult.IncorrectInput;
    }

    public Room2ActionResult AcquireCollection()
    {
        return fieldChoiceFlow != null ? fieldChoiceFlow.Acquire() : Room2ActionResult.IncorrectInput;
    }

    public void CancelCollection()
    {
        fieldChoiceFlow?.Cancel();
    }

    public bool InspectRevealedPhoto(Room2SinkPhoto photo)
    {
        bool shown = controller.OpenEnlargerPhotoWorkspace(photo);
        if (shown)
            Navigate(Room2ViewSurface.EnlargerReveal);
        else
            ShowMessage("아직 확대기에서 확인하지 않은 사진이다.");
        return shown;
    }

    public Room2ActionResult SubmitKeypad(string code)
    {
        return keypadPanel != null ? keypadPanel.Submit(code) : Room2ActionResult.IncorrectInput;
    }

    public Room2ActionResult SubmitKeypadInput()
    {
        return keypadPanel != null ? keypadPanel.SubmitInput() : Room2ActionResult.IncorrectInput;
    }

    public void SetKeypadInput(string code)
    {
        keypadPanel?.SetInput(code);
    }

    private void CreateUi()
    {
        EnsureEventSystem();
        Font font = CreateRuntimeFont();

        GameObject canvasObject = new GameObject("Room2Canvas");
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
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

        background = CreateImage(imageFrame, "RoomImage", Color.white, false);
        Stretch(background.rectTransform);
        background.preserveAspect = true;

        title = CreateText(imageFrame, "ScreenTitle", string.Empty, 28, TextAnchor.MiddleCenter, new Color(.94f, .9f, .78f, 1f), font);
        SetPixelRect(title.rectTransform, 450f, 26f, 500f, 58f);
        hintText = CreateText(imageFrame, "ContextHint", string.Empty, 23, TextAnchor.MiddleCenter, new Color(.86f, .82f, .72f, 1f), font);
        SetPixelRect(hintText.rectTransform, 250f, 1030f, 900f, 56f);
        message = CreateText(imageFrame, "Message", string.Empty, 24, TextAnchor.MiddleCenter, new Color(.96f, .91f, .82f, 1f), font);
        SetPixelRect(message.rectTransform, 245f, 935f, 910f, 78f);

        Image back = CreateImage(imageFrame, "BackButton", new Color(.02f, .02f, .025f, .78f), true);
        backButton = back.rectTransform;
        SetPixelRect(backButton, 36f, 32f, 152f, 64f);
        Button backComponent = back.gameObject.AddComponent<Button>();
        backComponent.targetGraphic = back;
        backComponent.onClick.AddListener(() => { if (CanProcessRoomUiAction()) GoBack(); });
        Text backText = CreateText(backButton, "Label", "← 뒤로", 24, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(backText.rectTransform, 8f);

        presentationLayers = new Room2PresentationLayers(imageFrame, font, controller, library);
        keypadPanel = new Room2KeypadPanel(imageFrame, font, controller.SubmitKeypad,
            CanProcessRoomUiAction, ShowMessage, Refresh);
        CreateFieldModal(font);
    }

    private void CreateFieldModal(Font font)
    {
        fieldChoiceModal = new FieldChoiceModal(imageFrame, font);
    }

    private void RegisterHotspots()
    {
        Room2HotspotMap hotspotMap = new Room2HotspotMap(
            controller, Navigate, BeginCollection, ShowMessage, Refresh, () => ActiveMappingLabel);
        hotspotMap.RegisterAll(AddHotspot);
    }

    private void AddHotspot(Room2HotspotDefinition definition)
    {
        Room2ViewSurface surface = definition.Surface;
        string id = definition.Id;
        string hint = definition.Hint;
        Action action = definition.Action;
        Func<bool> enabled = definition.Enabled;
        GameObject go = new GameObject("Hotspot_" + surface + "_" + id, typeof(RectTransform), typeof(Image), typeof(Button), typeof(EventTrigger));
        go.transform.SetParent(imageFrame, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        Image image = go.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        SetPixelRect(rect, definition.X, definition.Y, definition.Width, definition.Height);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        Hotspot hotspot = new Hotspot { surface = surface, id = id, rect = rect, button = button, highlight = image, enabled = enabled, action = action, hint = hint };
        button.onClick.AddListener(() => { if (IsHotspotActive(hotspot) && CanProcessRoomUiAction()) action(); });
        contextualSurface.RegisterHotspot(new ContextualImageHotspot<Room2ViewSurface, RectTransform>(
            surface, id, rect, enabled, action, hotspot));
        EventTrigger trigger = go.GetComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (IsHotspotActive(hotspot)) { image.color = new Color(.95f, .72f, .25f, .16f); hintText.text = hint; } });
        trigger.triggers.Add(enter);
        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => { image.color = Color.clear; if (CurrentSurface == surface) hintText.text = surfacePresentation.GetDefaultHint(surface); });
        trigger.triggers.Add(exit);
        hotspots.Add(hotspot);
        RegisterInventoryDragTargetIfApplicable(hotspot);
    }

    private void RegisterInventoryDragTargetIfApplicable(Hotspot hotspot)
    {
        if (inventoryDropFlow == null || hotspot == null)
            return;

        inventoryDropFlow.RegisterTarget(hotspot.id, hotspot.surface, hotspot.rect, hotspot.enabled);
    }

    private void Navigate(Room2ViewSurface surface, bool remember)
    {
        CloseFieldModal();
        contextualSurface.Navigate(surface, remember);
        CurrentSurface = contextualSurface.CurrentSurface;
        Refresh();
    }

    private void GoBack()
    {
        if (!contextualSurface.CanGoBack)
            return;
        bool leavingWorkspace = CurrentSurface == Room2ViewSurface.EnlargerReveal;
        contextualSurface.GoBack();
        CurrentSurface = contextualSurface.CurrentSurface;
        if (leavingWorkspace)
            controller.CloseEnlargerWorkspace();
        CloseFieldModal();
        Refresh();
    }

    private void RefreshHotspots()
    {
        foreach (Hotspot hotspot in hotspots)
        {
            bool active = IsHotspotActive(hotspot);
            hotspot.button.gameObject.SetActive(active);
            hotspot.highlight.color = Color.clear;
        }
        backButton.gameObject.SetActive(contextualSurface.CanGoBack && !IsFieldModalOpen);
    }

    private bool IsHotspotActive(Hotspot hotspot)
    {
        if (contextualSurface == null)
            return false;
        foreach (ContextualImageHotspot<Room2ViewSurface, RectTransform> registered in contextualSurface.AllHotspots)
            if (ReferenceEquals(registered.Metadata, hotspot))
                return contextualSurface.IsHotspotActive(registered);
        return false;
    }

    private bool CanProcessRoomUiAction()
    {
        if (roomPointerGestureBlocked)
            return false;
        if (Pointer.current == null)
            return true;
        return !IsPointerBlockedByInventory(Pointer.current.position.ReadValue());
    }

    private bool IsRoomInteractionBlockedForHotspots()
    {
        return IsFieldModalOpen || roomPointerGestureBlocked;
    }

    private IReadOnlyList<string> GetActiveHotspotIds()
    {
        List<string> active = new List<string>();
        if (contextualSurface == null)
            return active;
        foreach (ContextualImageHotspot<Room2ViewSurface, RectTransform> hotspot in contextualSurface.ActiveHotspots)
            active.Add(hotspot.Id);
        return active;
    }

    private void HandleInventoryItemDragReleased(InventoryItemType itemType, Vector2 screenPosition)
    {
        UseItemOnTargetAtScreenPosition(itemType, screenPosition);
    }

    private void OnDestroy()
    {
        if (inventory != null)
            inventory.ItemDragReleased -= HandleInventoryItemDragReleased;
        ClearRoom2InventoryPresentationPolicy();
    }

    private void InstallRoom2InventoryPresentationPolicy()
    {
        if (inventory == null)
            return;

        InventoryItemPresentation basePhone = InventoryItemPresentationCatalog.Get(InventoryItemType.Phone);
        inventory.SetPresentationOverride(this, InventoryItemType.Phone,
            new InventoryItemPresentation(
                basePhone.DisplayName,
                basePhone.ShortDescription,
                basePhone.DetailDescription,
                InventoryCardAction.Inspect));
        ownsPhonePresentationOverride = true;
    }

    private void ClearRoom2InventoryPresentationPolicy()
    {
        if (!ownsPhonePresentationOverride)
            return;

        if (inventory != null)
            inventory.ClearPresentationOverride(this, InventoryItemType.Phone);
        ownsPhonePresentationOverride = false;
    }

    private void RefreshDragTargetAffordances(InventoryItemType itemType)
    {
        if (inventoryDropFlow != null)
            inventoryDropFlow.RefreshAffordances(itemType);
    }

    private bool ContainsScreenPoint(RectTransform rect, Vector2 screenPosition)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, canvas.worldCamera);
    }

    private void CloseFieldModal()
    {
        fieldChoiceFlow?.Close();
    }

    private void ShowMessage(string value)
    {
        if (message != null)
            message.text = value ?? string.Empty;
    }

    private void ClearHotspotHighlights()
    {
        if (contextualSurface != null)
        {
            contextualSurface.ClearHighlights();
            return;
        }

        foreach (Hotspot hotspot in hotspots)
            hotspot.highlight.color = Color.clear;
    }

    private void ClearHotspotHighlightById(string id)
    {
        if (contextualSurface == null)
            return;
        foreach (ContextualImageHotspot<Room2ViewSurface, RectTransform> registered in contextualSurface.AllHotspots)
        {
            if (registered.Id != id)
                continue;
            Hotspot hotspot = registered.Metadata as Hotspot;
            if (hotspot != null)
                hotspot.highlight.color = Color.clear;
            return;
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
            return;
        GameObject eventSystemObject = new GameObject("Room2EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
    }

    private static Font CreateRuntimeFont() => Font.CreateDynamicFontFromOSFont(
        new[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "Arial Unicode MS", "Arial" }, 32);
}
