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
    public static float KeypadReleaseFeedbackDuration => InteractionTimingSettings.Current.UnlockDelay;
    private const float ImageWidth = 1402f;
    private const float ImageHeight = 1122f;

    private Room2NavigationSurface navigationSurface;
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
    private Coroutine messageRoutine;
    private RectTransform backButton;
    private RectTransform enlargeButton;
    private FieldChoiceModal fieldChoiceModal;
    private Room2KeypadPanel keypadPanel;
    private Room2PresentationLayers presentationLayers;
    private Room2SurfacePresentation surfacePresentation;
    private Action transitionToRoom3;
    private Room2HotspotMap hotspotMap;
    private bool roomPointerGestureBlocked;
    private bool keypadReleasePending;
    private float keypadReleaseRemaining;
    private bool ownsPhonePresentationOverride;

    public Room2ViewSurface CurrentSurface => navigationSurface != null ? navigationSurface.CurrentSurface : Room2ViewSurface.Overview;
    public Room2FieldChoice PendingChoice => fieldChoiceFlow != null ? fieldChoiceFlow.PendingChoice : Room2FieldChoice.None;
    public bool IsDrawerVisualOpen => controller != null && controller.IsDrawerOpen;
    public bool IsSinkDrainedVisual => controller != null && controller.Rules.IsSinkDrained;
    public bool IsKeypadUnlockedVisual => controller != null && controller.Rules.IsExitUnlocked;
    public bool IsHookLayerVisible => presentationLayers != null && presentationLayers.IsHookLayerVisible;
    public bool IsHookPlaceholderVisible => presentationLayers != null && presentationLayers.IsHookPlaceholderVisible;
    public Sprite HookLayerSprite => presentationLayers != null ? presentationLayers.HookLayerSprite : null;
    public bool IsDrawerLayerVisible => presentationLayers != null && presentationLayers.IsDrawerLayerVisible;
    public bool IsRightPhotoLayerVisible => presentationLayers != null && presentationLayers.IsRightPhotoLayerVisible;
    public Sprite RightPhotoLayerSprite => presentationLayers != null ? presentationLayers.RightPhotoLayerSprite : null;
    public bool IsComputerMemoLayerVisible => presentationLayers != null && presentationLayers.IsComputerMemoLayerVisible;
    public string ComputerMemoText => presentationLayers != null ? presentationLayers.ComputerMemoText : string.Empty;
    public bool IsSinkDrainedLayerVisible => presentationLayers != null && presentationLayers.IsSinkDrainedLayerVisible;
    public bool IsRevealedMappingLayerVisible => presentationLayers != null && presentationLayers.IsRevealedMappingLayerVisible;
    public bool IsEnlargerLoadedPlaceholderVisible => presentationLayers != null && presentationLayers.IsEnlargerLoadedPlaceholderVisible;
    public bool IsFieldModalOpen => fieldChoiceFlow != null && fieldChoiceFlow.IsOpen;
    public bool FieldModalBlocksRaycasts => fieldChoiceFlow != null && fieldChoiceFlow.BlocksRaycasts;
    public Sprite CurrentBackgroundSprite => background != null ? background.sprite : null;
    public string ActiveMappingLabel => presentationLayers != null ? presentationLayers.ActiveMappingLabel : string.Empty;
    public Room2EnlargerWorkspaceKind ActiveEnlargerWorkspaceKind => controller != null ? controller.EnlargerWorkspace.Kind : Room2EnlargerWorkspaceKind.Closed;
    public bool IsEnlargerWorkspaceOpen => controller != null && controller.EnlargerWorkspace.IsOpen;
    public bool IsEnlargerPhotoLoaded => controller != null && controller.EnlargerWorkspace.IsPhotoLoaded;
    public bool IsEnlargerMagnified => controller != null && controller.EnlargerWorkspace.IsMagnified;
    public bool IsEnlargeButtonVisible => enlargeButton != null && enlargeButton.gameObject.activeInHierarchy;
    public bool IsEnlargerResultUsingFallback => controller != null && controller.EnlargerWorkspace.IsMagnified &&
        controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo) && library != null && library.EnlargerResultFor(photo) == null;
    public string MessageText => message != null ? message.text : string.Empty;
    public string KeypadInputText => keypadPanel != null ? keypadPanel.InputText : string.Empty;
    public bool IsKeypadEntryVisible => keypadPanel != null && keypadPanel.IsVisible;
    public IReadOnlyList<string> ActiveHotspotIds => navigationSurface != null ? navigationSurface.ActiveHotspotIds : Array.Empty<string>();
    public bool HasBackControl => backButton != null && backButton.gameObject.activeInHierarchy;
    public int HistoryDepth => navigationSurface != null ? navigationSurface.HistoryDepth : 0;
    public bool IsKeypadReleasePending => keypadReleasePending;

    public void Initialize(Room2GameController roomController, InventoryManager inventoryManager, Room2ImageLibrary imageLibrary)
    {
        Initialize(roomController, inventoryManager, imageLibrary, null);
    }

    public void Initialize(Room2GameController roomController, InventoryManager inventoryManager, Room2ImageLibrary imageLibrary, Action transitionToRoom3)
    {
        controller = roomController ?? throw new ArgumentNullException(nameof(roomController));
        this.transitionToRoom3 = transitionToRoom3;
        inventory = inventoryManager;
        library = imageLibrary;
        surfacePresentation = new Room2SurfacePresentation(controller, library);
        CreateUi();
        fieldChoiceFlow = new Room2FieldChoiceFlow(fieldChoiceModal, controller, ShowMessage, Refresh, Navigate);
        inventoryDropFlow = new Room2InventoryDropFlow(
            controller,
            () => CurrentSurface,
            () => IsFieldModalOpen,
            ContainsScreenPoint,
            ClearHotspotHighlights,
            ShowMessage,
            presentationLayers.RefreshActiveMapping,
            Refresh,
            Navigate);
        navigationSurface = new Room2NavigationSurface(
            imageFrame,
            hintText,
            IsRoomInteractionBlockedForHotspots,
            CanProcessRoomUiAction,
            surfacePresentation.GetDefaultHint,
            inventoryDropFlow.RegisterTarget);
        RegisterHotspots();
        InstallRoom2InventoryPresentationPolicy();
        inventory?.RegisterOutsideNavigation(this, position => backButton != null && backButton.gameObject.activeInHierarchy &&
            !IsFieldModalOpen && CanProcessRoomUiAction() && ContainsScreenPoint(backButton, position));
        if (inventory != null)
            inventory.ItemDragReleased += HandleInventoryItemDragReleased;

        // A previous scene may load ROOM2 on pointer-down. Keep that gesture blocked
        // through its release frame so it cannot immediately activate an Overview hotspot.
        roomPointerGestureBlocked = Pointer.current != null &&
            (Pointer.current.press.isPressed || Pointer.current.press.wasPressedThisFrame ||
             Pointer.current.press.wasReleasedThisFrame);
        Navigate(Room2ViewSurface.Overview, false);
    }

    public bool ExitConfirmationVisible { get; set; }
    private bool SessionExpired => RoomCountdownTimer.HasSharedSession && RoomCountdownTimer.SharedRemainingSeconds <= 0f;

    private void Update()
    {
        if (SceneEntryInputGuard.IsBlocked) return;
        if (SessionExpired || ExitConfirmationVisible)
        {
            ClearHotspotHighlights();
            return;
        }
        AdvanceKeypadRelease(Time.unscaledDeltaTime);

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
        return !SessionExpired && !ExitConfirmationVisible && inventoryDropFlow != null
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
        return navigationSurface != null && navigationSurface.Activate(id);
    }

    public void Refresh()
    {
        if (background == null)
            return;

        background.sprite = surfacePresentation.GetBackground(CurrentSurface);
        title.text = surfacePresentation.GetTitle(CurrentSurface);
        hintText.text = string.Empty;
        hintText.gameObject.SetActive(false);
        if (message != null) message.gameObject.SetActive(false);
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

    public Room2ActionResult ClickEnlargeButtonForTesting()
    {
        return EnlargeLoadedPhoto();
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

    public void DismissKeypadForTesting()
    {
        keypadPanel?.Dismiss();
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
        title.gameObject.SetActive(false);
        hintText = CreateText(imageFrame, "ContextHint", string.Empty, 23, TextAnchor.MiddleCenter, new Color(.86f, .82f, .72f, 1f), font);
        SetPixelRect(hintText.rectTransform, 250f, 1030f, 900f, 56f);
        hintText.gameObject.SetActive(false);
        message = CreateText(imageFrame, "Message", string.Empty, 24, TextAnchor.MiddleCenter, new Color(.96f, .91f, .82f, 1f), font);
        SetPixelRect(message.rectTransform, 245f, 935f, 910f, 78f);
        message.gameObject.SetActive(false); // Keep monitor/mapping clues in their dedicated presentation layers.

        Image back = CreateImage(imageFrame, "BackButton", new Color(.02f, .02f, .025f, .78f), true);
        backButton = back.rectTransform;
        SetPixelRect(backButton, 36f, 32f, 152f, 64f);
        Button backComponent = back.gameObject.AddComponent<Button>();
        backComponent.targetGraphic = back;
        backComponent.onClick.AddListener(() => { if (CanProcessRoomUiAction()) GoBack(); });
        Text backText = CreateText(backButton, "Label", "← 뒤로", 24, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(backText.rectTransform, 8f);

        Image enlarge = CreateImage(imageFrame, "EnlargeButton", new Color(.08f, .055f, .02f, .88f), true);
        enlargeButton = enlarge.rectTransform;
        SetPixelRect(enlargeButton, 565f, 815f, 270f, 76f);
        Button enlargeComponent = enlarge.gameObject.AddComponent<Button>();
        enlargeComponent.targetGraphic = enlarge;
        enlargeComponent.onClick.AddListener(() => { if (CanProcessRoomUiAction()) EnlargeLoadedPhoto(); });
        Text enlargeText = CreateText(enlargeButton, "Label", "확대한다", 28, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(enlargeText.rectTransform, 8f);

        presentationLayers = new Room2PresentationLayers(imageFrame, font, controller, library);
        keypadPanel = new Room2KeypadPanel(imageFrame, font, controller.SubmitKeypad,
            ShowMessage, Refresh, BeginKeypadRelease);
        CreateFieldModal(font);
    }

    private void CreateFieldModal(Font font)
    {
        fieldChoiceModal = new FieldChoiceModal(imageFrame, font);
    }

    private void RegisterHotspots()
    {
        hotspotMap = new Room2HotspotMap(
            controller, Navigate, BeginCollection, ShowMessage, Refresh, () => ActiveMappingLabel,
            transitionToRoom3, OpenKeypadEntry, () => keypadPanel != null && !keypadPanel.IsVisible);
        hotspotMap.RegisterAll(navigationSurface.Register);
    }

    private void Navigate(Room2ViewSurface surface, bool remember)
    {
        CloseFieldModal();
        ClearMessage();
        if (surface == Room2ViewSurface.Keypad)
            keypadPanel?.Open();
        else if (CurrentSurface == Room2ViewSurface.Keypad)
            keypadPanel?.ClearInput();
        navigationSurface.Navigate(surface, remember);
        Refresh();
    }

    private void GoBack()
    {
        if (navigationSurface == null || !navigationSurface.CanGoBack)
            return;
        ClearMessage();
        if (CurrentSurface == Room2ViewSurface.EnlargerReveal && controller.ReturnMagnifiedPhotoToLoaded())
        {
            CloseFieldModal();
            Refresh();
            return;
        }
        if (CurrentSurface == Room2ViewSurface.Keypad)
            keypadPanel?.ClearInput();
        bool leavingWorkspace = CurrentSurface == Room2ViewSurface.EnlargerReveal;
        navigationSurface.GoBack();
        if (leavingWorkspace)
            controller.CloseEnlargerWorkspace();
        CloseFieldModal();
        Refresh();
    }

    private void RefreshHotspots()
    {
        navigationSurface?.Refresh();
        backButton.gameObject.SetActive(navigationSurface != null && navigationSurface.CanGoBack && !IsFieldModalOpen);
        if (enlargeButton != null)
            enlargeButton.gameObject.SetActive(CurrentSurface == Room2ViewSurface.EnlargerReveal &&
                controller != null && controller.EnlargerWorkspace.CanEnlarge && !IsFieldModalOpen);
    }

    public void CompletePendingKeypadReleaseForTesting()
    {
        if (keypadReleasePending)
            AdvanceKeypadRelease(KeypadReleaseFeedbackDuration);
    }

    private void BeginKeypadRelease()
    {
        keypadReleasePending = true;
        keypadReleaseRemaining = KeypadReleaseFeedbackDuration;
    }

    private void AdvanceKeypadRelease(float deltaTime)
    {
        if (!keypadReleasePending)
            return;

        keypadReleaseRemaining -= Mathf.Max(0f, deltaTime);
        if (keypadReleaseRemaining > 0f)
            return;

        keypadReleasePending = false;
        keypadReleaseRemaining = 0f;
        if (SessionExpired || ExitConfirmationVisible) return;
        if (CurrentSurface == Room2ViewSurface.Keypad)
        {
            GoBack();
            ClearMessage();
            hotspotMap?.TryExitRoom();
        }
    }

    private bool CanProcessRoomUiAction()
    {
        if (SceneEntryInputGuard.IsBlocked) return false;
        if (SessionExpired || ExitConfirmationVisible || roomPointerGestureBlocked || keypadReleasePending)
            return false;
        if (Pointer.current == null)
            return true;
        return !IsPointerBlockedByInventory(Pointer.current.position.ReadValue());
    }

    private bool IsRoomInteractionBlockedForHotspots()
    {
        return SessionExpired || ExitConfirmationVisible || IsFieldModalOpen || roomPointerGestureBlocked || keypadReleasePending;
    }

    private void HandleInventoryItemDragReleased(InventoryItemType itemType, Vector2 screenPosition)
    {
        UseItemOnTargetAtScreenPosition(itemType, screenPosition);
    }

    private void OnDestroy()
    {
        inventory?.UnregisterOutsideNavigation(this);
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
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = null;
        if (message == null) return;
        // Suppress on every output, including an already-created UI, not only during CreateUi.
        message.gameObject.SetActive(false);
        message.text = value ?? string.Empty;
        if (!string.IsNullOrEmpty(value)) messageRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    private System.Collections.IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(InteractionTimingSettings.Current.MessageDuration);
        if (message != null) message.text = string.Empty;
        messageRoutine = null;
    }

    private Room2ActionResult EnlargeLoadedPhoto()
    {
        if (controller == null || !controller.EnlargerWorkspace.CanEnlarge)
        {
            ShowMessage("확대할 사진을 먼저 올려야 한다.");
            return Room2ActionResult.MissingPrerequisite;
        }

        Room2ActionResult result = controller.EnlargeLoadedPhoto();
        Refresh();
        if (result == Room2ActionResult.Success || result == Room2ActionResult.AlreadyComplete)
            ShowMessage(presentationLayers != null ? presentationLayers.ActiveMappingLabel : string.Empty);
        else
            ShowMessage("아직 확대할 수 없다.");
        return result;
    }

    private void ClearMessage()
    {
        ShowMessage(string.Empty);
    }

    private void OpenKeypadEntry()
    {
        keypadPanel?.Open();
        Refresh();
    }

    private void ClearHotspotHighlights()
    {
        navigationSurface?.ClearHighlights();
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

    private static Font CreateRuntimeFont() => GameUiFont.Current;
}
