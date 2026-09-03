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
    CoffeeTable,
    LetterBoard,
    CabinetLock,
    ActivityAlbum,
    DirectionLock,
    InterviewNotice,
    Mirror
}

public sealed class Room3View : MonoBehaviour, IRoom3SceneObjectLayerState, IRoom3EvidenceHost
{
    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;

    private Room3NavigationSurface navigationSurface;
    private Room3InventoryDropFlow inventoryDropFlow;
    private Room3LetterFlow letterFlow;
    private Room3EvidenceFlow evidenceFlow;
    private Room3SceneObjectLayers sceneObjectLayers;
    private Room3GameController controller;
    private InventoryManager inventory;
    private Room3ImageLibrary library;
    private Canvas canvas;
    private RectTransform imageFrame;
    private Image background;
    private Image placeholderPanel;
    private Text placeholderPanelLabel;
    private Text title;
    private Text hintText;
    private Text message;
    private RectTransform backButton;
    private FieldChoiceModal fieldChoiceModal;
    private Image pictureFrameLayer;
    private Text pictureFramePlaceholderLabel;
    private Image sofaCushionLayer;
    private Text sofaCushionPlaceholderLabel;
    private Image tvCabinetLayer;
    private Text tvCabinetPlaceholderLabel;
    private Image magazineLayer;
    private Text magazinePlaceholderLabel;
    private Image letterLLayer;
    private Text letterLPlaceholderLabel;
    private Image letterBLayer;
    private Text letterBPlaceholderLabel;
    private Image letterULayer;
    private Text letterUPlaceholderLabel;
    private Image letterMLayer;
    private Text letterMPlaceholderLabel;
    private Room3CyclingLockPanel<char> cabinetLockPanel;
    private Room3CyclingLockPanel<Room3Direction> directionLockPanel;
    private bool roomPointerGestureBlocked;
    private bool initialized;
    private bool controllerDisposed;

    public Room3ViewSurface CurrentSurface => navigationSurface != null ? navigationSurface.CurrentSurface : Room3ViewSurface.Overview;
    Room3Rules IRoom3SceneObjectLayerState.Rules => controller != null ? controller.Rules : null;
    Room3ImageLibrary IRoom3SceneObjectLayerState.Library => library;
    object IRoom3EvidenceHost.PresentationOwner => this;
    void IRoom3EvidenceHost.Navigate(Room3ViewSurface surface) => Navigate(surface);
    void IRoom3EvidenceHost.ShowMessage(string value) => ShowMessage(value);
    void IRoom3EvidenceHost.CloseFieldModal() => CloseFieldModal();
    void IRoom3EvidenceHost.RefreshView() => Refresh();
    void IRoom3EvidenceHost.RefreshHotspots() => RefreshHotspots();
    public int HistoryDepth => navigationSurface != null ? navigationSurface.HistoryDepth : 0;
    public bool IsInitialized => initialized;
    public Sprite CurrentBackgroundSprite => background != null ? background.sprite : null;
    public bool IsBackgroundPlaceholderVisible => placeholderPanel != null && placeholderPanel.gameObject.activeSelf;
    public bool IsFieldModalOpen => fieldChoiceModal != null && fieldChoiceModal.IsOpen;
    public bool FieldModalBlocksRaycasts => fieldChoiceModal != null && fieldChoiceModal.BlocksRaycasts;
    public string MessageText => message != null ? message.text : string.Empty;
    public string StatusText => MessageText;
    public ItemUseResult LastDragReleaseResult { get; private set; }
    public Room3ItemUseTarget? LastResolvedDragTarget { get; private set; }
    public bool HasAnyHighlightVisible => navigationSurface != null && navigationSurface.HasVisibleHighlight();
    public bool HasBackControl => backButton != null && backButton.gameObject.activeInHierarchy;
    public IReadOnlyList<string> ActiveHotspotIds => navigationSurface != null ? navigationSurface.ActiveHotspotIds : Array.Empty<string>();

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
        letterFlow = new Room3LetterFlow(controller, () => library, fieldChoiceModal, ShowMessage, CloseFieldModal, Refresh, RefreshHotspots);
        letterFlow.BindSourceLayers(
            pictureFrameLayer, pictureFramePlaceholderLabel,
            sofaCushionLayer, sofaCushionPlaceholderLabel,
            tvCabinetLayer, tvCabinetPlaceholderLabel,
            magazineLayer, magazinePlaceholderLabel);
        letterFlow.BindLetterLayers(
            letterLLayer, letterLPlaceholderLabel,
            letterBLayer, letterBPlaceholderLabel,
            letterULayer, letterUPlaceholderLabel,
            letterMLayer, letterMPlaceholderLabel);
        inventoryDropFlow = new Room3InventoryDropFlow(
            controller,
            () => CurrentSurface,
            () => IsFieldModalOpen,
            ContainsScreenPoint,
            ClearHotspotHighlights);
        navigationSurface = new Room3NavigationSurface(
            imageFrame, hintText, IsRoomInteractionBlockedForHotspots, CanProcessRoomUiAction,
            GetDefaultHint, inventoryDropFlow.RegisterTarget);
        RegisterHotspots();
        if (inventory != null)
        {
            inventory.ItemDragReleased += HandleInventoryItemDragReleased;
            inventory.ItemUsed += HandleInventoryItemUsed;
            evidenceFlow.InstallInventoryPresentationPolicy();
        }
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
            RefreshDragTargetAffordances(inventory.DraggedItemType);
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

