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
    private InventoryDragTargetResolver<InventoryItemType, RectTransform, Room3ItemUseTarget> dragTargetResolver;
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
    private Image tissueFieldLayer;
    private Text tissueFieldPlaceholderLabel;
    private Image noticeFieldLayer;
    private Text noticeFieldPlaceholderLabel;
    private Image mirrorStateLayer;
    private Text mirrorStatePlaceholderLabel;
    private readonly Text[] cabinetLockValueLabels = new Text[5];
    private readonly Button[] cabinetLockPreviousButtons = new Button[5];
    private readonly Button[] cabinetLockNextButtons = new Button[5];
    private readonly Text[] directionLockValueLabels = new Text[5];
    private readonly Button[] directionLockPreviousButtons = new Button[5];
    private readonly Button[] directionLockNextButtons = new Button[5];
    private Text cabinetReleaseFeedback;
    private Text drawerReleaseFeedback;
    private Text activityAlbumEarnedText;
    private Text activityAlbumCutoutText;
    private Text completedPhotoText;
    private Text gazeClueText;
    private Text interviewNoticeText;
    private Text mirrorEvidenceText;
    private Text faceMatchText;
    private bool cabinetReleaseFeedbackVisible;
    private bool drawerReleaseFeedbackVisible;
    private bool ownsNoticePresentationOverride;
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
    public Room3ItemUseTarget? LastResolvedDragTarget { get; private set; }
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
        dragTargetResolver = new InventoryDragTargetResolver<InventoryItemType, RectTransform, Room3ItemUseTarget>();
        RegisterHotspots();
        if (inventory != null)
        {
            inventory.ItemDragReleased += HandleInventoryItemDragReleased;
            inventory.ItemUsed += HandleInventoryItemUsed;
            InstallRoom3InventoryPresentationPolicy();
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

    public string GetFieldModalActionLabel(int index)
    {
        return fieldChoiceModal != null ? fieldChoiceModal.GetActionLabel(index) : string.Empty;
    }

    public void InvokeFieldModalAction(int index)
    {
        if (fieldChoiceModal != null)
            fieldChoiceModal.InvokeAction(index);
    }

    public bool IsSourceLayerVisible(Room3LetterSource source)
    {
        switch (source)
        {
            case Room3LetterSource.PictureFrame: return IsLayerOrPlaceholderVisible(pictureFrameLayer, pictureFramePlaceholderLabel);
            case Room3LetterSource.SofaCushion: return IsLayerOrPlaceholderVisible(sofaCushionLayer, sofaCushionPlaceholderLabel);
            case Room3LetterSource.TvCabinetCompartment: return IsLayerOrPlaceholderVisible(tvCabinetLayer, tvCabinetPlaceholderLabel);
            case Room3LetterSource.CoffeeTableMagazine: return IsLayerOrPlaceholderVisible(magazineLayer, magazinePlaceholderLabel);
            default: return false;
        }
    }

    public bool IsLetterLayerVisible(Room3BoardLetter letter)
    {
        switch (letter)
        {
            case Room3BoardLetter.L: return IsLayerOrPlaceholderVisible(letterLLayer, letterLPlaceholderLabel);
            case Room3BoardLetter.B: return IsLayerOrPlaceholderVisible(letterBLayer, letterBPlaceholderLabel);
            case Room3BoardLetter.U: return IsLayerOrPlaceholderVisible(letterULayer, letterUPlaceholderLabel);
            case Room3BoardLetter.M: return IsLayerOrPlaceholderVisible(letterMLayer, letterMPlaceholderLabel);
            default: return false;
        }
    }

    public bool IsLetterBoardTargetActive => dragTargetResolver != null && dragTargetResolver.ContainsActiveTarget(_ => true);
    public IReadOnlyList<char> CurrentCabinetLockValues => controller != null ? controller.Rules.CabinetLockValues : Array.AsReadOnly(new char[0]);
    public bool IsCabinetLockControlActive => controller != null && !controller.Rules.IsCabinetLockRetired && CurrentSurface == Room3ViewSurface.CabinetLock;
    public bool IsCabinetReleaseFeedbackVisible => cabinetReleaseFeedbackVisible;
    public bool IsCenterWallUsingUnlockedCabinetArt => CurrentSurface == Room3ViewSurface.CenterWall &&
        controller != null && controller.Rules.IsCabinetUnlocked && library != null && library.cabinetOpen != null &&
        CurrentBackgroundSprite == library.cabinetOpen;
    public bool IsAlbumHotspotAvailable => FindHotspot("GoActivityAlbum") != null && IsHotspotActive(FindHotspot("GoActivityAlbum"));
    public bool IsActivityAlbumIdentityVisible => activityAlbumEarnedText != null && activityAlbumEarnedText.gameObject.activeSelf;
    public bool IsActivityAlbumCutOutVisible => activityAlbumCutoutText != null && activityAlbumCutoutText.gameObject.activeSelf;
    public string ActivityAlbumEarnedText => activityAlbumEarnedText != null && activityAlbumEarnedText.gameObject.activeSelf ? activityAlbumEarnedText.text : string.Empty;
    public string ActivityAlbumCutOutText => activityAlbumCutoutText != null && activityAlbumCutoutText.gameObject.activeSelf ? activityAlbumCutoutText.text : string.Empty;
    public bool IsAlbumCutoutTargetActive => dragTargetResolver != null && CurrentSurface == Room3ViewSurface.ActivityAlbum &&
        dragTargetResolver.ContainsActiveTarget(bounds => ReferenceEquals(bounds, GetHotspotRect("ActivityAlbumCutoutDropTarget")));
    public bool IsAlbumCutoutTargetHighlighted => IsDragTargetAffordanceVisible("ActivityAlbumCutoutDropTarget");
    public bool IsActivityAlbumUsingPhotoPlacedArt => CurrentSurface == Room3ViewSurface.ActivityAlbum &&
        controller != null && controller.Rules.IsCombinedPhotoPlaced && library != null && library.activityAlbumPhotoPlaced != null &&
        CurrentBackgroundSprite == library.activityAlbumPhotoPlaced;
    public bool IsCompletedPhotoHotspotAvailable => FindHotspot("CompletedPhotoHotspot") != null && IsHotspotActive(FindHotspot("CompletedPhotoHotspot"));
    public bool IsCompletedPhotoTextVisible => completedPhotoText != null && completedPhotoText.gameObject.activeSelf;
    public bool IsGazeClueVisible => gazeClueText != null && gazeClueText.gameObject.activeSelf;
    public string GazeClueText => gazeClueText != null && gazeClueText.gameObject.activeSelf ? gazeClueText.text : string.Empty;
    public IReadOnlyList<Room3Direction> CurrentDirectionLockValues => controller != null ? controller.Rules.DirectionLockValues : Array.AsReadOnly(new Room3Direction[0]);
    public bool IsDirectionLockControlActive => controller != null && !controller.Rules.IsDirectionLockRetired && CurrentSurface == Room3ViewSurface.DirectionLock;
    public bool IsDrawerReleaseFeedbackVisible => drawerReleaseFeedbackVisible;
    public bool IsRightWallUsingDrawerOpenArt => CurrentSurface == Room3ViewSurface.RightWall &&
        controller != null && controller.Rules.IsDrawerUnlocked && library != null && library.drawerOpen != null &&
        CurrentBackgroundSprite == library.drawerOpen;
    public bool IsDirectionNoticeHotspotAvailable => FindHotspot("DirectionNoticeHotspot") != null && IsHotspotActive(FindHotspot("DirectionNoticeHotspot"));
    public bool IsInterviewNoticeDateTextVisible => interviewNoticeText != null && interviewNoticeText.gameObject.activeSelf && interviewNoticeText.text.Contains("실제 면담일: 2019-05-20");
    public string InterviewNoticeText => interviewNoticeText != null && interviewNoticeText.gameObject.activeSelf ? interviewNoticeText.text : string.Empty;
    public bool IsTissueFieldLayerVisible => IsLayerOrPlaceholderVisible(tissueFieldLayer, tissueFieldPlaceholderLabel);
    public bool IsTissueUsingUnsuitableRawSprite => tissueFieldLayer != null && library != null && library.tissueRawWhiteBackgroundReference != null && ReferenceEquals(tissueFieldLayer.sprite, library.tissueRawWhiteBackgroundReference);
    public bool IsMirrorDirtyPlaceholderVisible => CurrentSurface == Room3ViewSurface.Mirror && mirrorStatePlaceholderLabel != null && mirrorStatePlaceholderLabel.transform.parent.gameObject.activeSelf && controller != null && !controller.Rules.IsMirrorCleaned;
    public bool IsMirrorCleanedPlaceholderVisible => CurrentSurface == Room3ViewSurface.Mirror && mirrorStatePlaceholderLabel != null && mirrorStatePlaceholderLabel.transform.parent.gameObject.activeSelf && controller != null && controller.Rules.IsMirrorCleaned;
    public bool IsMirrorTargetActive => dragTargetResolver != null && CurrentSurface == Room3ViewSurface.Mirror &&
        dragTargetResolver.ContainsActiveTarget(bounds => ReferenceEquals(bounds, GetHotspotRect("MirrorCleaningDropTarget")));
    public bool IsMirrorTargetHighlighted => IsDragTargetAffordanceVisible("MirrorCleaningDropTarget");
    public bool IsMirrorEvidenceHotspotAvailable => FindHotspot("MirrorEvidenceHotspot") != null && IsHotspotActive(FindHotspot("MirrorEvidenceHotspot"));
    public bool IsMirrorEvidenceTextVisible => mirrorEvidenceText != null && mirrorEvidenceText.gameObject.activeSelf;
    public string MirrorEvidenceText => mirrorEvidenceText != null && mirrorEvidenceText.gameObject.activeSelf ? mirrorEvidenceText.text : string.Empty;
    public bool IsFaceMatchTextVisible => faceMatchText != null && faceMatchText.gameObject.activeSelf;
    public string FaceMatchText => faceMatchText != null && faceMatchText.gameObject.activeSelf ? faceMatchText.text : string.Empty;
    public bool IsDragTargetAffordanceVisible(string id)
    {
        Hotspot hotspot = FindHotspot(id);
        return hotspot != null && hotspot.highlight.color.a >= .4f;
    }

    public void RefreshDragTargetAffordancesForTesting(InventoryItemType itemType)
    {
        RefreshDragTargetAffordances(itemType);
    }

    public Button GetCabinetLockPreviousButton(int positionIndex) => IsValidLockPosition(positionIndex) ? cabinetLockPreviousButtons[positionIndex] : null;
    public Button GetCabinetLockNextButton(int positionIndex) => IsValidLockPosition(positionIndex) ? cabinetLockNextButtons[positionIndex] : null;
    public string GetCabinetLockRenderedValue(int positionIndex) => IsValidLockPosition(positionIndex) && cabinetLockValueLabels[positionIndex] != null ? cabinetLockValueLabels[positionIndex].text : string.Empty;
    public Button GetDirectionLockPreviousButton(int positionIndex) => IsValidLockPosition(positionIndex) ? directionLockPreviousButtons[positionIndex] : null;
    public Button GetDirectionLockNextButton(int positionIndex) => IsValidLockPosition(positionIndex) ? directionLockNextButtons[positionIndex] : null;
    public string GetDirectionLockRenderedValue(int positionIndex) => IsValidLockPosition(positionIndex) && directionLockValueLabels[positionIndex] != null ? directionLockValueLabels[positionIndex].text : string.Empty;
    public bool IsCabinetLockPositionControlActive(int positionIndex)
    {
        Button previous = GetCabinetLockPreviousButton(positionIndex);
        Button next = GetCabinetLockNextButton(positionIndex);
        return IsCabinetLockControlActive && previous != null && next != null && previous.interactable && next.interactable;
    }

    public bool IsDirectionLockPositionControlActive(int positionIndex)
    {
        Button previous = GetDirectionLockPreviousButton(positionIndex);
        Button next = GetDirectionLockNextButton(positionIndex);
        return IsDirectionLockControlActive && previous != null && next != null && previous.interactable && next.interactable;
    }

    public Sprite CurrentLetterBoardSprite => GetLetterBoardSprite();
    public string BoardProgressText => GetBoardProgressText();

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
        RefreshActivityAlbumOverlays();
        RefreshInterviewNoticeOverlay();
        RefreshMirrorOverlays();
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

        CreateStateAndLetterLayers(font);
        CreateCabinetLockControls(font);
        CreateDirectionLockControls(font);
        CreateActivityAlbumOverlays(font);
        CreateInterviewNoticeOverlay(font);
        CreateMirrorOverlays(font);
        fieldChoiceModal = new FieldChoiceModal(imageFrame, font);
    }

    private void CreateStateAndLetterLayers(Font font)
    {
        pictureFrameLayer = CreateObjectLayer("PictureFrameLayer", 210f, 170f, 270f, 235f, "액자", font, out pictureFramePlaceholderLabel);
        sofaCushionLayer = CreateObjectLayer("SofaCushionLayer", 785f, 610f, 350f, 190f, "소파 쿠션", font, out sofaCushionPlaceholderLabel);
        tvCabinetLayer = CreateObjectLayer("TvCabinetLayer", 640f, 555f, 360f, 245f, "열린 TV장", font, out tvCabinetPlaceholderLabel);
        magazineLayer = CreateObjectLayer("MagazineLayer", 560f, 480f, 390f, 245f, "잡지", font, out magazinePlaceholderLabel);
        letterLLayer = CreateObjectLayer("LetterLLayer", 285f, 245f, 130f, 120f, "글자 L", font, out letterLPlaceholderLabel);
        letterBLayer = CreateObjectLayer("LetterBLayer", 785f, 650f, 120f, 105f, "글자 B", font, out letterBPlaceholderLabel);
        letterULayer = CreateObjectLayer("LetterULayer", 925f, 640f, 125f, 115f, "글자 U", font, out letterUPlaceholderLabel);
        letterMLayer = CreateObjectLayer("LetterMLayer", 705f, 565f, 125f, 115f, "글자 M", font, out letterMPlaceholderLabel);
        tissueFieldLayer = CreateObjectLayer("TissueFieldLayer", 900f, 470f, 160f, 105f,
            "깨끗한 휴지", font, out tissueFieldPlaceholderLabel);
        noticeFieldLayer = CreateObjectLayer("NoticeFieldLayer", 260f, 430f, 380f, 230f,
            "접힌 학생 안내문", font, out noticeFieldPlaceholderLabel);
        mirrorStateLayer = CreateObjectLayer("MirrorStateLayer", 468f, 132f, 600f, 560f,
            "먼지가 낀 거울", font, out mirrorStatePlaceholderLabel);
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
        for (int i = 0; i < 5; i++)
        {
            float x = 440f + i * 135f;
            cabinetLockPreviousButtons[i] = CreateSmallButton("CabinetLockPrev" + i, x, 290f, "▲", font);
            int index = i;
            cabinetLockPreviousButtons[i].onClick.AddListener(() => CycleCabinetLockFromButton(index, -1));

            Text value = CreateText(imageFrame, "CabinetLockValue" + i, string.Empty, 54, TextAnchor.MiddleCenter,
                new Color(.98f, .93f, .75f, 1f), font);
            SetPixelRect(value.rectTransform, x, 370f, 96f, 100f);
            value.gameObject.SetActive(false);
            cabinetLockValueLabels[i] = value;

            cabinetLockNextButtons[i] = CreateSmallButton("CabinetLockNext" + i, x, 505f, "▼", font);
            cabinetLockNextButtons[i].onClick.AddListener(() => CycleCabinetLockFromButton(index, 1));
        }

        cabinetReleaseFeedback = CreateText(imageFrame, "CabinetReleaseFeedback", string.Empty, 27, TextAnchor.MiddleCenter,
            new Color(.68f, 1f, .68f, 1f), font);
        SetPixelRect(cabinetReleaseFeedback.rectTransform, 344f, 665f, 848f, 58f);
        cabinetReleaseFeedback.gameObject.SetActive(false);
    }

    private void CreateDirectionLockControls(Font font)
    {
        for (int i = 0; i < 5; i++)
        {
            float x = 440f + i * 135f;
            directionLockPreviousButtons[i] = CreateSmallButton("DirectionLockPrev" + i, x, 290f, "▲", font);
            int index = i;
            directionLockPreviousButtons[i].onClick.AddListener(() => CycleDirectionLockFromButton(index, -1));

            Text value = CreateText(imageFrame, "DirectionLockValue" + i, string.Empty, 54, TextAnchor.MiddleCenter,
                new Color(.98f, .93f, .75f, 1f), font);
            SetPixelRect(value.rectTransform, x, 370f, 96f, 100f);
            value.gameObject.SetActive(false);
            directionLockValueLabels[i] = value;

            directionLockNextButtons[i] = CreateSmallButton("DirectionLockNext" + i, x, 505f, "▼", font);
            directionLockNextButtons[i].onClick.AddListener(() => CycleDirectionLockFromButton(index, 1));
        }

        drawerReleaseFeedback = CreateText(imageFrame, "DrawerReleaseFeedback", string.Empty, 27, TextAnchor.MiddleCenter,
            new Color(.68f, 1f, .68f, 1f), font);
        SetPixelRect(drawerReleaseFeedback.rectTransform, 344f, 665f, 848f, 58f);
        drawerReleaseFeedback.gameObject.SetActive(false);
    }

    private Button CreateSmallButton(string name, float x, float y, string label, Font font)
    {
        Image image = CreateImage(imageFrame, name, new Color(.045f, .04f, .035f, .92f), true);
        SetPixelRect(image.rectTransform, x, y, 96f, 56f);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Text text = CreateText(image.rectTransform, "Label", label, 26, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(text.rectTransform, 4f);
        image.gameObject.SetActive(false);
        return button;
    }

    private void CreateActivityAlbumOverlays(Font font)
    {
        activityAlbumEarnedText = CreateText(imageFrame, "ActivityAlbumEarnedText", string.Empty, 30, TextAnchor.MiddleCenter,
            new Color(.96f, .88f, .58f, 1f), font);
        SetPixelRect(activityAlbumEarnedText.rectTransform, 260f, 240f, 1016f, 92f);
        activityAlbumEarnedText.gameObject.SetActive(false);
        activityAlbumCutoutText = CreateText(imageFrame, "ActivityAlbumCutoutText", string.Empty, 25, TextAnchor.MiddleCenter,
            new Color(.97f, .94f, .86f, 1f), font);
        SetPixelRect(activityAlbumCutoutText.rectTransform, 430f, 505f, 676f, 112f);
        activityAlbumCutoutText.gameObject.SetActive(false);

        completedPhotoText = CreateText(imageFrame, "CompletedPhotoText", string.Empty, 25, TextAnchor.MiddleCenter,
            new Color(.92f, .96f, 1f, 1f), font);
        SetPixelRect(completedPhotoText.rectTransform, 360f, 482f, 816f, 118f);
        completedPhotoText.gameObject.SetActive(false);

        gazeClueText = CreateText(imageFrame, "GazeClueText", string.Empty, 32, TextAnchor.MiddleCenter,
            new Color(.68f, 1f, .78f, 1f), font);
        SetPixelRect(gazeClueText.rectTransform, 270f, 630f, 996f, 96f);
        gazeClueText.gameObject.SetActive(false);
    }

    private void CreateInterviewNoticeOverlay(Font font)
    {
        interviewNoticeText = CreateText(imageFrame, "InterviewNoticeText", string.Empty, 31, TextAnchor.MiddleCenter,
            new Color(.96f, .92f, .82f, 1f), font);
        SetPixelRect(interviewNoticeText.rectTransform, 308f, 250f, 920f, 390f);
        interviewNoticeText.gameObject.SetActive(false);
    }

    private void CreateMirrorOverlays(Font font)
    {
        mirrorEvidenceText = CreateText(imageFrame, "MirrorEvidenceText", string.Empty, 27, TextAnchor.MiddleCenter,
            new Color(.92f, .96f, 1f, 1f), font);
        SetPixelRect(mirrorEvidenceText.rectTransform, 320f, 690f, 896f, 86f);
        mirrorEvidenceText.gameObject.SetActive(false);

        faceMatchText = CreateText(imageFrame, "FaceMatchText", string.Empty, 27, TextAnchor.MiddleCenter,
            new Color(.72f, 1f, .76f, 1f), font);
        SetPixelRect(faceMatchText.rectTransform, 300f, 775f, 936f, 68f);
        faceMatchText.gameObject.SetActive(false);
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

        AddHotspot(Room3ViewSurface.LeftWall, "PictureFrameSource", 210f, 170f, 270f, 235f, "액자를 살핀다", () => OpenLetterSourceModal(Room3LetterSource.PictureFrame));
        AddHotspot(Room3ViewSurface.LeftWall, "GoMirror", 520f, 115f, 470f, 460f, "먼지가 낀 거울을 자세히 본다", () => Navigate(Room3ViewSurface.Mirror));
        AddHotspot(Room3ViewSurface.LeftWall, "SofaCushionSource", 785f, 610f, 350f, 190f, "소파 쿠션을 살핀다", () => OpenLetterSourceModal(Room3LetterSource.SofaCushion));
        AddHotspot(Room3ViewSurface.RightWall, "TvCabinetSource", 640f, 555f, 360f, 245f, "TV장 칸을 살핀다", () => OpenLetterSourceModal(Room3LetterSource.TvCabinetCompartment));
        AddHotspot(Room3ViewSurface.RightWall, "GoDirectionLock", 235f, 475f, 330f, 240f, "서랍 자물쇠를 살핀다", () => Navigate(Room3ViewSurface.DirectionLock), () => controller != null && !controller.Rules.IsDirectionLockRetired);
        AddHotspot(Room3ViewSurface.RightWall, "DirectionNoticeHotspot", 260f, 430f, 380f, 230f, "열린 서랍 안의 종이를 살핀다", OpenNoticeModalOrSurface, () => controller != null && controller.Rules.IsDrawerUnlocked && !controller.Rules.IsNoticeAcquired);
        AddHotspot(Room3ViewSurface.RightWall, "InterviewNoticeReinspect", 260f, 430f, 380f, 230f, "획득한 통지서를 다시 읽는다", () => OpenInterviewNoticeFromRoom(), () => controller != null && controller.Rules.IsDrawerUnlocked && controller.Rules.IsNoticeAcquired);
        AddHotspot(Room3ViewSurface.CoffeeTable, "MagazineSource", 560f, 480f, 390f, 245f, "잡지를 살핀다", () => OpenLetterSourceModal(Room3LetterSource.CoffeeTableMagazine));
        AddHotspot(Room3ViewSurface.CoffeeTable, "TissueHotspot", 900f, 470f, 160f, 105f, "테이블 위 깨끗한 휴지를 살핀다", OpenTissueModal, () => controller != null && !controller.Rules.IsTissueAcquired);
        AddHotspot(Room3ViewSurface.LeftWall, "LetterLHotspot", 285f, 245f, 130f, 120f, "드러난 L 글자를 살핀다", () => OpenLetterModal(Room3LetterSource.PictureFrame), () => IsCollectibleLetterVisible(Room3LetterSource.PictureFrame));
        AddHotspot(Room3ViewSurface.RightWall, "LetterBHotspot", 785f, 650f, 120f, 105f, "드러난 B 글자를 살핀다", () => OpenLetterModal(Room3LetterSource.TvCabinetCompartment), () => IsCollectibleLetterVisible(Room3LetterSource.TvCabinetCompartment));
        AddHotspot(Room3ViewSurface.LeftWall, "LetterUHotspot", 925f, 640f, 125f, 115f, "드러난 U 글자를 살핀다", () => OpenLetterModal(Room3LetterSource.SofaCushion), () => IsCollectibleLetterVisible(Room3LetterSource.SofaCushion));
        AddHotspot(Room3ViewSurface.CoffeeTable, "LetterMHotspot", 705f, 565f, 125f, 115f, "드러난 M 글자를 살핀다", () => OpenLetterModal(Room3LetterSource.CoffeeTableMagazine), () => IsCollectibleLetterVisible(Room3LetterSource.CoffeeTableMagazine));

        AddHotspot(Room3ViewSurface.CenterWall, "GoLetterBoard", 585f, 215f, 365f, 250f, "중앙 글자판을 자세히 본다", () => Navigate(Room3ViewSurface.LetterBoard));
        AddHotspot(Room3ViewSurface.CenterWall, "GoCabinetLock", 890f, 420f, 340f, 315f, "장식장 자물쇠를 살핀다", () => Navigate(Room3ViewSurface.CabinetLock), () => controller != null && !controller.Rules.IsCabinetLockRetired);
        AddHotspot(Room3ViewSurface.CenterWall, "GoActivityAlbum", 850f, 330f, 390f, 360f, "열린 장식장 속 활동 앨범을 본다", () => Navigate(Room3ViewSurface.ActivityAlbum), () => controller != null && controller.Rules.IsCabinetUnlocked);
        AddHotspot(Room3ViewSurface.LetterBoard, "LetterBoardDropTarget", 388f, 242f, 760f, 430f, "글자 아이템을 순서대로 끌어 놓는다", () => ShowMessage("A는 고정되어 있다. 빈칸은 순서대로 채워야 한다."));
        AddHotspot(Room3ViewSurface.ActivityAlbum, "ActivityAlbumInvestigation", 338f, 212f, 860f, 520f, "활동 앨범의 내용을 자세히 살핀다", OpenActivityAlbumModal, () => controller != null && controller.Rules.IsCabinetUnlocked);
        AddHotspot(Room3ViewSurface.ActivityAlbum, "ActivityAlbumCutoutDropTarget", 430f, 505f, 676f, 112f, "완성한 오래된 사진을 빈 자리에 끼운다", () => ShowMessage("빈 사진 자리다. 맞는 사진을 끌어 놓아야 한다."), () => controller != null && controller.Rules.IsCutOutDiscovered && !controller.Rules.IsCombinedPhotoPlaced);
        AddHotspot(Room3ViewSurface.ActivityAlbum, "CompletedPhotoHotspot", 360f, 482f, 816f, 118f, "끼워 넣은 단체 사진을 자세히 본다", OpenCompletedPhotoModal, () => controller != null && controller.Rules.IsCombinedPhotoPlaced);
        AddHotspot(Room3ViewSurface.Mirror, "MirrorCleaningDropTarget", 468f, 132f, 600f, 560f, "깨끗한 휴지로 거울을 닦는다", () => ShowMessage("먼지와 얼룩 때문에 얼굴을 알아보기 어렵다."), () => controller != null && !controller.Rules.IsMirrorCleaned);
        AddHotspot(Room3ViewSurface.Mirror, "MirrorEvidenceHotspot", 468f, 132f, 600f, 560f, "거울 표면을 자세히 확인한다", OpenMirrorModal);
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
        RegisterInventoryDragTargetIfApplicable(hotspot);
    }

    private void RegisterInventoryDragTargetIfApplicable(Hotspot hotspot)
    {
        if (dragTargetResolver == null || hotspot == null)
            return;
        if (hotspot.id == "LetterBoardDropTarget")
        {
            dragTargetResolver.Register(hotspot.id, hotspot.rect, Room3ItemUseTarget.LetterBoard,
                () => IsItemUseTargetActive(hotspot) && controller != null && !controller.Rules.IsBoardComplete, IsExpectedLetterItem);
        }
        else if (hotspot.id == "ActivityAlbumCutoutDropTarget")
        {
            dragTargetResolver.Register(hotspot.id, hotspot.rect, Room3ItemUseTarget.AlbumCutout,
                () => IsItemUseTargetActive(hotspot),
                item => item == InventoryItemType.CombinedOldPhoto && controller != null && controller.HasCombinedOldPhoto);
        }
        else if (hotspot.id == "MirrorCleaningDropTarget")
        {
            dragTargetResolver.Register(hotspot.id, hotspot.rect, Room3ItemUseTarget.Mirror,
                () => IsItemUseTargetActive(hotspot),
                item => item == InventoryItemType.CleanTissue && controller != null && controller.HasCleanTissue);
        }
    }

    private void OpenLetterSourceModal(Room3LetterSource source)
    {
        Room3BoardLetter letter = controller.Rules.GetLetterForSource(source);
        string actionLabel = source == Room3LetterSource.TvCabinetCompartment ? "연다" : "움직인다";
        fieldChoiceModal.Bind(GetSourceTitle(source), "무언가 숨겨져 있을지도 모른다.",
            "확인한다", () => { ShowMessage(GetInspectSourceMessage(source)); CloseFieldModal(); },
            actionLabel, () => { Room3ActionResult result = controller.OpenLetterSource(source); ShowSourceActionResult(source, letter, result); CloseFieldModal(); Refresh(); },
            "취소", CloseFieldModal);
        fieldChoiceModal.Open();
        RefreshHotspots();
    }

    private void OpenLetterModal(Room3LetterSource source)
    {
        Room3BoardLetter letter = controller.Rules.GetLetterForSource(source);
        fieldChoiceModal.Bind("글자 " + letter, "작은 글자 조각이 드러나 있다.",
            "확인한다", () => { ShowMessage("글자 " + letter + " 조각이다."); CloseFieldModal(); },
            "획득한다", () => { Room3ControllerActionResult result = controller.AcquireLetter(source); ShowAcquireResult(letter, result); CloseFieldModal(); Refresh(); },
            "취소", CloseFieldModal);
        fieldChoiceModal.Open();
        RefreshHotspots();
    }

    private void ShowSourceActionResult(Room3LetterSource source, Room3BoardLetter letter, Room3ActionResult result)
    {
        if (result == Room3ActionResult.Success)
            ShowMessage(GetSourceActionMessage(source) + " 글자 " + letter + "가 드러났다.");
        else if (result == Room3ActionResult.AlreadyComplete)
            ShowMessage("이미 확인한 곳이다.");
        else
            ShowMessage("지금은 처리할 수 없다.");
    }

    private void ShowAcquireResult(Room3BoardLetter letter, Room3ControllerActionResult result)
    {
        if (result == Room3ControllerActionResult.Success)
            ShowMessage("글자 " + letter + "를 획득했다.");
        else if (result == Room3ControllerActionResult.AlreadyComplete)
            ShowMessage("이미 챙긴 글자다.");
        else if (result == Room3ControllerActionResult.InventoryRejected)
            ShowMessage("지금은 인벤토리에 넣을 수 없다.");
        else
            ShowMessage("아직 획득할 수 없다.");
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

    private void RefreshLayers()
    {
        bool frameOpened = controller.Rules.IsSourceOpened(Room3LetterSource.PictureFrame);
        bool cushionOpened = controller.Rules.IsSourceOpened(Room3LetterSource.SofaCushion);
        bool tvOpened = controller.Rules.IsSourceOpened(Room3LetterSource.TvCabinetCompartment);
        bool magazineOpened = controller.Rules.IsSourceOpened(Room3LetterSource.CoffeeTableMagazine);
        pictureFramePlaceholderLabel.text = frameOpened ? "옮겨진 액자" : "액자";
        sofaCushionPlaceholderLabel.text = cushionOpened ? "치운 소파 쿠션" : "소파 쿠션";
        tvCabinetPlaceholderLabel.text = "열린 TV장";
        magazinePlaceholderLabel.text = magazineOpened ? "옮겨진 잡지" : "잡지";

        RefreshLayer(pictureFrameLayer, pictureFramePlaceholderLabel, CurrentSurface == Room3ViewSurface.LeftWall, !frameOpened && library != null ? library.pictureFrameLayer : null, new Color(.10f, .075f, .045f, .72f));
        RefreshLayer(sofaCushionLayer, sofaCushionPlaceholderLabel, CurrentSurface == Room3ViewSurface.LeftWall, !cushionOpened && library != null ? library.blueCushionLayer : null, new Color(.045f, .08f, .16f, .72f));
        RefreshLayer(tvCabinetLayer, tvCabinetPlaceholderLabel, CurrentSurface == Room3ViewSurface.RightWall && tvOpened && (library == null || library.rightWallTvCabinetOpen == null), null, new Color(.10f, .075f, .045f, .72f));
        RefreshLayer(magazineLayer, magazinePlaceholderLabel, CurrentSurface == Room3ViewSurface.CoffeeTable, !magazineOpened && library != null ? library.magazineLayer : null, new Color(.10f, .075f, .045f, .72f));
        RefreshLayer(tissueFieldLayer, tissueFieldPlaceholderLabel,
            CurrentSurface == Room3ViewSurface.CoffeeTable && !controller.Rules.IsTissueAcquired,
            null, new Color(.94f, .90f, .76f, .82f));
        RefreshLayer(letterLLayer, letterLPlaceholderLabel, CurrentSurface == Room3ViewSurface.LeftWall && IsCollectibleLetterVisible(Room3LetterSource.PictureFrame), library != null ? library.letterLLayer : null, new Color(.13f, .11f, .02f, .86f));
        RefreshLayer(letterBLayer, letterBPlaceholderLabel, CurrentSurface == Room3ViewSurface.RightWall && IsCollectibleLetterVisible(Room3LetterSource.TvCabinetCompartment), library != null ? library.letterBLayer : null, new Color(.13f, .11f, .02f, .86f));
        RefreshLayer(letterULayer, letterUPlaceholderLabel, CurrentSurface == Room3ViewSurface.LeftWall && IsCollectibleLetterVisible(Room3LetterSource.SofaCushion), library != null ? library.letterULayer : null, new Color(.13f, .11f, .02f, .86f));
        RefreshLayer(letterMLayer, letterMPlaceholderLabel, CurrentSurface == Room3ViewSurface.CoffeeTable && IsCollectibleLetterVisible(Room3LetterSource.CoffeeTableMagazine), library != null ? library.letterMLayer : null, new Color(.13f, .11f, .02f, .86f));
        RefreshLayer(noticeFieldLayer, noticeFieldPlaceholderLabel,
            CurrentSurface == Room3ViewSurface.RightWall && controller.Rules.IsDrawerUnlocked && !controller.Rules.IsNoticeAcquired,
            null, new Color(.18f, .15f, .10f, .82f));
        bool mirrorCleaned = controller.Rules.IsMirrorCleaned;
        bool hasCleanMirrorArt = mirrorCleaned && library != null && library.cleanMirror != null;
        if (mirrorStatePlaceholderLabel != null)
            mirrorStatePlaceholderLabel.text = mirrorCleaned ? "닦인 거울" : "먼지가 낀 거울";
        RefreshLayer(mirrorStateLayer, mirrorStatePlaceholderLabel,
            CurrentSurface == Room3ViewSurface.Mirror && !hasCleanMirrorArt,
            null,
            mirrorCleaned ? new Color(.10f, .14f, .16f, .78f) : new Color(.08f, .07f, .055f, .82f));
    }

    private void RefreshCabinetLockControls()
    {
        bool onLockSurface = CurrentSurface == Room3ViewSurface.CabinetLock;
        bool active = onLockSurface && controller != null && !controller.Rules.IsCabinetLockRetired;
        for (int i = 0; i < 5; i++)
        {
            if (cabinetLockValueLabels[i] != null)
            {
                cabinetLockValueLabels[i].gameObject.SetActive(onLockSurface);
                cabinetLockValueLabels[i].text = controller != null && i < controller.Rules.CabinetLockValues.Count ? controller.Rules.CabinetLockValues[i].ToString() : string.Empty;
            }
            if (cabinetLockPreviousButtons[i] != null)
            {
                cabinetLockPreviousButtons[i].gameObject.SetActive(onLockSurface);
                cabinetLockPreviousButtons[i].interactable = active;
            }
            if (cabinetLockNextButtons[i] != null)
            {
                cabinetLockNextButtons[i].gameObject.SetActive(onLockSurface);
                cabinetLockNextButtons[i].interactable = active;
            }
        }
        if (cabinetReleaseFeedback != null)
        {
            bool visible = onLockSurface && cabinetReleaseFeedbackVisible;
            cabinetReleaseFeedback.gameObject.SetActive(visible);
            cabinetReleaseFeedback.text = visible ? "장식장 자물쇠가 풀렸다." : string.Empty;
        }
    }

    private void RefreshDirectionLockControls()
    {
        bool onLockSurface = CurrentSurface == Room3ViewSurface.DirectionLock;
        bool active = onLockSurface && controller != null && !controller.Rules.IsDirectionLockRetired;
        for (int i = 0; i < 5; i++)
        {
            if (directionLockValueLabels[i] != null)
            {
                directionLockValueLabels[i].gameObject.SetActive(onLockSurface);
                directionLockValueLabels[i].text = controller != null && i < controller.Rules.DirectionLockValues.Count ? FormatDirection(controller.Rules.DirectionLockValues[i]) : string.Empty;
            }
            if (directionLockPreviousButtons[i] != null)
            {
                directionLockPreviousButtons[i].gameObject.SetActive(onLockSurface);
                directionLockPreviousButtons[i].interactable = active;
            }
            if (directionLockNextButtons[i] != null)
            {
                directionLockNextButtons[i].gameObject.SetActive(onLockSurface);
                directionLockNextButtons[i].interactable = active;
            }
        }
        if (drawerReleaseFeedback != null)
        {
            bool visible = onLockSurface && drawerReleaseFeedbackVisible;
            drawerReleaseFeedback.gameObject.SetActive(visible);
            drawerReleaseFeedback.text = visible ? "서랍 자물쇠가 풀렸다." : string.Empty;
        }
    }

    private void RefreshActivityAlbumOverlays()
    {
        bool albumVisible = CurrentSurface == Room3ViewSurface.ActivityAlbum && controller != null && controller.Rules.IsAlbumInspected;
        bool placed = albumVisible && controller.Rules.IsCombinedPhotoPlaced;
        bool inspected = placed && controller.Rules.IsCompletedPhotoInspected;
        if (activityAlbumEarnedText != null)
        {
            activityAlbumEarnedText.gameObject.SetActive(albumVisible);
            activityAlbumEarnedText.text = albumVisible ? "2014 축제 준비위원회\n행사일 2014.09.21" : string.Empty;
        }
        if (activityAlbumCutoutText != null)
        {
            activityAlbumCutoutText.gameObject.SetActive(albumVisible && !placed);
            activityAlbumCutoutText.text = albumVisible && !placed ? "사진이 있어야 할 자리가 비어 있다. 누군가 오려낸 흔적이다." : string.Empty;
        }
        if (completedPhotoText != null)
        {
            completedPhotoText.gameObject.SetActive(placed);
            completedPhotoText.text = placed ? "빈 자리에 오래된 사진이 맞춰졌다. 다섯 사람이 왼쪽에서 오른쪽 순서로 서 있다." : string.Empty;
        }
        if (gazeClueText != null)
        {
            gazeClueText.gameObject.SetActive(inspected);
            gazeClueText.text = inspected ? "다섯 사람의 시선(왼쪽부터): ← ↑ ↓ → ←" : string.Empty;
        }
        RefreshFaceMatchOverlay();
    }

    private void RefreshInterviewNoticeOverlay()
    {
        bool visible = CurrentSurface == Room3ViewSurface.InterviewNotice && controller != null && controller.Rules.IsNoticeAcquired;
        if (interviewNoticeText != null)
        {
            interviewNoticeText.gameObject.SetActive(visible);
            interviewNoticeText.text = visible ? "학생 면담 통지서\n작성일: 2019-05-17\n실제 면담일: 2019-05-20" : string.Empty;
        }
    }

    private void RefreshMirrorOverlays()
    {
        bool evidenceVisible = CurrentSurface == Room3ViewSurface.Mirror && controller != null && controller.Rules.IsMirrorEvidenceInspected;
        if (mirrorEvidenceText != null)
        {
            mirrorEvidenceText.gameObject.SetActive(evidenceVisible);
            mirrorEvidenceText.text = evidenceVisible ? "닦인 거울 속 얼굴이 또렷하다. 목에는 눌린 듯한 자국이 선명하다." : string.Empty;
        }
        RefreshFaceMatchOverlay();
    }

    private void RefreshFaceMatchOverlay()
    {
        bool visible = controller != null && controller.Rules.IsFaceMatchEstablished &&
            (CurrentSurface == Room3ViewSurface.Mirror || CurrentSurface == Room3ViewSurface.ActivityAlbum);
        if (faceMatchText != null)
        {
            faceMatchText.gameObject.SetActive(visible);
            faceMatchText.text = visible ? "거울 속 얼굴은 완성된 단체 사진의 다섯 번째 인물과 같다." : string.Empty;
        }
    }

    private static void RefreshLayer(Image image, Text placeholderLabel, bool visible, Sprite sprite, Color placeholderColor)
    {
        if (image == null)
            return;

        image.sprite = sprite;
        image.color = Color.white;
        image.gameObject.SetActive(visible && sprite != null);
        if (placeholderLabel != null && placeholderLabel.transform.parent != null)
        {
            Image placeholder = placeholderLabel.transform.parent.GetComponent<Image>();
            if (placeholder != null)
                placeholder.color = placeholderColor;
            placeholderLabel.transform.parent.gameObject.SetActive(visible && sprite == null);
        }
    }

    private static bool IsLayerOrPlaceholderVisible(Image image, Text placeholderLabel)
    {
        return (image != null && image.gameObject.activeSelf) ||
            (placeholderLabel != null && placeholderLabel.transform.parent != null &&
             placeholderLabel.transform.parent.gameObject.activeSelf);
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

    private bool IsItemUseTargetActive(Hotspot hotspot)
    {
        return hotspot.surface == CurrentSurface && !IsFieldModalOpen &&
            (hotspot.enabled == null || hotspot.enabled());
    }

    private bool TryGetActiveItemUseTarget(InventoryItemType itemType, Vector2 screenPosition, out Room3ItemUseTarget target)
    {
        if (dragTargetResolver == null)
        {
            target = default(Room3ItemUseTarget);
            return false;
        }
        return dragTargetResolver.TryResolve(itemType,
            rect => RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, canvas != null ? canvas.worldCamera : null), out target);
    }

    private void RefreshDragTargetAffordances(InventoryItemType itemType)
    {
        foreach (Hotspot hotspot in hotspots)
            hotspot.highlight.color = Color.clear;
        if (dragTargetResolver == null)
            return;
        foreach (InventoryDragTarget<InventoryItemType, RectTransform, Room3ItemUseTarget> target in dragTargetResolver.GetCompatibleActiveTargets(itemType))
        {
            Image highlight = target.Bounds.GetComponent<Image>();
            if (highlight != null)
                highlight.color = new Color(.98f, .82f, .18f, .58f);
        }
    }

    private void HandleInventoryItemDragReleased(InventoryItemType itemType, Vector2 screenPosition)
    {
        roomPointerGestureBlocked = true;
        ClearHotspotHighlights();
        LastResolvedDragTarget = null;
        if (TryGetActiveItemUseTarget(itemType, screenPosition, out Room3ItemUseTarget target))
        {
            LastResolvedDragTarget = target;
            LastDragReleaseResult = controller.UseItemOnTarget(itemType, target);
        }
        else
        {
            LastDragReleaseResult = ItemUseResult.WrongItem;
        }
        ShowItemUseResult(LastDragReleaseResult);
        Refresh();
    }

    private void CycleCabinetLockFromButton(int positionIndex, int delta)
    {
        if (controller == null || controller.Rules.IsCabinetLockRetired)
            return;

        CyclingLockStepResult result = controller.CycleCabinetLock(positionIndex, delta);
        if (result.UnlockedNow)
        {
            cabinetReleaseFeedbackVisible = true;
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
            drawerReleaseFeedbackVisible = true;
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

    private void OpenTissueModal()
    {
        fieldChoiceModal.Bind("깨끗한 휴지", "커피 테이블 위에 깨끗한 휴지가 놓여 있다.",
            "확인한다", () => { ShowMessage("거울을 닦는 데 쓸 수 있을 만큼 깨끗한 휴지다."); CloseFieldModal(); },
            "획득한다", () => { Room3ControllerActionResult result = controller.AcquireTissue(); ShowTissueAcquireResult(result); CloseFieldModal(); Refresh(); },
            "취소", CloseFieldModal);
        fieldChoiceModal.Open();
        RefreshHotspots();
    }

    private void ShowTissueAcquireResult(Room3ControllerActionResult result)
    {
        if (result == Room3ControllerActionResult.Success)
            ShowMessage("깨끗한 휴지를 획득했다.");
        else if (result == Room3ControllerActionResult.AlreadyComplete)
            ShowMessage("이미 챙긴 휴지다.");
        else if (result == Room3ControllerActionResult.InventoryRejected)
            ShowMessage("지금은 인벤토리에 넣을 수 없다.");
        else
            ShowMessage("아직 획득할 수 없다.");
    }

    private void OpenNoticeModalOrSurface()
    {
        if (controller != null && controller.Rules.IsNoticeAcquired)
        {
            OpenInterviewNoticeFromRoom();
            return;
        }

        fieldChoiceModal.Bind("서랍 속 종이", "열린 서랍 안에 접힌 종이가 있다. 학생과 관련된 안내문처럼 보인다.",
            "확인한다", () => { ShowMessage("접힌 안내문이다. 자세한 날짜는 펼쳐 확인해야 알 수 있을 것 같다."); CloseFieldModal(); },
            "획득한다", () => { Room3ControllerActionResult result = controller.AcquireNotice(); ShowNoticeAcquireResult(result); CloseFieldModal(); Refresh(); },
            "취소", CloseFieldModal);
        fieldChoiceModal.Open();
        RefreshHotspots();
    }

    private void OpenInterviewNoticeFromRoom()
    {
        if (controller == null || controller.InspectNotice() != Room3ActionResult.Success)
        {
            ShowMessage("아직 통지서를 읽을 수 없다.");
            return;
        }
        Navigate(Room3ViewSurface.InterviewNotice);
    }

    private void ShowNoticeAcquireResult(Room3ControllerActionResult result)
    {
        if (result == Room3ControllerActionResult.Success)
            ShowMessage("학생 면담 통지서를 획득했다.");
        else if (result == Room3ControllerActionResult.AlreadyComplete)
            ShowMessage("이미 챙긴 통지서다.");
        else if (result == Room3ControllerActionResult.InventoryRejected)
            ShowMessage("지금은 인벤토리에 넣을 수 없다.");
        else
            ShowMessage("아직 획득할 수 없다.");
    }

    private void OpenActivityAlbumModal()
    {
        fieldChoiceModal.Bind("활동 앨범", "잠금이 풀린 장식장 안에 낡은 활동 앨범이 있다.",
            "확인한다", () => { ShowMessage("활동 기록 앨범이다. 더 조사하면 내용을 확인할 수 있을 것 같다."); CloseFieldModal(); },
            "조사한다", () => { Room3ActionResult result = controller.InspectAlbum(); ShowAlbumInspectResult(result); CloseFieldModal(); Refresh(); },
            "취소", CloseFieldModal);
        fieldChoiceModal.Open();
        RefreshHotspots();
    }

    private void OpenCompletedPhotoModal()
    {
        fieldChoiceModal.Bind("완성된 단체 사진", "빈 자리에 맞춰진 단체 사진이다. 다섯 사람이 왼쪽에서 오른쪽 순서로 서 있다.",
            "확인한다", () => { ShowMessage("다섯 사람이 나란히 찍힌 오래된 활동 사진이다."); CloseFieldModal(); },
            "자세히 본다", () => { Room3ActionResult result = controller.InspectCompletedPhoto(); ShowCompletedPhotoInspectResult(result); CloseFieldModal(); Refresh(); },
            "취소", CloseFieldModal);
        fieldChoiceModal.Open();
        RefreshHotspots();
    }

    private void OpenMirrorModal()
    {
        bool cleaned = controller != null && controller.Rules.IsMirrorCleaned;
        fieldChoiceModal.Bind("거울", cleaned ? "닦인 거울 표면에 얼굴이 비친다." : "먼지와 얼룩이 끼어 얼굴을 알아보기 어렵다.",
            "확인한다", () => { ShowMessage(cleaned ? "닦인 거울이다. 더 자세히 보면 얼굴과 목을 확인할 수 있다." : "먼지 때문에 얼굴을 알아볼 수 없다."); CloseFieldModal(); },
            "자세히 본다", () => { Room3ActionResult result = cleaned ? controller.InspectMirrorEvidence() : Room3ActionResult.MissingPrerequisite; ShowMirrorEvidenceInspectResult(result); CloseFieldModal(); Refresh(); },
            "취소", CloseFieldModal);
        fieldChoiceModal.Open();
        RefreshHotspots();
    }

    private void ShowAlbumInspectResult(Room3ActionResult result)
    {
        if (result == Room3ActionResult.Success)
            ShowMessage("활동 앨범에서 빈 사진 자리를 확인했다.");
        else if (result == Room3ActionResult.MissingPrerequisite)
            ShowMessage("장식장이 아직 잠겨 있어 앨범을 볼 수 없다.");
        else
            ShowMessage("지금은 앨범을 조사할 수 없다.");
    }

    private void ShowCompletedPhotoInspectResult(Room3ActionResult result)
    {
        if (result == Room3ActionResult.Success)
            ShowMessage(controller != null && controller.Rules.IsFaceMatchEstablished
                ? "왼쪽부터 다섯 사람의 시선 방향을 확인했다: ← ↑ ↓ → ← 거울 속 얼굴과 사진 속 다섯 번째 인물이 일치한다."
                : "왼쪽부터 다섯 사람의 시선 방향을 확인했다: ← ↑ ↓ → ←");
        else if (result == Room3ActionResult.MissingPrerequisite)
            ShowMessage("아직 완성된 사진이 없다.");
        else
            ShowMessage("지금은 사진을 자세히 볼 수 없다.");
    }

    private void ShowMirrorEvidenceInspectResult(Room3ActionResult result)
    {
        if (result == Room3ActionResult.Success)
            ShowMessage(controller != null && controller.Rules.IsFaceMatchEstablished
                ? "거울 속 얼굴과 목의 눌린 자국을 확인했다. 완성된 단체 사진의 다섯 번째 인물과 같은 얼굴이다."
                : "거울 속 얼굴과 목의 눌린 듯한 자국을 확인했다.");
        else if (result == Room3ActionResult.MissingPrerequisite)
            ShowMessage("거울이 너무 더러워 얼굴이나 목의 흔적은 알아볼 수 없다.");
        else
            ShowMessage("지금은 거울을 자세히 볼 수 없다.");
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
            return GetLetterBoardSprite();
        return library != null ? library.BaseSurfaceFor(CurrentSurface) : null;
    }

    private Sprite GetLetterBoardSprite()
    {
        if (library == null || controller == null)
            return null;
        switch (controller.Rules.BoardNextLetterIndex)
        {
            case 0: return library.letterBoardA;
            case 1: return library.letterBoardAL;
            case 2: return library.letterBoardALB;
            case 3: return library.letterBoardALBU;
            default: return library.letterBoardALBUM;
        }
    }

    private bool IsExpectedLetterItem(InventoryItemType itemType)
    {
        if (controller == null || !controller.Rules.TryGetNextExpectedBoardLetter(out Room3BoardLetter expected))
            return false;
        return (expected == Room3BoardLetter.L && itemType == InventoryItemType.Room3LetterL) ||
            (expected == Room3BoardLetter.B && itemType == InventoryItemType.Room3LetterB) ||
            (expected == Room3BoardLetter.U && itemType == InventoryItemType.Room3LetterU) ||
            (expected == Room3BoardLetter.M && itemType == InventoryItemType.Room3LetterM);
    }

    private bool IsCollectibleLetterVisible(Room3LetterSource source)
    {
        if (controller == null)
            return false;
        Room3BoardLetter letter = controller.Rules.GetLetterForSource(source);
        return controller.Rules.IsLetterRevealed(letter) && !controller.Rules.WasLetterAcquired(letter) && !controller.Rules.IsLetterFixed(letter);
    }

    private string GetBoardProgressText()
    {
        if (controller == null)
            return string.Empty;
        if (controller.Rules.IsBoardComplete)
            return "ALBUM";
        string text = "A";
        if (controller.Rules.IsLetterFixed(Room3BoardLetter.L)) text += "L";
        if (controller.Rules.IsLetterFixed(Room3BoardLetter.B)) text += "B";
        if (controller.Rules.IsLetterFixed(Room3BoardLetter.U)) text += "U";
        if (controller.Rules.IsLetterFixed(Room3BoardLetter.M)) text += "M";
        return text;
    }

    private static string GetSourceTitle(Room3LetterSource source)
    {
        switch (source)
        {
            case Room3LetterSource.PictureFrame: return "액자";
            case Room3LetterSource.TvCabinetCompartment: return "TV장 칸";
            case Room3LetterSource.SofaCushion: return "소파 쿠션";
            case Room3LetterSource.CoffeeTableMagazine: return "잡지";
            default: return string.Empty;
        }
    }

    private static string GetInspectSourceMessage(Room3LetterSource source)
    {
        return GetSourceTitle(source) + "을(를) 다시 살폈다.";
    }

    private static string GetSourceActionMessage(Room3LetterSource source)
    {
        switch (source)
        {
            case Room3LetterSource.PictureFrame: return "액자를 움직였다.";
            case Room3LetterSource.TvCabinetCompartment: return "TV장 칸을 열었다.";
            case Room3LetterSource.SofaCushion: return "소파 쿠션을 움직였다.";
            case Room3LetterSource.CoffeeTableMagazine: return "잡지를 움직였다.";
            default: return string.Empty;
        }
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

    private static bool IsValidLockPosition(int positionIndex) => positionIndex >= 0 && positionIndex < 5;

    private static string FormatDirection(Room3Direction direction)
    {
        switch (direction)
        {
            case Room3Direction.Up: return "↑";
            case Room3Direction.Right: return "→";
            case Room3Direction.Down: return "↓";
            case Room3Direction.Left: return "←";
            default: return string.Empty;
        }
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
        if (this == null || itemType != InventoryItemType.StudentInterviewNotice || controller == null || !controller.HasStudentInterviewNotice)
            return;

        if (controller.InspectNotice() == Room3ActionResult.Success)
            Navigate(Room3ViewSurface.InterviewNotice);
    }

    private void InstallRoom3InventoryPresentationPolicy()
    {
        if (inventory == null)
            return;

        inventory.SetPresentationOverride(this, InventoryItemType.StudentInterviewNotice,
            new InventoryItemPresentation(
                "학생 면담 통지서",
                "이 방에서 확인한 면담 날짜 단서 문서다.",
                "작성일: 2019-05-17\n실제 면담일: 2019-05-20",
                InventoryCardAction.Read));
        ownsNoticePresentationOverride = true;
    }

    private void ClearRoom3InventoryPresentationPolicy()
    {
        if (!ownsNoticePresentationOverride)
            return;

        if (inventory != null)
            inventory.ClearPresentationOverride(this, InventoryItemType.StudentInterviewNotice);
        ownsNoticePresentationOverride = false;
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
        ClearRoom3InventoryPresentationPolicy();
        if (!controllerDisposed && controller != null)
        {
            controller.Dispose();
            controllerDisposed = true;
        }
    }
}
