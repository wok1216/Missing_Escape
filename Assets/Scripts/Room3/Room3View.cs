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
    Mirror,
    Calendar,
    ExitDoor
}

public sealed class Room3View : MonoBehaviour, IRoom3SceneObjectLayerState, IRoom3EvidenceHost, IRoom3HotspotMapHost, IRoom3CalendarExitHost
{
    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;
    public static float LockReleaseFeedbackDuration => InteractionTimingSettings.Current.UnlockDelay;

    private enum PendingReleaseTransition
    {
        None,
        Cabinet,
        Drawer,
        Calendar
    }

    private Room3NavigationSurface navigationSurface;
    private Room3HotspotMap hotspotMap;
    private Room3InventoryDropFlow inventoryDropFlow;
    private Room3LetterFlow letterFlow;
    private Room3EvidenceFlow evidenceFlow;
    private Room3CalendarExitFlow calendarExitFlow;
    private Room3SceneObjectLayers sceneObjectLayers;
    private Room3GameController controller;
    private InventoryManager inventory;
    private Room3ImageLibrary library;
    private Canvas canvas;
    private RectTransform imageFrame;
    private Room3SurfacePresentation surfacePresentation;
    private Text hintText;
    private Text message;
    private Coroutine messageRoutine;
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
    private PendingReleaseTransition pendingReleaseTransition;
    private float releaseFeedbackRemaining;
    private bool initialized;
    private bool controllerDisposed;