    public bool ActivateHotspot(string id) => navigationSurface != null && navigationSurface.Activate(id);

    public Button GetHotspotButton(string id) => navigationSurface != null ? navigationSurface.GetButton(id) : null;

    public Button GetBackButton()
    {
        return backButton != null ? backButton.GetComponent<Button>() : null;
    }

    public RectTransform GetHotspotRect(string id) => navigationSurface != null ? navigationSurface.GetRect(id) : null;

    public string GetFieldModalActionLabel(int index)
    {
        return fieldChoiceModal != null ? fieldChoiceModal.GetActionLabel(index) : string.Empty;
    }

    public void InvokeFieldModalAction(int index)
    {
        if (fieldChoiceModal != null)
            fieldChoiceModal.InvokeAction(index);
    }

    public bool IsSourceLayerVisible(Room3LetterSource source) => letterFlow != null && letterFlow.IsSourceLayerVisible(source);

    public bool IsLetterLayerVisible(Room3BoardLetter letter) => letterFlow != null && letterFlow.IsLetterLayerVisible(letter);

    public bool IsLetterBoardTargetActive => inventoryDropFlow != null && inventoryDropFlow.IsTargetActive("LetterBoardDropTarget");
    public IReadOnlyList<char> CurrentCabinetLockValues => controller != null ? controller.Rules.CabinetLockValues : Array.AsReadOnly(new char[0]);
    public bool IsCabinetLockControlActive => controller != null && !controller.Rules.IsCabinetLockRetired && CurrentSurface == Room3ViewSurface.CabinetLock;
    public bool IsCabinetReleaseFeedbackVisible => cabinetLockPanel != null && cabinetLockPanel.IsReleaseFeedbackVisible;
    public bool IsCenterWallUsingUnlockedCabinetArt => CurrentSurface == Room3ViewSurface.CenterWall &&
        controller != null && controller.Rules.IsCabinetUnlocked && library != null && library.cabinetOpen != null &&
        CurrentBackgroundSprite == library.cabinetOpen;
    public bool IsAlbumHotspotAvailable => navigationSurface != null && navigationSurface.IsActive("GoActivityAlbum");
    public bool IsActivityAlbumIdentityVisible => evidenceFlow != null && evidenceFlow.IsActivityAlbumIdentityVisible;
    public bool IsActivityAlbumCutOutVisible => evidenceFlow != null && evidenceFlow.IsActivityAlbumCutOutVisible;
    public string ActivityAlbumEarnedText => evidenceFlow != null ? evidenceFlow.ActivityAlbumEarnedText : string.Empty;
    public string ActivityAlbumCutOutText => evidenceFlow != null ? evidenceFlow.ActivityAlbumCutOutText : string.Empty;
    public bool IsAlbumCutoutTargetActive => inventoryDropFlow != null && inventoryDropFlow.IsTargetActive("ActivityAlbumCutoutDropTarget");
    public bool IsAlbumCutoutTargetHighlighted => IsDragTargetAffordanceVisible("ActivityAlbumCutoutDropTarget");
    public bool IsActivityAlbumUsingPhotoPlacedArt => CurrentSurface == Room3ViewSurface.ActivityAlbum &&
        controller != null && controller.Rules.IsCombinedPhotoPlaced && library != null && library.activityAlbumPhotoPlaced != null &&
        CurrentBackgroundSprite == library.activityAlbumPhotoPlaced;
    public bool IsCompletedPhotoHotspotAvailable => navigationSurface != null && navigationSurface.IsActive("CompletedPhotoHotspot");
    public bool IsCompletedPhotoTextVisible => evidenceFlow != null && evidenceFlow.IsCompletedPhotoTextVisible;
    public bool IsGazeClueVisible => evidenceFlow != null && evidenceFlow.IsGazeClueVisible;
    public string GazeClueText => evidenceFlow != null ? evidenceFlow.GazeClueText : string.Empty;
    public IReadOnlyList<Room3Direction> CurrentDirectionLockValues => controller != null ? controller.Rules.DirectionLockValues : Array.AsReadOnly(new Room3Direction[0]);
    public bool IsDirectionLockControlActive => controller != null && !controller.Rules.IsDirectionLockRetired && CurrentSurface == Room3ViewSurface.DirectionLock;
    public bool IsDrawerReleaseFeedbackVisible => directionLockPanel != null && directionLockPanel.IsReleaseFeedbackVisible;
    public bool IsRightWallUsingDrawerOpenArt => CurrentSurface == Room3ViewSurface.RightWall &&
        controller != null && controller.Rules.IsDrawerUnlocked && library != null && library.drawerOpen != null &&
        CurrentBackgroundSprite == library.drawerOpen;
    public bool IsDirectionNoticeHotspotAvailable => navigationSurface != null && navigationSurface.IsActive("DirectionNoticeHotspot");
    public bool IsInterviewNoticeDateTextVisible => evidenceFlow != null && evidenceFlow.IsInterviewNoticeDateTextVisible;
    public string InterviewNoticeText => evidenceFlow != null ? evidenceFlow.InterviewNoticeText : string.Empty;
    public bool IsTissueFieldLayerVisible => sceneObjectLayers != null && sceneObjectLayers.IsTissueFieldVisible;
    public bool IsTissueUsingUnsuitableRawSprite => sceneObjectLayers != null && sceneObjectLayers.IsTissueUsingUnsuitableRawSprite;
    public bool IsMirrorDirtyPlaceholderVisible => sceneObjectLayers != null && sceneObjectLayers.IsMirrorDirtyPlaceholderVisible;
    public bool IsMirrorCleanedPlaceholderVisible => sceneObjectLayers != null && sceneObjectLayers.IsMirrorCleanedPlaceholderVisible;
    public bool IsMirrorTargetActive => inventoryDropFlow != null && inventoryDropFlow.IsTargetActive("MirrorCleaningDropTarget");
    public bool IsMirrorTargetHighlighted => IsDragTargetAffordanceVisible("MirrorCleaningDropTarget");
    public bool IsMirrorEvidenceHotspotAvailable => navigationSurface != null && navigationSurface.IsActive("MirrorEvidenceHotspot");
    public bool IsMirrorEvidenceTextVisible => evidenceFlow != null && evidenceFlow.IsMirrorEvidenceTextVisible;
    public string MirrorEvidenceText => evidenceFlow != null ? evidenceFlow.MirrorEvidenceText : string.Empty;
    public bool IsFaceMatchTextVisible => evidenceFlow != null && evidenceFlow.IsFaceMatchTextVisible;
    public string FaceMatchText => evidenceFlow != null ? evidenceFlow.FaceMatchText : string.Empty;
    public bool IsDragTargetAffordanceVisible(string id)
    {
        return inventoryDropFlow != null && inventoryDropFlow.IsAffordanceVisible(id);
    }

    public void RefreshDragTargetAffordancesForTesting(InventoryItemType itemType)
    {
        RefreshDragTargetAffordances(itemType);
    }

    public Button GetCabinetLockPreviousButton(int positionIndex) => cabinetLockPanel != null ? cabinetLockPanel.GetPreviousButton(positionIndex) : null;
    public Button GetCabinetLockNextButton(int positionIndex) => cabinetLockPanel != null ? cabinetLockPanel.GetNextButton(positionIndex) : null;
    public string GetCabinetLockRenderedValue(int positionIndex) => cabinetLockPanel != null ? cabinetLockPanel.GetRenderedValue(positionIndex) : string.Empty;
    public Button GetDirectionLockPreviousButton(int positionIndex) => directionLockPanel != null ? directionLockPanel.GetPreviousButton(positionIndex) : null;
    public Button GetDirectionLockNextButton(int positionIndex) => directionLockPanel != null ? directionLockPanel.GetNextButton(positionIndex) : null;
    public string GetDirectionLockRenderedValue(int positionIndex) => directionLockPanel != null ? directionLockPanel.GetRenderedValue(positionIndex) : string.Empty;
    public bool IsCabinetLockPositionControlActive(int positionIndex)
    {
        return cabinetLockPanel != null && cabinetLockPanel.IsPositionControlActive(positionIndex);
    }