    public Room3ViewSurface CurrentSurface => navigationSurface != null ? navigationSurface.CurrentSurface : Room3ViewSurface.Overview;
    Room3Rules IRoom3SceneObjectLayerState.Rules => controller != null ? controller.Rules : null;
    Room3Rules IRoom3HotspotMapHost.Rules => controller != null ? controller.Rules : null;
    Room3GameController IRoom3CalendarExitHost.Controller => controller;
    Room3ImageLibrary IRoom3CalendarExitHost.Library => library;
    Room3ViewSurface IRoom3CalendarExitHost.CurrentSurface => CurrentSurface;
    Room3ImageLibrary IRoom3SceneObjectLayerState.Library => library;
    object IRoom3EvidenceHost.PresentationOwner => this;
    void IRoom3EvidenceHost.Navigate(Room3ViewSurface surface) => Navigate(surface);
    void IRoom3EvidenceHost.ShowMessage(string value) => ShowMessage(value);
    void IRoom3EvidenceHost.CloseFieldModal() => CloseFieldModal();
    void IRoom3EvidenceHost.RefreshView() => Refresh();
    void IRoom3EvidenceHost.RefreshHotspots() => RefreshHotspots();
    void IRoom3HotspotMapHost.ShowMessage(string value) => ShowMessage(value);
    void IRoom3HotspotMapHost.InspectLetterSource(Room3LetterSource source) => letterFlow?.OpenSourceModal(source);
    bool IRoom3HotspotMapHost.IsCollectibleLetterVisible(Room3LetterSource source) =>
        letterFlow != null && letterFlow.IsCollectibleLetterVisible(source);
    void IRoom3HotspotMapHost.InspectCollectibleLetter(Room3LetterSource source) => letterFlow?.OpenLetterModal(source);
    void IRoom3HotspotMapHost.OpenDrawer() => OpenDrawer();
    void IRoom3HotspotMapHost.CloseDrawer() => CloseDrawer();
    void IRoom3HotspotMapHost.OpenNoticeModalOrSurface() => evidenceFlow?.OpenNoticeModalOrSurface();
    void IRoom3HotspotMapHost.OpenInterviewNoticeFromRoom() => evidenceFlow?.OpenInterviewNoticeFromRoom();
    void IRoom3HotspotMapHost.OpenTissueModal() => evidenceFlow?.OpenTissueModal();
    void IRoom3HotspotMapHost.OpenActivityAlbumModal() => evidenceFlow?.OpenActivityAlbumModal();
    void IRoom3HotspotMapHost.OpenCompletedPhotoModal() => evidenceFlow?.OpenCompletedPhotoModal();
    void IRoom3HotspotMapHost.OpenActivityAlbumCutoutModal() => evidenceFlow?.OpenActivityAlbumCutoutModal();
    void IRoom3HotspotMapHost.OpenMirrorModal() => evidenceFlow?.OpenMirrorModal();
    void IRoom3HotspotMapHost.OpenExitDoorUse() => calendarExitFlow?.UseExitDoor();
    void IRoom3CalendarExitHost.ShowMessage(string value) => ShowMessage(value);
    void IRoom3CalendarExitHost.RefreshView() => Refresh();
    void IRoom3CalendarExitHost.BeginCalendarReleaseFeedback() => BeginReleaseTransition(PendingReleaseTransition.Calendar);
    public int HistoryDepth => navigationSurface != null ? navigationSurface.HistoryDepth : 0;
    public bool IsInitialized => initialized;
    public Sprite CurrentBackgroundSprite => surfacePresentation != null ? surfacePresentation.CurrentBackgroundSprite : null;
    public bool IsBackgroundPlaceholderVisible => surfacePresentation != null && surfacePresentation.IsPlaceholderVisible;
    public bool IsFieldModalOpen => fieldChoiceModal != null && fieldChoiceModal.IsOpen;
    public bool FieldModalBlocksRaycasts => fieldChoiceModal != null && fieldChoiceModal.BlocksRaycasts;
    public string MessageText => message != null ? message.text : string.Empty;
    public string ContextHintText => hintText != null ? hintText.text : string.Empty;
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
            surfacePresentation.GetDefaultHint, inventoryDropFlow.RegisterTarget);
        hotspotMap = new Room3HotspotMap(navigationSurface, this);
        hotspotMap.RegisterAll();
        if (inventory != null)
        {
            inventory.ItemDragReleased += HandleInventoryItemDragReleased;
            inventory.ItemUsed += HandleInventoryItemUsed;
            evidenceFlow.InstallInventoryPresentationPolicy();
        }
        inventory?.RegisterOutsideNavigation(this, position => backButton != null && backButton.gameObject.activeInHierarchy &&
            !IsFieldModalOpen && CanProcessRoomUiAction() && ContainsScreenPoint(backButton, position));
        initialized = true;
        Navigate(Room3ViewSurface.Overview, false);
    }

    private bool ExitConfirmationVisible => controller != null && controller.Rules.IsExitUsed;

    private void Update()
    {
        if (SceneEntryInputGuard.IsBlocked) return;
        if (ExitConfirmationVisible) return;
        if (RoomCountdownTimer.HasSharedSession && RoomCountdownTimer.SharedRemainingSeconds <= 0f) return;
        float deltaTime = Time.unscaledDeltaTime;
        letterFlow?.Update(deltaTime);
        AdvanceReleaseTransition(deltaTime);

        if (Pointer.current == null || inventory == null)
            return;

        bool blockedNow = inventory.ConsumedPointerDownThisFrame ||
            inventory.IsPointerOverInventory(Pointer.current.position.ReadValue());
        if (Pointer.current.press.wasPressedThisFrame && blockedNow)
            roomPointerGestureBlocked = true;

        if (Pointer.current.press.wasPressedThisFrame && !blockedNow && !roomPointerGestureBlocked)
            ProcessNoticePointer(Pointer.current.position.ReadValue());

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

    public bool ProcessNoticePointer(Vector2 screenPosition)
    {
        if (CurrentSurface != Room3ViewSurface.InterviewNotice || !CanProcessRoomUiAction() ||
            IsPointerBlockedByInventory(screenPosition)) return false;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(imageFrame, screenPosition,
            canvas.worldCamera, out Vector2 local)) return false;
        Rect frame = imageFrame.rect;
        Vector2 pixel = new Vector2((local.x - frame.xMin) / frame.width * ImageWidth,
            (frame.yMax - local.y) / frame.height * ImageHeight);
        // Paper bounds in the delivered drawer/notice artwork; outside includes the drawer background.
        if (new Rect(440f, 30f, 655f, 925f).Contains(pixel)) return false;
        if (!GoBack()) return false;
        // Consume the whole gesture so the newly exposed drawer cannot close on pointer release.
        roomPointerGestureBlocked = true;
        RefreshHotspots();
        return true;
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

    public bool IsFieldModalActionVisible(int index)
    {
        return fieldChoiceModal != null && fieldChoiceModal.IsActionVisible(index);
    }

    public int VisibleFieldModalActionCount
    {
        get
        {
            if (fieldChoiceModal == null)
                return 0;
            int count = 0;
            for (int i = 0; i < 3; i++)
                if (fieldChoiceModal.IsActionVisible(i))
                    count++;
            return count;
        }
    }

    public void InvokeFieldModalAction(int index)
    {
        if (fieldChoiceModal != null)
            fieldChoiceModal.InvokeAction(index);
    }

    public bool IsSourceLayerVisible(Room3LetterSource source) => letterFlow != null && letterFlow.IsSourceLayerVisible(source);

    public bool IsLetterLayerVisible(Room3BoardLetter letter) => letterFlow != null && letterFlow.IsLetterLayerVisible(letter);

    public Rect GetSourceLayerPixelRect(Room3LetterSource source) => letterFlow != null ? letterFlow.GetSourceLayerPixelRect(source) : Rect.zero;

    public Rect GetSourceLayerTargetPixelRect(Room3LetterSource source) => letterFlow != null ? letterFlow.GetSourceLayerTargetPixelRect(source) : Rect.zero;

    public Rect GetLetterLayerPixelRect(Room3BoardLetter letter) => letterFlow != null ? letterFlow.GetLetterLayerPixelRect(letter) : Rect.zero;

    public float GetSourceLayerRotationZ(Room3LetterSource source) => letterFlow != null ? letterFlow.GetSourceLayerRotationZ(source) : 0f;

    public float GetSourceLayerTargetRotationZ(Room3LetterSource source) => letterFlow != null ? letterFlow.GetSourceLayerTargetRotationZ(source) : 0f;

    public bool IsLetterBoardTargetActive => inventoryDropFlow != null && inventoryDropFlow.IsTargetActive("LetterBoardDropTarget");
    public IReadOnlyList<char> CurrentCabinetLockValues => controller != null ? controller.Rules.CabinetLockValues : Array.AsReadOnly(new char[0]);
    public bool IsCabinetLockControlActive => controller != null && !controller.Rules.IsCabinetLockRetired && CurrentSurface == Room3ViewSurface.CabinetLock;
    public bool IsCabinetReleaseFeedbackVisible => cabinetLockPanel != null && cabinetLockPanel.IsReleaseFeedbackVisible;
    public bool IsCenterWallUsingUnlockedCabinetArt => surfacePresentation != null &&
        surfacePresentation.IsCenterWallUsingUnlockedCabinetArt(CurrentSurface);
    public bool IsAlbumHotspotAvailable => navigationSurface != null && navigationSurface.IsActive("GoActivityAlbum");
    public bool IsActivityAlbumIdentityVisible => evidenceFlow != null && evidenceFlow.IsActivityAlbumIdentityVisible;
    public bool IsActivityAlbumCutOutVisible => evidenceFlow != null && evidenceFlow.IsActivityAlbumCutOutVisible;
    public string ActivityAlbumEarnedText => evidenceFlow != null ? evidenceFlow.ActivityAlbumEarnedText : string.Empty;
    public string ActivityAlbumCutOutText => evidenceFlow != null ? evidenceFlow.ActivityAlbumCutOutText : string.Empty;
    public bool IsAlbumCutoutTargetActive => inventoryDropFlow != null && inventoryDropFlow.IsTargetActive("ActivityAlbumInvestigation");
    public bool IsAlbumCutoutTargetHighlighted => IsDragTargetAffordanceVisible("ActivityAlbumInvestigation");
    public bool IsActivityAlbumUsingPhotoPlacedArt => surfacePresentation != null &&
        surfacePresentation.IsActivityAlbumUsingPhotoPlacedArt(CurrentSurface);
    public bool IsCompletedPhotoHotspotAvailable => navigationSurface != null && navigationSurface.IsActive("CompletedPhotoHotspot");
    public bool IsCompletedPhotoTextVisible => evidenceFlow != null && evidenceFlow.IsCompletedPhotoTextVisible;
    public bool IsGazeClueVisible => evidenceFlow != null && evidenceFlow.IsGazeClueVisible;
    public string GazeClueText => evidenceFlow != null ? evidenceFlow.GazeClueText : string.Empty;
    public IReadOnlyList<Room3Direction> CurrentDirectionLockValues => controller != null ? controller.Rules.DirectionLockValues : Array.AsReadOnly(new Room3Direction[0]);
    public bool IsDirectionLockControlActive => controller != null && !controller.Rules.IsDirectionLockRetired && CurrentSurface == Room3ViewSurface.DirectionLock;
    public bool IsDrawerReleaseFeedbackVisible => directionLockPanel != null && directionLockPanel.IsReleaseFeedbackVisible;
    public bool IsRightWallUsingDrawerOpenArt => surfacePresentation != null &&
        surfacePresentation.IsRightWallUsingDrawerOpenArt(CurrentSurface);
    public bool IsDirectionNoticeHotspotAvailable => navigationSurface != null && navigationSurface.IsActive("DirectionNoticeCloseup");
    public bool IsInterviewNoticeDateTextVisible => evidenceFlow != null && evidenceFlow.IsInterviewNoticeDateTextVisible;
    public string InterviewNoticeText => evidenceFlow != null ? evidenceFlow.InterviewNoticeText : string.Empty;
    public bool IsTissueFieldLayerVisible => sceneObjectLayers != null && sceneObjectLayers.IsTissueFieldVisible;
    public bool IsTissueUsingMappedSprite => sceneObjectLayers != null && sceneObjectLayers.IsTissueUsingMappedSprite;
    public bool IsCenterWallCabinetOpenLayerVisible => sceneObjectLayers != null && sceneObjectLayers.IsCenterWallCabinetOpenLayerVisible;
    public bool IsCenterWallDrawerOpenLayerVisible => sceneObjectLayers != null && sceneObjectLayers.IsCenterWallDrawerOpenLayerVisible;
    public bool IsCoffeeTableBoardProgressLayerVisible => sceneObjectLayers != null && sceneObjectLayers.IsCoffeeTableBoardProgressLayerVisible;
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

    public Room3CalendarValue CurrentCalendarValue => calendarExitFlow != null ? calendarExitFlow.CurrentCalendarValue : Room3Rules.InitialCalendarValue;
    public string RenderedCalendarValue => calendarExitFlow != null ? calendarExitFlow.RenderedCalendarValue : string.Empty;
    public bool IsCalendarDevicePlaceholderVisible => calendarExitFlow != null && calendarExitFlow.IsCalendarDevicePlaceholderVisible;
    public bool AreCalendarDigitsSevenSegment => calendarExitFlow != null && calendarExitFlow.AreDigitsSevenSegment;
    public Button GetCalendarPreviousButton(int fieldIndex) => calendarExitFlow != null ? calendarExitFlow.GetCalendarPreviousButton(fieldIndex) : null;
    public Button GetCalendarNextButton(int fieldIndex) => calendarExitFlow != null ? calendarExitFlow.GetCalendarNextButton(fieldIndex) : null;
    public Button GetExitUseButton() => calendarExitFlow != null ? calendarExitFlow.GetExitUseButton() : null;
    public string ExitFormulaText => calendarExitFlow != null ? calendarExitFlow.ExitFormulaText : string.Empty;
    public bool IsExitPlaceholderVisible => calendarExitFlow != null && calendarExitFlow.IsExitPlaceholderVisible;
    public Sprite ExitPresentationSprite => calendarExitFlow != null ? calendarExitFlow.ExitPresentationSprite : null;
    public bool WasExitCompletionObserved => calendarExitFlow != null && calendarExitFlow.WasCompletionObserved;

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

    public bool IsReleaseTransitionPending => pendingReleaseTransition != PendingReleaseTransition.None;

    public void CompletePendingReleaseForTesting()
    {
        if (pendingReleaseTransition != PendingReleaseTransition.None)
            AdvanceReleaseTransition(LockReleaseFeedbackDuration);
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
        if (surfacePresentation == null)
            return;

        surfacePresentation.Refresh(CurrentSurface);
        RefreshLayers();
        RefreshCabinetLockControls();
        RefreshDirectionLockControls();
        calendarExitFlow?.Refresh();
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

        surfacePresentation = new Room3SurfacePresentation(imageFrame, font, controller, () => library, new LetterBoardSpriteProvider(() => letterFlow));
        hintText = surfacePresentation.HintText;
        message = CreateText(imageFrame, "Message", string.Empty, 24, TextAnchor.MiddleCenter,
            new Color(.96f, .91f, .82f, 1f), font);
        SetPixelRect(message.rectTransform, 250f, 860f, 1036f, 62f);
        message.gameObject.SetActive(false);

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
        calendarExitFlow = new Room3CalendarExitFlow(imageFrame, font, this);
        fieldChoiceModal = new FieldChoiceModal(imageFrame, font);
        evidenceFlow = new Room3EvidenceFlow(controller, inventory, fieldChoiceModal, library, this);
        evidenceFlow.CreateOverlays(imageFrame, font);
    }

    private void CreateLetterLayers(Font font)
    {
        pictureFrameLayer = CreateObjectLayer("PictureFrameLayer", 605f, 105f, 326f, 257f, "액자", font, out pictureFramePlaceholderLabel);
        sofaCushionLayer = CreateObjectLayer("SofaCushionLayer", 902f, 550f, 204f, 183f, "소파 쿠션", font, out sofaCushionPlaceholderLabel);
        tvCabinetLayer = CreateObjectLayer("TvCabinetLayer", 430f, 668f, 185f, 190f, "열린 TV장", font, out tvCabinetPlaceholderLabel);
        magazineLayer = CreateObjectLayer("MagazineLayer", 1050f, 285f, 240f, 284f, "잡지", font, out magazinePlaceholderLabel);
        letterLLayer = CreateObjectLayer("LetterLLayer", 800f, 195f, 110f, 125f, "글자 L", font, out letterLPlaceholderLabel);
        letterBLayer = CreateObjectLayer("LetterBLayer", 460f, 725f, 112f, 105f, "글자 B", font, out letterBPlaceholderLabel);
        letterULayer = CreateObjectLayer("LetterULayer", 975f, 610f, 112f, 115f, "글자 U", font, out letterUPlaceholderLabel);
        letterMLayer = CreateObjectLayer("LetterMLayer", 1114f, 375f, 112f, 104f, "글자 M", font, out letterMPlaceholderLabel);
    }

    private Image CreateObjectLayer(string name, float x, float y, float width, float height, string label, Font font, out Text placeholderLabel)
    {
        Image image = CreateImage(imageFrame, name, Color.white, false);
        SetPixelRect(image.rectTransform, x, y, width, height);
        image.preserveAspect = true;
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
            "풀렸다",
            Room3CyclingLockLayout.CabinetLetterLock(),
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
            "풀렸다",
            Room3CyclingLockLayout.DirectionLock(),
            Room3DirectionLockPresentation.Format,
            CycleDirectionLockFromButton);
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
        bool visible = onLockSurface && (active || pendingReleaseTransition == PendingReleaseTransition.Cabinet);
        cabinetLockPanel?.Refresh(visible, active, controller != null ? controller.Rules.CabinetLockValues : null);
    }

    private void RefreshDirectionLockControls()
    {
        bool onLockSurface = CurrentSurface == Room3ViewSurface.DirectionLock;
        bool active = controller != null && !controller.Rules.IsDirectionLockRetired;
        bool visible = onLockSurface && (active || pendingReleaseTransition == PendingReleaseTransition.Drawer);
        directionLockPanel?.Refresh(visible, active, controller != null ? controller.Rules.DirectionLockValues : null);
    }

    private void RefreshHotspots()
    {
        navigationSurface?.Refresh();
        if (backButton != null)
            backButton.gameObject.SetActive(navigationSurface != null && navigationSurface.CanGoBack && !IsFieldModalOpen);
    }

    private bool CanProcessRoomUiAction()
    {
        if (SceneEntryInputGuard.IsBlocked) return false;
        if (ExitConfirmationVisible) return false;
        if (RoomCountdownTimer.HasSharedSession && RoomCountdownTimer.SharedRemainingSeconds <= 0f) return false;
        if (roomPointerGestureBlocked || IsFieldModalOpen || pendingReleaseTransition != PendingReleaseTransition.None)
            return false;
        if (Pointer.current == null)
            return true;
        return !IsPointerBlockedByInventory(Pointer.current.position.ReadValue());
    }

    private bool IsRoomInteractionBlockedForHotspots()
    {
        return ExitConfirmationVisible || IsFieldModalOpen || roomPointerGestureBlocked;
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
        if (ExitConfirmationVisible || (RoomCountdownTimer.HasSharedSession && RoomCountdownTimer.SharedRemainingSeconds <= 0f))
        {
            LastDragReleaseResult = ItemUseResult.WrongItem;
            return;
        }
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
            ShowMessage("풀렸다");
            BeginReleaseTransition(PendingReleaseTransition.Cabinet);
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
            ShowMessage("풀렸다");
            BeginReleaseTransition(PendingReleaseTransition.Drawer);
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

    private void OpenDrawer()
    {
        if (controller == null)
            return;

        Room3ActionResult result = controller.OpenDrawer();
        if (result == Room3ActionResult.Success || result == Room3ActionResult.AlreadyComplete)
        {
            ShowMessage("서랍을 열었다.");
            Navigate(Room3ViewSurface.DirectionLock, true);
            return;
        }

        ShowMessage("아직 서랍을 열 수 없다.");
        Refresh();
    }

    private void CloseDrawer()
    {
        if (controller == null)
            return;

        Room3ActionResult result = controller.CloseDrawer();
        if (result == Room3ActionResult.Success)
        {
            ShowMessage("서랍을 닫았다.");
            GoBack();
            return;
        }

        ShowMessage("지금은 서랍을 닫을 수 없다.");
        Refresh();
    }

    private void BeginReleaseTransition(PendingReleaseTransition transition)
    {
        pendingReleaseTransition = transition;
        releaseFeedbackRemaining = LockReleaseFeedbackDuration;
    }

    private void AdvanceReleaseTransition(float deltaTime)
    {
        if (pendingReleaseTransition == PendingReleaseTransition.None)
            return;

        releaseFeedbackRemaining -= Mathf.Max(0f, deltaTime);
        if (releaseFeedbackRemaining > 0f)
            return;

        PendingReleaseTransition completed = pendingReleaseTransition;
        pendingReleaseTransition = PendingReleaseTransition.None;
        releaseFeedbackRemaining = 0f;
        cabinetLockPanel?.HideReleaseFeedback();
        directionLockPanel?.HideReleaseFeedback();

        if (RoomCountdownTimer.HasSharedSession && RoomCountdownTimer.SharedRemainingSeconds <= 0f) return;
        if (completed == PendingReleaseTransition.Drawer && CurrentSurface == Room3ViewSurface.DirectionLock)
        {
            controller.OpenDrawer();
            ShowMessage(string.Empty);
            Refresh();
            return;
        }

        bool returnToPreviousSurface =
            (completed == PendingReleaseTransition.Cabinet && CurrentSurface == Room3ViewSurface.CabinetLock) ||
            (completed == PendingReleaseTransition.Calendar && CurrentSurface == Room3ViewSurface.Calendar);
        if (returnToPreviousSurface)
        {
            GoBack();
            ShowMessage(string.Empty);
            return;
        }

        ShowMessage(string.Empty);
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
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = null;
        if (message == null) return;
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


    private sealed class LetterBoardSpriteProvider : IRoom3LetterBoardSpriteProvider
    {
        private readonly Func<Room3LetterFlow> letterFlowProvider;

        public LetterBoardSpriteProvider(Func<Room3LetterFlow> letterFlowProvider)
        {
            this.letterFlowProvider = letterFlowProvider ?? throw new ArgumentNullException(nameof(letterFlowProvider));
        }

        public Sprite GetBoardSprite()
        {
            Room3LetterFlow flow = letterFlowProvider();
            return flow != null ? flow.GetBoardSprite() : null;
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

    private static Font CreateRuntimeFont() => GameUiFont.Current;

    private void HandleInventoryItemUsed(InventoryItemType itemType)
    {
        if (this == null)
            return;

        evidenceFlow?.HandleInventoryItemUsed(itemType);
    }

    private void OnDestroy()
    {
        inventory?.UnregisterOutsideNavigation(this);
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