    public bool IsDirectionLockPositionControlActive(int positionIndex)
    {
        return directionLockPanel != null && directionLockPanel.IsPositionControlActive(positionIndex);
    }

    public Sprite CurrentLetterBoardSprite => letterFlow != null ? letterFlow.GetBoardSprite() : null;
    public string BoardProgressText => letterFlow != null ? letterFlow.GetBoardProgressText() : string.Empty;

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
        roomPointerGestureBlocked = false;
        RefreshHotspots();
        return LastDragReleaseResult;
    }

    public void Refresh()
    {
        if (background == null)
            return;

        Sprite sprite = GetBackgroundForCurrentSurface();
        background.sprite = sprite;
        background.color = sprite != null ? Color.white : new Color(.028f, .025f, .032f, 1f);
        background.preserveAspect = sprite != null;
        if (placeholderPanel != null)
            placeholderPanel.gameObject.SetActive(sprite == null);
        if (placeholderPanelLabel != null)
            placeholderPanelLabel.text = CurrentSurface == Room3ViewSurface.LetterBoard ? "중앙 글자판 임시 placeholder" : "임시 배경 placeholder";
        title.text = GetTitle(CurrentSurface);
        hintText.text = CurrentSurface == Room3ViewSurface.ActivityAlbum && controller != null && controller.Rules.IsAlbumInspected
            ? "확인한 활동 기록과 빈 사진 자리를 다시 살펴볼 수 있다."
            : GetDefaultHint(CurrentSurface);
        RefreshLayers();
        RefreshCabinetLockControls();
        RefreshDirectionLockControls();
        evidenceFlow?.Refresh(CurrentSurface);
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
        placeholderPanelLabel = CreateText(placeholderPanel.rectTransform, "Label", "임시 배경 placeholder", 34,
            TextAnchor.MiddleCenter, new Color(.94f, .78f, .42f, 1f), font);
        Stretch(placeholderPanelLabel.rectTransform, 8f);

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

        CreateLetterLayers(font);
        sceneObjectLayers = new Room3SceneObjectLayers(imageFrame, font, this);
        CreateCabinetLockControls(font);
        CreateDirectionLockControls(font);
        fieldChoiceModal = new FieldChoiceModal(imageFrame, font);
        evidenceFlow = new Room3EvidenceFlow(controller, inventory, fieldChoiceModal, this);
        evidenceFlow.CreateOverlays(imageFrame, font);
    }

    private void CreateLetterLayers(Font font)
    {
        pictureFrameLayer = CreateObjectLayer("PictureFrameLayer", 210f, 170f, 270f, 235f, "액자", font, out pictureFramePlaceholderLabel);
        sofaCushionLayer = CreateObjectLayer("SofaCushionLayer", 785f, 610f, 350f, 190f, "소파 쿠션", font, out sofaCushionPlaceholderLabel);
        tvCabinetLayer = CreateObjectLayer("TvCabinetLayer", 640f, 555f, 360f, 245f, "열린 TV장", font, out tvCabinetPlaceholderLabel);
        magazineLayer = CreateObjectLayer("MagazineLayer", 560f, 480f, 390f, 245f, "잡지", font, out magazinePlaceholderLabel);
        letterLLayer = CreateObjectLayer("LetterLLayer", 285f, 245f, 130f, 120f, "글자 L", font, out letterLPlaceholderLabel);
        letterBLayer = CreateObjectLayer("LetterBLayer", 785f, 650f, 120f, 105f, "글자 B", font, out letterBPlaceholderLabel);
        letterULayer = CreateObjectLayer("LetterULayer", 925f, 640f, 125f, 115f, "글자 U", font, out letterUPlaceholderLabel);
        letterMLayer = CreateObjectLayer("LetterMLayer", 705f, 565f, 125f, 115f, "글자 M", font, out letterMPlaceholderLabel);
    }

    private Image CreateObjectLayer(string name, float x, float y, float width, float height, string label, Font font, out Text placeholderLabel)
    {
        Image image = CreateImage(imageFrame, name, Color.white, false);
        Stretch(image.rectTransform);
        image.gameObject.SetActive(false);

        Image placeholder = CreateImage(imageFrame, name + "Placeholder", new Color(.11f, .075f, .035f, .72f), false);
        SetPixelRect(placeholder.rectTransform, x, y, width, height);
        placeholderLabel = CreateText(placeholder.rectTransform, "Label", label, 21, TextAnchor.MiddleCenter,
            new Color(.98f, .86f, .46f, 1f), font);
        Stretch(placeholderLabel.rectTransform, 4f);
        placeholder.gameObject.SetActive(false);
        return image;
    }

    private void CreateCabinetLockControls(Font font)
    {
        cabinetLockPanel = new Room3CyclingLockPanel<char>(
            imageFrame,
            font,
            "CabinetLock",
            "CabinetReleaseFeedback",
            "장식장 자물쇠가 풀렸다.",
            Room3CabinetLockPresentation.Format,
            CycleCabinetLockFromButton);
    }

    private void CreateDirectionLockControls(Font font)
    {
        directionLockPanel = new Room3CyclingLockPanel<Room3Direction>(
            imageFrame,
            font,
            "DirectionLock",
            "DrawerReleaseFeedback",
            "서랍 자물쇠가 풀렸다.",
            Room3DirectionLockPresentation.Format,
            CycleDirectionLockFromButton);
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
        AddHotspot(Room3ViewSurface.LetterBoard, "LetterBoardToCenter", 600f, 830f, 330f, 130f, "가운데 벽으로 돌아간다", () => Navigate(Room3ViewSurface.CenterWall));
        AddHotspot(Room3ViewSurface.CabinetLock, "CabinetLockToCenter", 600f, 830f, 330f, 130f, "가운데 벽으로 돌아간다", () => Navigate(Room3ViewSurface.CenterWall));
        AddHotspot(Room3ViewSurface.ActivityAlbum, "ActivityAlbumToCenter", 600f, 830f, 330f, 130f, "가운데 벽으로 돌아간다", () => Navigate(Room3ViewSurface.CenterWall));
        AddHotspot(Room3ViewSurface.DirectionLock, "DirectionLockToRight", 600f, 830f, 330f, 130f, "오른쪽 벽으로 돌아간다", () => Navigate(Room3ViewSurface.RightWall));
        AddHotspot(Room3ViewSurface.InterviewNotice, "InterviewNoticeToRight", 600f, 830f, 330f, 130f, "오른쪽 벽으로 돌아간다", () => Navigate(Room3ViewSurface.RightWall));
        AddHotspot(Room3ViewSurface.Mirror, "MirrorToLeft", 600f, 830f, 330f, 130f, "왼쪽 벽으로 돌아간다", () => Navigate(Room3ViewSurface.LeftWall));

        AddHotspot(Room3ViewSurface.LeftWall, "PictureFrameSource", 210f, 170f, 270f, 235f, "액자를 살핀다", () => letterFlow.OpenSourceModal(Room3LetterSource.PictureFrame));
        AddHotspot(Room3ViewSurface.LeftWall, "GoMirror", 520f, 115f, 470f, 460f, "먼지가 낀 거울을 자세히 본다", () => Navigate(Room3ViewSurface.Mirror));
        AddHotspot(Room3ViewSurface.LeftWall, "SofaCushionSource", 785f, 610f, 350f, 190f, "소파 쿠션을 살핀다", () => letterFlow.OpenSourceModal(Room3LetterSource.SofaCushion));
        AddHotspot(Room3ViewSurface.RightWall, "TvCabinetSource", 640f, 555f, 360f, 245f, "TV장 칸을 살핀다", () => letterFlow.OpenSourceModal(Room3LetterSource.TvCabinetCompartment));
        AddHotspot(Room3ViewSurface.RightWall, "GoDirectionLock", 235f, 475f, 330f, 240f, "서랍 자물쇠를 살핀다", () => Navigate(Room3ViewSurface.DirectionLock), () => controller != null && !controller.Rules.IsDirectionLockRetired);
        AddHotspot(Room3ViewSurface.RightWall, "DirectionNoticeHotspot", 260f, 430f, 380f, 230f, "열린 서랍 안의 종이를 살핀다", () => evidenceFlow.OpenNoticeModalOrSurface(), () => controller != null && controller.Rules.IsDrawerUnlocked && !controller.Rules.IsNoticeAcquired);
        AddHotspot(Room3ViewSurface.RightWall, "InterviewNoticeReinspect", 260f, 430f, 380f, 230f, "획득한 통지서를 다시 읽는다", () => evidenceFlow.OpenInterviewNoticeFromRoom(), () => controller != null && controller.Rules.IsDrawerUnlocked && controller.Rules.IsNoticeAcquired);
        AddHotspot(Room3ViewSurface.CoffeeTable, "MagazineSource", 560f, 480f, 390f, 245f, "잡지를 살핀다", () => letterFlow.OpenSourceModal(Room3LetterSource.CoffeeTableMagazine));
        AddHotspot(Room3ViewSurface.CoffeeTable, "TissueHotspot", 900f, 470f, 160f, 105f, "테이블 위 깨끗한 휴지를 살핀다", () => evidenceFlow.OpenTissueModal(), () => controller != null && !controller.Rules.IsTissueAcquired);
        AddHotspot(Room3ViewSurface.LeftWall, "LetterLHotspot", 285f, 245f, 130f, 120f, "드러난 L 글자를 살핀다", () => letterFlow.OpenLetterModal(Room3LetterSource.PictureFrame), () => letterFlow.IsCollectibleLetterVisible(Room3LetterSource.PictureFrame));
        AddHotspot(Room3ViewSurface.RightWall, "LetterBHotspot", 785f, 650f, 120f, 105f, "드러난 B 글자를 살핀다", () => letterFlow.OpenLetterModal(Room3LetterSource.TvCabinetCompartment), () => letterFlow.IsCollectibleLetterVisible(Room3LetterSource.TvCabinetCompartment));
        AddHotspot(Room3ViewSurface.LeftWall, "LetterUHotspot", 925f, 640f, 125f, 115f, "드러난 U 글자를 살핀다", () => letterFlow.OpenLetterModal(Room3LetterSource.SofaCushion), () => letterFlow.IsCollectibleLetterVisible(Room3LetterSource.SofaCushion));
        AddHotspot(Room3ViewSurface.CoffeeTable, "LetterMHotspot", 705f, 565f, 125f, 115f, "드러난 M 글자를 살핀다", () => letterFlow.OpenLetterModal(Room3LetterSource.CoffeeTableMagazine), () => letterFlow.IsCollectibleLetterVisible(Room3LetterSource.CoffeeTableMagazine));

        AddHotspot(Room3ViewSurface.CenterWall, "GoLetterBoard", 585f, 215f, 365f, 250f, "중앙 글자판을 자세히 본다", () => Navigate(Room3ViewSurface.LetterBoard));
        AddHotspot(Room3ViewSurface.CenterWall, "GoCabinetLock", 890f, 420f, 340f, 315f, "장식장 자물쇠를 살핀다", () => Navigate(Room3ViewSurface.CabinetLock), () => controller != null && !controller.Rules.IsCabinetLockRetired);
        AddHotspot(Room3ViewSurface.CenterWall, "GoActivityAlbum", 850f, 330f, 390f, 360f, "열린 장식장 속 활동 앨범을 본다", () => Navigate(Room3ViewSurface.ActivityAlbum), () => controller != null && controller.Rules.IsCabinetUnlocked);
        AddHotspot(Room3ViewSurface.LetterBoard, "LetterBoardDropTarget", 388f, 242f, 760f, 430f, "글자 아이템을 순서대로 끌어 놓는다", () => ShowMessage("A는 고정되어 있다. 빈칸은 순서대로 채워야 한다."));
        AddHotspot(Room3ViewSurface.ActivityAlbum, "ActivityAlbumInvestigation", 338f, 212f, 860f, 520f, "활동 앨범의 내용을 자세히 살핀다", () => evidenceFlow.OpenActivityAlbumModal(), () => controller != null && controller.Rules.IsCabinetUnlocked);
        AddHotspot(Room3ViewSurface.ActivityAlbum, "ActivityAlbumCutoutDropTarget", 430f, 505f, 676f, 112f, "완성한 오래된 사진을 빈 자리에 끼운다", () => ShowMessage("빈 사진 자리다. 맞는 사진을 끌어 놓아야 한다."), () => controller != null && controller.Rules.IsCutOutDiscovered && !controller.Rules.IsCombinedPhotoPlaced);
        AddHotspot(Room3ViewSurface.ActivityAlbum, "CompletedPhotoHotspot", 360f, 482f, 816f, 118f, "끼워 넣은 단체 사진을 자세히 본다", () => evidenceFlow.OpenCompletedPhotoModal(), () => controller != null && controller.Rules.IsCombinedPhotoPlaced);
        AddHotspot(Room3ViewSurface.Mirror, "MirrorCleaningDropTarget", 468f, 132f, 600f, 560f, "깨끗한 휴지로 거울을 닦는다", () => ShowMessage("먼지와 얼룩 때문에 얼굴을 알아보기 어렵다."), () => controller != null && !controller.Rules.IsMirrorCleaned);
        AddHotspot(Room3ViewSurface.Mirror, "MirrorEvidenceHotspot", 468f, 132f, 600f, 560f, "거울 표면을 자세히 확인한다", () => evidenceFlow.OpenMirrorModal());
    }

    private void AddHotspot(Room3ViewSurface surface, string id, float x, float y, float width, float height, string hint, Action action, Func<bool> enabled = null)
    {
        navigationSurface.Register(surface, id, x, y, width, height, hint, action, enabled);
    }

    private void Navigate(Room3ViewSurface surface, bool remember)
    {
        CloseFieldModalWithoutRefresh();
        navigationSurface.Navigate(surface, remember);
        Refresh();
    }

    private bool GoBack()
    {
        if (navigationSurface == null || !navigationSurface.CanGoBack)
            return false;

        CloseFieldModalWithoutRefresh();
        bool moved = navigationSurface.GoBack();
        Refresh();
        return moved;
    }

    private void RefreshLayers()
    {
        letterFlow?.RefreshLayers(CurrentSurface);
        sceneObjectLayers?.Refresh();
    }

    private void RefreshCabinetLockControls()
    {
        bool onLockSurface = CurrentSurface == Room3ViewSurface.CabinetLock;
        bool active = controller != null && !controller.Rules.IsCabinetLockRetired;
        cabinetLockPanel?.Refresh(onLockSurface, active, controller != null ? controller.Rules.CabinetLockValues : null);
    }

    private void RefreshDirectionLockControls()
    {
        bool onLockSurface = CurrentSurface == Room3ViewSurface.DirectionLock;
        bool active = controller != null && !controller.Rules.IsDirectionLockRetired;
        directionLockPanel?.Refresh(onLockSurface, active, controller != null ? controller.Rules.DirectionLockValues : null);
    }

    private void RefreshHotspots()
    {
        navigationSurface?.Refresh();
        if (backButton != null)
            backButton.gameObject.SetActive(navigationSurface != null && navigationSurface.CanGoBack && !IsFieldModalOpen);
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

    private void RefreshDragTargetAffordances(InventoryItemType itemType)
    {
        inventoryDropFlow?.RefreshAffordances(itemType);
    }

    private bool ContainsScreenPoint(RectTransform rect, Vector2 screenPosition)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(
            rect, screenPosition, canvas != null ? canvas.worldCamera : null);
    }

    private void HandleInventoryItemDragReleased(InventoryItemType itemType, Vector2 screenPosition)
    {
        roomPointerGestureBlocked = true;
        ClearHotspotHighlights();
        Room3InventoryDropOutcome outcome = inventoryDropFlow.HandleRelease(itemType, screenPosition);
        LastResolvedDragTarget = outcome.Target;
        LastDragReleaseResult = outcome.Result;
        ShowMessage(outcome.Message);
        Refresh();
    }

    private void CycleCabinetLockFromButton(int positionIndex, int delta)
    {
        if (controller == null || controller.Rules.IsCabinetLockRetired)
            return;

        CyclingLockStepResult result = controller.CycleCabinetLock(positionIndex, delta);
        if (result.UnlockedNow)
        {
            cabinetLockPanel?.ShowReleaseFeedback();
            ShowMessage("장식장 자물쇠가 풀렸다.");
        }
        else if (result.Status == CyclingLockStepStatus.Changed)
        {
            ShowMessage("자물쇠 글자판을 한 칸 돌렸다.");
        }
        else if (result.Status == CyclingLockStepStatus.Retired)
        {
            ShowMessage("이미 풀린 자물쇠다.");
        }
        Refresh();
    }

    private void CycleDirectionLockFromButton(int positionIndex, int delta)
    {
        if (controller == null || controller.Rules.IsDirectionLockRetired)
            return;

        CyclingLockStepResult result = controller.CycleDirectionLock(positionIndex, delta);
        if (result.UnlockedNow)
        {
            directionLockPanel?.ShowReleaseFeedback();
            ShowMessage("서랍 자물쇠가 풀렸다.");
        }
        else if (result.Status == CyclingLockStepStatus.Changed)
        {
            ShowMessage("자물쇠 방향판을 한 칸 돌렸다.");
        }
        else if (result.Status == CyclingLockStepStatus.Retired)
        {
            ShowMessage("이미 풀린 자물쇠다.");
        }
        Refresh();
    }

    private void ClearHotspotHighlights()
    {
        navigationSurface?.ClearHighlights();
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

    private Sprite GetBackgroundForCurrentSurface()
    {
        if (CurrentSurface == Room3ViewSurface.CenterWall && controller != null && controller.Rules.IsCabinetUnlocked && library != null)
            return library.cabinetOpen;
        if (CurrentSurface == Room3ViewSurface.CabinetLock && library != null)
            return library.cabinetLetterLockBlank;
        if (CurrentSurface == Room3ViewSurface.DirectionLock && library != null)
            return library.directionLockBlank;
        if (CurrentSurface == Room3ViewSurface.InterviewNotice && library != null)
            return library.studentInterviewNotice;
        if (CurrentSurface == Room3ViewSurface.Mirror && controller != null && controller.Rules.IsMirrorCleaned && library != null)
            return library.cleanMirror;
        if (CurrentSurface == Room3ViewSurface.ActivityAlbum && library != null)
            return controller != null && controller.Rules.IsCombinedPhotoPlaced ? library.activityAlbumPhotoPlaced : library.activityAlbumEmpty;
        if (CurrentSurface == Room3ViewSurface.LeftWall && library != null && library.leftWallWithoutInteractables != null)
            return library.leftWallWithoutInteractables;
        if (CurrentSurface == Room3ViewSurface.RightWall && controller != null && library != null &&
            controller.Rules.IsDrawerUnlocked && library.drawerOpen != null)
            return library.drawerOpen;
        if (CurrentSurface == Room3ViewSurface.RightWall && controller != null && library != null &&
            controller.Rules.IsSourceOpened(Room3LetterSource.TvCabinetCompartment) && library.rightWallTvCabinetOpen != null)
            return library.rightWallTvCabinetOpen;
        if (CurrentSurface == Room3ViewSurface.LetterBoard)
            return letterFlow != null ? letterFlow.GetBoardSprite() : null;
        return library != null ? library.BaseSurfaceFor(CurrentSurface) : null;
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
            case Room3ViewSurface.LetterBoard: return "중앙 글자판";
            case Room3ViewSurface.CabinetLock: return "장식장 자물쇠";
            case Room3ViewSurface.ActivityAlbum: return "활동 앨범";
            case Room3ViewSurface.DirectionLock: return "서랍 방향 자물쇠";
            case Room3ViewSurface.InterviewNotice: return "학생 면담 통지서";
            case Room3ViewSurface.Mirror: return "거울";
            default: return string.Empty;
        }
    }

    private string GetDefaultHint(Room3ViewSurface surface)
    {
        switch (surface)
        {
            case Room3ViewSurface.Overview: return "살펴볼 곳을 고르자.";
            case Room3ViewSurface.LeftWall: return "액자와 소파가 놓인 벽이다.";
            case Room3ViewSurface.CenterWall: return "글자판과 잠긴 장식장이 보인다.";
            case Room3ViewSurface.RightWall: return "TV장과 서랍, 달력이 보인다.";
            case Room3ViewSurface.CoffeeTable: return "잡지와 작은 물건들이 놓여 있다.";
            case Room3ViewSurface.LetterBoard: return "고정된 A 뒤의 빈칸을 알맞은 순서로 채우자.";
            case Room3ViewSurface.CabinetLock: return "다섯 칸을 각각 앞뒤 버튼으로 돌릴 수 있다.";
            case Room3ViewSurface.ActivityAlbum: return "장식장 안에서 꺼낸 낡은 활동 앨범이다.";
            case Room3ViewSurface.DirectionLock: return "다섯 칸을 각각 앞뒤 버튼으로 돌릴 수 있다.";
            case Room3ViewSurface.InterviewNotice: return "작성일과 실제 면담일이 구분되어 적혀 있다.";
            case Room3ViewSurface.Mirror:
                return controller != null && controller.Rules.IsMirrorCleaned
                    ? "닦인 거울 표면을 자세히 확인할 수 있다."
                    : "거울은 먼지와 얼룩에 가려져 있다.";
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

    private void HandleInventoryItemUsed(InventoryItemType itemType)
    {
        if (this == null)
            return;

        evidenceFlow?.HandleInventoryItemUsed(itemType);
    }

    private void OnDestroy()
    {
        CleanupRoom3LifetimeBindings();
    }

    private void CleanupRoom3LifetimeBindings()
    {
        if (inventory != null)
        {
            inventory.ItemDragReleased -= HandleInventoryItemDragReleased;
            inventory.ItemUsed -= HandleInventoryItemUsed;
        }
        evidenceFlow?.ClearInventoryPresentationPolicy();
        if (!controllerDisposed && controller != null)
        {
            controller.Dispose();
            controllerDisposed = true;
        }
    }
}
