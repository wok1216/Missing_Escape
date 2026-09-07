using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Room5ImageNavigationUI : MonoBehaviour
{
    private enum RoomView
    {
        Overview,
        RightWall,
        Lockers,
        DoyunLock,
        DoyunLocker,
        Note,
        Desks,
        InterviewRecord,
        MinjunLocker,
        StudentId
    }

    private sealed class Hotspot
    {
        public RoomView view;
        public RectTransform rect;
        public Image highlight;
        public Action action;
        public Func<bool> isEnabled;
        public string hoverText;
        public Color normalColor;
    }

    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;

    private readonly List<Hotspot> hotspots = new List<Hotspot>();
    private readonly Stack<RoomView> history = new Stack<RoomView>();
    private readonly int[] lockDigits = new int[4];

    private Room5GameController controller;
    private InventoryManager inventory;
    private Room5ImageLibrary library;
    private Canvas canvas;
    private RectTransform imageFrame;
    private Image sceneImage;
    private Font uiFont;
    private RoomView currentView;
    private bool hasCurrentView;
    private bool initialized;
    private RectTransform backButton;
    private Text screenTitle;
    private Text hintText;
    private GameObject messageBar;
    private Text messageText;
    private Coroutine messageRoutine;

    private GameObject lockOverlay;
    private readonly Text[] lockDigitTexts = new Text[4];
    private bool lockErrorVisible;
    private Coroutine lockErrorRoutine;
    private bool unlockFeedbackPending;

    private Canvas overlayCanvas;
    private GameObject endingOverlay;
    private Text endingTitle;
    private Text endingBody;
    private Text endingPageText;
    private Text endingButtonText;
    private RectTransform endingNextButton;
    private int endingPage;
    private FieldChoiceModal fieldChoice;
    private bool readingReturnsToInventory;
    private Image endingStudentIdImage;
    private Sprite croppedNoteDetail;
    private Sprite croppedStudentIdDetail;
    private Image inspectionImage;
    private ScrollRect recordScroll;
    private RectTransform recordViewport;
    private RectTransform fieldPanel;
    private Image interviewRecordObject;
    private RawImage doyunOpenLayer;
    private RawImage minjunOpenLayer;
    private RectTransform doyunCloseControl;
    private RectTransform minjunCloseControl;
    private Image cabinetImage;
    private RectTransform cabinetCloseButton;
    private RoomView cabinetView;
    public bool IsCabinetOpen => cabinetImage != null && cabinetImage.gameObject.activeSelf;
    public int NavigationHistoryDepth => history.Count;
    private RoomView InteractionView => IsCabinetOpen ? cabinetView : currentView;
    public bool IsInterviewRecordObjectVisible => interviewRecordObject != null && interviewRecordObject.gameObject.activeInHierarchy;

    public void Initialize(
        Room5GameController roomController,
        InventoryManager inventoryManager,
        Room5ImageLibrary imageLibrary)
    {
        controller = roomController;
        inventory = inventoryManager;
        library = imageLibrary;
        croppedNoteDetail = CropDetail(library.noteDetail, new Rect(438f, 254f, 660f, 515f));
        croppedStudentIdDetail = CropDetail(library.studentIdDetail, new Rect(384f, 258f, 770f, 510f));
        uiFont = CreateRuntimeFont();

        CreateCanvas();
        CreateNavigationChrome();
        CreateLockerWallLayers();
        CreateCabinetOverlay();
        CreateLockOverlay();
        CreateResultOverlays();
        RegisterHotspots();
        CreateInterviewRecordObject();
        CreateFieldChoice();
        InventoryItemPresentation record = InventoryItemPresentationCatalog.Get(InventoryItemType.InterviewRecord);
        inventory.SetPresentationOverride(this, InventoryItemType.InterviewRecord,
            new InventoryItemPresentation(record.DisplayName, record.ShortDescription, record.DetailDescription, InventoryCardAction.Read));
        var note = InventoryItemPresentationCatalog.Get(InventoryItemType.BetrayalNote);
        inventory.SetPresentationOverride(this, InventoryItemType.BetrayalNote,
            new InventoryItemPresentation(note.DisplayName, note.ShortDescription, note.DetailDescription, InventoryCardAction.Read));
        inventory.ItemUsed += HandleInventoryRead;

        inventory?.RegisterOutsideNavigation(this, position => backButton != null && backButton.gameObject.activeInHierarchy &&
            !fieldChoice.IsOpen && !endingOverlay.activeSelf && !controller.TimeExpired && !IsCabinetOpen &&
            !SceneEntryInputGuard.IsBlocked && RoomCountdownTimer.SharedRemainingSeconds > 0f &&
            RectTransformUtility.RectangleContainsScreenPoint(backButton, position, canvas.worldCamera));
        initialized = true;
        SetView(RoomView.Overview, false);
        ShowMessage("5번 방 시작. 칠판, 책상, 캐비넷을 조사하자. 남은 시간은 앞 방과 공유된다.");
    }

    private void Update()
    {
        if (SceneEntryInputGuard.IsBlocked) return;
        if (!initialized || Pointer.current == null)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();
        bool pressed = Pointer.current.press.wasPressedThisFrame;

        if (endingOverlay.activeSelf)
        {
            if (pressed && RectTransformUtility.RectangleContainsScreenPoint(
                    endingNextButton, pointerPosition, overlayCanvas.worldCamera))
                AdvanceEnding();
            return;
        }

        if (inventory != null && (inventory.ConsumedPointerDownThisFrame ||
            inventory.IsPointerOverInventory(pointerPosition)))
        {
            ClearHotspotHighlights();
            return;
        }

        if (controller.TimeExpired) return;
        if (unlockFeedbackPending)
        {
            ClearHotspotHighlights();
            return;
        }
        if (fieldChoice.IsOpen)
        {
            ClearHotspotHighlights();
            if (pressed) ProcessInspectionPointer(pointerPosition);
            return;
        }

        if (IsCabinetOpen && RectTransformUtility.RectangleContainsScreenPoint(
            cabinetCloseButton, pointerPosition, canvas.worldCamera))
        {
            ClearHotspotHighlights();
            if (pressed) CloseCabinet();
            return;
        }

        bool pointerOverBack = backButton.gameObject.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(backButton, pointerPosition, canvas.worldCamera);

        if (!pointerOverBack)
            UpdateHotspotHighlight(pointerPosition);
        else
            ClearHotspotHighlights();

        if (!pressed)
            return;

        if (pointerOverBack)
        {
            GoBack();
            return;
        }

        for (int i = hotspots.Count - 1; i >= 0; i--)
        {
            Hotspot hotspot = hotspots[i];
            if (!IsHotspotEnabled(hotspot))
                continue;

            if (!RectTransformUtility.RectangleContainsScreenPoint(
                    hotspot.rect, pointerPosition, canvas.worldCamera))
                continue;

            hotspot.action?.Invoke();
            return;
        }
    }

    public void RefreshCurrentView()
    {
        if (!hasCurrentView || sceneImage == null)
            return;

        sceneImage.sprite = GetSprite(currentView);
        if (IsCabinetOpen) cabinetImage.sprite = GetSprite(cabinetView);
        hintText.text = GetViewHint(InteractionView);
        RefreshInterviewRecordObject();
        RefreshLockerWallLayers();
    }

    public void ShowMessage(string message)
    {
        if (messageText == null)
            return;

        if (messageRoutine != null)
            StopCoroutine(messageRoutine);

        messageRoutine = null;
        messageText.text = string.Empty;
        messageBar.SetActive(false);
    }

    private void CreateInterviewRecordObject()
    {
        interviewRecordObject = CreateImage(imageFrame, "InterviewRecordObject", Color.white);
        interviewRecordObject.sprite = library.interviewRecordField;
        interviewRecordObject.preserveAspect = true;
        Image highlight = CreateImage(interviewRecordObject.rectTransform, "HoverHighlight", Color.clear);
        Stretch(highlight.rectTransform);
        AddHotspot(RoomView.Desks, interviewRecordObject.rectTransform, "면담 기록 확인", ShowInterviewRecord,
            () => !controller.InterviewRecordCollected, highlight);
        RefreshInterviewRecordObject();
    }

    private void RefreshInterviewRecordObject()
    {
        if (interviewRecordObject == null) return;
        bool visible = hasCurrentView && currentView == RoomView.Desks && !controller.InterviewRecordCollected;
        interviewRecordObject.gameObject.SetActive(visible);
        // The document belongs to the lower-center (fourth) desk. Match the displayed desk pose.
        bool deskShifted = controller.LastMovedDesk == 4 && library.movedDesks != null &&
            library.movedDesks.Length >= 4 && library.movedDesks[3] != null;
        SetNormalizedRect(interviewRecordObject.rectTransform, deskShifted ? 695f : 704f,
            deskShifted ? 663f : 550f, 139f, 169f);
    }

    public bool IsInterviewRecordReadingOpen => fieldChoice != null && fieldChoice.IsOpen &&
        inspectionImage.gameObject.activeSelf && inspectionImage.sprite == library.interviewRecordDetail;

    private void HandleInventoryRead(InventoryItemType type)
    {
        if (controller.TimeExpired || controller.EndingStarted) return;
        if (type == InventoryItemType.InterviewRecord) OpenInspection(library.interviewRecordDetail, true);
        else if (type == InventoryItemType.BetrayalNote) OpenInspection(croppedNoteDetail, true);
    }

    private void OnDestroy()
    {
        if (croppedNoteDetail != null) Destroy(croppedNoteDetail);
        if (croppedStudentIdDetail != null) Destroy(croppedStudentIdDetail);
        if (inventory == null) return;
        inventory.UnregisterOutsideNavigation(this);
        inventory.ItemUsed -= HandleInventoryRead;
        inventory.ClearPresentationOverride(this, InventoryItemType.InterviewRecord);
        inventory.ClearPresentationOverride(this, InventoryItemType.BetrayalNote);
    }

    public void ShowInterviewRecord() => AcquireAndInspect(InventoryItemType.InterviewRecord, library.interviewRecordDetail,
        controller.CollectInterviewRecord);

    public void ShowNote() => AcquireAndInspect(InventoryItemType.BetrayalNote, croppedNoteDetail, controller.CollectBetrayalNote);

    public void ShowDesks() => SetView(RoomView.Desks, true);

    private void CreateLockerWallLayers()
    {
        minjunOpenLayer = CreateLockerCrop("MinjunOpenLayer", library.minjunLockerWithStudentId, new Rect(860f, 125f, 230f, 760f));
        doyunOpenLayer = CreateLockerCrop("DoyunOpenLayer", library.doyunLocker, new Rect(660f, 125f, 230f, 760f));
        doyunCloseControl = CreateLockerClose("CloseDoyunLocker", 820f, controller.CloseDoyunLocker);
        minjunCloseControl = CreateLockerClose("CloseMinjunLocker", 1020f, controller.CloseMinjunLocker);
        RefreshLockerWallLayers();
    }

    private RawImage CreateLockerCrop(string name, Sprite sprite, Rect region)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        obj.transform.SetParent(imageFrame, false);
        RawImage image = obj.GetComponent<RawImage>();
        image.raycastTarget = false;
        SetNormalizedRect(image.rectTransform, region.x, region.y, region.width, region.height);
        SetLockerCrop(image, sprite, region);
        return image;
    }

    private static void SetLockerCrop(RawImage image, Sprite sprite, Rect region)
    {
        if (sprite == null) return;
        Rect art = sprite.rect;
        image.texture = sprite.texture;
        image.uvRect = new Rect((art.x + region.x / ImageWidth * art.width) / sprite.texture.width,
            (art.y + (1f - (region.y + region.height) / ImageHeight) * art.height) / sprite.texture.height,
            region.width / ImageWidth * art.width / sprite.texture.width,
            region.height / ImageHeight * art.height / sprite.texture.height);
    }

    private RectTransform CreateLockerClose(string name, float x, Action action)
    {
        Image button = CreateImage(imageFrame, name, Color.clear);
        SetNormalizedRect(button.rectTransform, x, 175f, 55f, 650f);
        AddHotspot(RoomView.Lockers, button.rectTransform, "캐비넷 닫기", action, null, button);
        return button.rectTransform;
    }

    private void RefreshLockerWallLayers()
    {
        if (doyunOpenLayer == null) return;
        bool wall = hasCurrentView && currentView == RoomView.Lockers && !IsCabinetOpen;
        doyunOpenLayer.gameObject.SetActive(wall && controller.DoyunLockerOpened);
        minjunOpenLayer.gameObject.SetActive(wall && controller.MinjunLockerOpened);
        SetLockerCrop(doyunOpenLayer, controller.BetrayalNoteCollected ? library.doyunLocker : library.doyunLockerWithNote,
            new Rect(660f, 125f, 230f, 760f));
        doyunCloseControl.gameObject.SetActive(wall && controller.DoyunLockerOpened);
        minjunCloseControl.gameObject.SetActive(wall && controller.MinjunLockerOpened);
    }

    private void CreateCabinetOverlay()
    {
        cabinetImage = CreateImage(imageFrame, "CabinetInspectionOverlay", Color.white);
        Stretch(cabinetImage.rectTransform);
        Image close = CreateImage(cabinetImage.rectTransform, "CloseCabinet", new Color(.02f, .02f, .025f, .9f));
        cabinetCloseButton = close.rectTransform;
        SetNormalizedRect(cabinetCloseButton, 34f, 30f, 172f, 68f);
        Text label = CreateText(cabinetCloseButton, "Label", "닫기", 27, TextAnchor.MiddleCenter, Color.white);
        Stretch(label.rectTransform, 8f);
        cabinetImage.gameObject.SetActive(false);
    }

    private void OpenCabinetView(RoomView view)
    {
        cabinetView = view;
        cabinetImage.sprite = GetSprite(view);
        cabinetImage.gameObject.SetActive(true);
        lockOverlay.SetActive(view == RoomView.DoyunLock);
        backButton.gameObject.SetActive(false);
        RefreshLockerWallLayers();
        ClearHotspotHighlights();
    }

    public void CloseCabinet()
    {
        if (unlockFeedbackPending || !IsCabinetOpen) return;
        cabinetImage.gameObject.SetActive(false);
        lockOverlay.SetActive(false);
        backButton.gameObject.SetActive(history.Count > 0);
        if (lockErrorRoutine != null) StopCoroutine(lockErrorRoutine);
        lockErrorRoutine = null;
        lockErrorVisible = false;
        messageBar.SetActive(false);
        RefreshLockerWallLayers();
        ClearHotspotHighlights();
    }

    public void ShowStudentId() => controller.BeginEnding();

    private void OpenStudentIdChoice() => controller.InspectStudentId();

    private void CreateFieldChoice()
    {
        fieldChoice = new FieldChoiceModal(imageFrame, uiFont, "Room5FieldModal", "FieldChoice",
            new[] { "Inspect", "Acquire", "Cancel" }, new Vector2(760f, 220f), new Vector2(220f, 55f),
            new Vector2(.5f, .78f), new Vector2(700f, 55f), 29,
            new Vector2(.5f, .53f), new Vector2(700f, 45f), 23,
            new[] { new Vector2(-245f, -65f), new Vector2(0f, -65f), new Vector2(245f, -65f) }, false);
        fieldPanel = fieldChoice.RootTransform.Find("FieldChoice").GetComponent<RectTransform>();
        Image viewport = CreateImage(fieldChoice.RootTransform, "RecordViewport", Color.clear);
        viewport.raycastTarget = true;
        recordViewport = viewport.rectTransform;
        recordViewport.anchorMin = recordViewport.anchorMax = new Vector2(.5f, .5f);
        recordViewport.sizeDelta = new Vector2(1000f, 760f);
        viewport.gameObject.AddComponent<RectMask2D>();
        recordScroll = viewport.gameObject.AddComponent<ScrollRect>();
        recordScroll.viewport = recordViewport;
        recordScroll.horizontal = false;
        recordScroll.vertical = true;
        recordScroll.movementType = ScrollRect.MovementType.Clamped;
        recordScroll.scrollSensitivity = 65f;
        recordViewport.gameObject.SetActive(false);
        inspectionImage = CreateImage(fieldChoice.RootTransform, "InspectionImage", Color.white);
        inspectionImage.preserveAspect = true;
        inspectionImage.rectTransform.anchorMin = inspectionImage.rectTransform.anchorMax = new Vector2(.5f, .64f);
        inspectionImage.rectTransform.sizeDelta = new Vector2(900f, 600f);
        inspectionImage.gameObject.SetActive(false);
    }

    private void ResetFieldChoice()
    {
        inventory?.CloseInventory();
        inspectionImage.gameObject.SetActive(false);
        fieldPanel.anchorMin = fieldPanel.anchorMax = new Vector2(.5f, .5f);
        fieldPanel.anchoredPosition = Vector2.zero;
    }

    private void SetInspection(Sprite sprite)
    {
        inventory?.CloseInventory();
        bool isRecord = sprite != null && sprite == library.interviewRecordDetail;
        recordScroll.StopMovement();
        recordViewport.gameObject.SetActive(isRecord);
        RectTransform content = inspectionImage.rectTransform;
        content.SetParent(isRecord ? recordViewport : fieldChoice.RootTransform, false);
        content.anchorMin = content.anchorMax = isRecord ? new Vector2(.5f, 1f) : new Vector2(.5f, .64f);
        content.pivot = isRecord ? new Vector2(.5f, 1f) : new Vector2(.5f, .5f);
        content.sizeDelta = isRecord
            ? new Vector2(1000f, 1000f * sprite.rect.height / sprite.rect.width)
            : new Vector2(900f, 600f);
        content.anchoredPosition = Vector2.zero;
        recordScroll.content = isRecord ? content : null;
        inspectionImage.sprite = sprite;
        inspectionImage.gameObject.SetActive(true);
        fieldPanel.anchorMin = fieldPanel.anchorMax = new Vector2(.5f, .14f);
        fieldPanel.anchoredPosition = Vector2.zero;
    }

    private void AcquireAndInspect(InventoryItemType item, Sprite sprite, Action acquire)
    {
        if (controller.TimeExpired || controller.EndingStarted) return;
        acquire();
        if (inventory.HasItem(item)) OpenInspection(sprite, false);
    }

    private static Sprite CropDetail(Sprite source, Rect area)
    {
        if (source == null) return null;
        Rect r = source.rect;
        return Sprite.Create(source.texture, new Rect(r.x + area.x / ImageWidth * r.width,
            r.y + (1f - (area.y + area.height) / ImageHeight) * r.height,
            area.width / ImageWidth * r.width, area.height / ImageHeight * r.height),
            new Vector2(.5f, .5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    private void OpenInspection(Sprite sprite, bool returnToInventory)
    {
        readingReturnsToInventory = returnToInventory;
        SetInspection(sprite);
        fieldChoice.Open();
        fieldPanel.gameObject.SetActive(false);
    }

    public bool ProcessInspectionPointer(Vector2 position)
    {
        if (!fieldChoice.IsOpen || !inspectionImage.gameObject.activeSelf || controller.TimeExpired || controller.EndingStarted) return false;
        if (inventory != null && (inventory.ConsumedPointerDownThisFrame || inventory.IsPointerOverInventory(position))) return false;
        if (recordViewport.gameObject.activeSelf)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(recordViewport, position, canvas.worldCamera)) return false;
            fieldChoice.Close();
            if (readingReturnsToInventory) inventory.OpenInventory();
            return true;
        }
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(inspectionImage.rectTransform, position, canvas.worldCamera, out Vector2 local)) return false;
        Rect rect = inspectionImage.rectTransform.rect;
        Vector2 size = rect.size;
        if (inspectionImage.sprite != null)
        {
            float aspect = inspectionImage.sprite.rect.width / inspectionImage.sprite.rect.height;
            if (size.x / size.y > aspect) size.x = size.y * aspect;
            else size.y = size.x / aspect;
        }
        if (new Rect(rect.center - size * .5f, size).Contains(local)) return false;
        fieldChoice.Close();
        if (readingReturnsToInventory) inventory.OpenInventory();
        return true;
    }

    public void ShowEnding()
    {
        fieldChoice.Close();
        if (endingStudentIdImage == null)
        {
            endingStudentIdImage = CreateImage(endingOverlay.GetComponent<RectTransform>(), "EndingStudentId", Color.white);
            endingStudentIdImage.preserveAspect = true;
            endingStudentIdImage.raycastTarget = false;
            endingStudentIdImage.rectTransform.anchorMin = endingStudentIdImage.rectTransform.anchorMax = new Vector2(.5f, .55f);
            endingStudentIdImage.rectTransform.sizeDelta = new Vector2(900f, 580f);
        }
        endingStudentIdImage.sprite = croppedStudentIdDetail;
        endingPage = 0;
        RefreshEndingPage();
        endingOverlay.SetActive(true);
    }

    private void CreateCanvas()
    {
        // Room hotspots poll input directly, but ScrollRect needs UI event dispatch.
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            eventSystem = new GameObject("Room5EventSystem").AddComponent<EventSystem>();
        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        GameObject canvasObject = new GameObject("Room5Canvas");
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ImageWidth, ImageHeight);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();

        Image blackBackground = CreateImage(canvasRect, "LetterboxBackground", Color.black);
        Stretch(blackBackground.rectTransform);

        GameObject frameObject = new GameObject("ImageFrame");
        frameObject.transform.SetParent(canvasRect, false);
        imageFrame = frameObject.AddComponent<RectTransform>();
        Stretch(imageFrame);

        AspectRatioFitter aspectRatio = frameObject.AddComponent<AspectRatioFitter>();
        aspectRatio.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspectRatio.aspectRatio = ImageWidth / ImageHeight;

        sceneImage = CreateImage(imageFrame, "SceneImage", Color.white);
        Stretch(sceneImage.rectTransform);
        sceneImage.preserveAspect = false;
    }

    private void CreateNavigationChrome()
    {
        Image backBackground = CreateImage(imageFrame, "BackButton",
            new Color(0.02f, 0.02f, 0.025f, 0.84f));
        backButton = backBackground.rectTransform;
        SetNormalizedRect(backButton, 34f, 30f, 172f, 68f);
        Text backText = CreateText(backButton, "Label", "← 뒤로", 27,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(backText.rectTransform, 8f);

        Image titleBackground = CreateImage(imageFrame, "ScreenTitleBackground",
            new Color(0.02f, 0.02f, 0.025f, 0.76f));
        SetNormalizedRect(titleBackground.rectTransform, 602f, 28f, 330f, 64f);
        screenTitle = CreateText(titleBackground.rectTransform, "ScreenTitle", string.Empty, 28,
            TextAnchor.MiddleCenter, new Color(0.95f, 0.88f, 0.72f, 1f));
        Stretch(screenTitle.rectTransform, 8f);
        titleBackground.gameObject.SetActive(false);

        Image hintBackground = CreateImage(imageFrame, "HintBackground",
            new Color(0.015f, 0.018f, 0.028f, 0.86f));
        SetNormalizedRect(hintBackground.rectTransform, 270f, 952f, 996f, 54f);
        hintText = CreateText(hintBackground.rectTransform, "Hint", string.Empty, 22,
            TextAnchor.MiddleCenter, new Color(0.9f, 0.86f, 0.77f, 1f));
        Stretch(hintText.rectTransform, 10f);
        hintBackground.gameObject.SetActive(false);

        Image messageBackground = CreateImage(imageFrame, "MessageBar",
            new Color(0.015f, 0.014f, 0.019f, 0.95f));
        messageBar = messageBackground.gameObject;
        SetNormalizedRect(messageBackground.rectTransform, 268f, 824f, 1000f, 112f);
        messageText = CreateText(messageBackground.rectTransform, "Message", string.Empty, 27,
            TextAnchor.MiddleCenter, new Color(0.98f, 0.93f, 0.82f, 1f));
        Stretch(messageText.rectTransform, 24f);
        messageBar.SetActive(false);
    }

    private void CreateLockOverlay()
    {
        GameObject root = new GameObject("DoyunLockControls");
        root.transform.SetParent(imageFrame, false);
        RectTransform rootRect = root.AddComponent<RectTransform>();
        Stretch(rootRect);
        lockOverlay = root;

        float[] digitX = { 623f, 692f, 761f, 830f };
        for (int i = 0; i < lockDigitTexts.Length; i++)
        {
            int digitIndex = i;
            Image digitButton = CreateImage(rootRect, $"LockDigit{i + 1}",
                new Color(0.03f, 0.025f, 0.018f, 0.78f));
            SetNormalizedRect(digitButton.rectTransform, digitX[i], 620f, 62f, 106f);
            lockDigitTexts[i] = CreateText(digitButton.rectTransform, "Digit", "0", 42,
                TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.28f, 1f));
            Stretch(lockDigitTexts[i].rectTransform, 3f);
            AddHotspot(RoomView.DoyunLock, digitButton.rectTransform,
                $"{i + 1}번째 숫자 돌리기", () => CycleLockDigit(digitIndex), null, digitButton);
        }

        Image resetButton = CreateImage(rootRect, "LockResetButton",
            new Color(0.12f, 0.12f, 0.15f, 0.92f));
        SetNormalizedRect(resetButton.rectTransform, 570f, 780f, 170f, 68f);
        Text resetText = CreateText(resetButton.rectTransform, "Label", "초기화", 25,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(resetText.rectTransform, 6f);
        AddHotspot(RoomView.DoyunLock, resetButton.rectTransform,
            "입력한 숫자 초기화", ResetLockDigits, null, resetButton);


        lockOverlay.SetActive(false);
    }

    private void CreateResultOverlays()
    {
        GameObject canvasObject = new GameObject("Room5ResultCanvas");
        canvasObject.transform.SetParent(transform, false);
        overlayCanvas = canvasObject.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        overlayCanvas.sortingOrder = 300;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ImageWidth, ImageHeight);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();

        Image endingBackground = CreateImage(canvasRect, "EndingOverlay",
            new Color(0.006f, 0.007f, 0.012f, 0.985f));
        endingOverlay = endingBackground.gameObject;
        Stretch(endingBackground.rectTransform);

        endingTitle = CreateText(endingBackground.rectTransform, "EndingTitle", string.Empty, 62,
            TextAnchor.MiddleCenter, new Color(0.86f, 0.68f, 0.24f, 1f));
        SetNormalizedRect(endingTitle.rectTransform, 270f, 160f, 996f, 115f);

        endingBody = CreateText(endingBackground.rectTransform, "EndingBody", string.Empty, 32,
            TextAnchor.MiddleCenter, new Color(0.92f, 0.9f, 0.84f, 1f));
        SetNormalizedRect(endingBody.rectTransform, 290f, 300f, 956f, 390f);

        endingPageText = CreateText(endingBackground.rectTransform, "Page", string.Empty, 20,
            TextAnchor.MiddleCenter, new Color(0.55f, 0.55f, 0.58f, 1f));
        SetNormalizedRect(endingPageText.rectTransform, 668f, 710f, 200f, 42f);

        Image nextButton = CreateImage(endingBackground.rectTransform, "EndingNextButton",
            new Color(0.44f, 0.25f, 0.08f, 0.96f));
        endingNextButton = nextButton.rectTransform;
        SetNormalizedRect(endingNextButton, 618f, 790f, 300f, 84f);
        endingButtonText = CreateText(endingNextButton, "Label", "다음", 29,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(endingButtonText.rectTransform, 8f);
        endingOverlay.SetActive(false);
    }

    private void RegisterHotspots()
    {
        AddPixelHotspot(RoomView.Overview, 15f, 165f, 350f, 700f,
            "왼쪽 벽의 캐비넷 살펴보기", () => SetView(RoomView.Lockers, true));
        AddPixelHotspot(RoomView.Overview, 1180f, 135f, 356f, 500f,
            "닫힌 오른쪽 칠판을 자세히 살펴보기", () => SetView(RoomView.RightWall, true));
        AddPixelHotspot(RoomView.Overview, 375f, 455f, 790f, 510f,
            "책상을 위에서 살펴보기", ShowDesks);
        AddPixelHotspot(RoomView.RightWall, 335f, 165f, 900f, 620f,
            "칠판 뒤의 글씨 확인", controller.OpenBlackboard, () => !controller.BlackboardOpened);

        AddPixelHotspot(RoomView.Lockers, 657f, 150f, 195f, 710f,
            "강도윤의 사물함 열기", OpenDoyunLocker, () => !controller.DoyunLockerOpened);
        AddPixelHotspot(RoomView.Lockers, 890f, 150f, 163f, 710f,
            "김민준의 사물함 열기", controller.OpenMinjunLocker, () => !controller.MinjunLockerOpened);

        AddPixelHotspot(RoomView.Lockers, 690f, 730f, 120f, 130f,
            "사물함 안의 구겨진 쪽지 확인", ShowNote,
            () => controller.DoyunLockerOpened && !controller.BetrayalNoteCollected);

        AddPixelHotspot(RoomView.Desks, 425f, 140f, 330f, 300f,
            "1번 책상 움직이기", () => controller.MoveDesk(1), () => controller.CanMoveDesks);
        AddPixelHotspot(RoomView.Desks, 755f, 140f, 330f, 300f,
            "2번 책상 움직이기", () => controller.MoveDesk(2), () => controller.CanMoveDesks);
        AddPixelHotspot(RoomView.Desks, 235f, 430f, 370f, 380f,
            "3번 책상 움직이기", () => controller.MoveDesk(3), () => controller.CanMoveDesks && !controller.HasMovedDesk(3));
        AddPixelHotspot(RoomView.Desks, 590f, 525f, 365f, 285f,
            "4번 책상 움직이기", () => controller.MoveDesk(4), () => controller.CanMoveDesks);
        AddPixelHotspot(RoomView.Desks, 940f, 425f, 360f, 390f,
            "5번 책상 움직이기", () => controller.MoveDesk(5), () => controller.CanMoveDesks);

        AddPixelHotspot(RoomView.Lockers, 875f, 740f, 130f, 120f,
            "민준의 학생증 확인", OpenStudentIdChoice, () => controller.MinjunLockerOpened);

        AddPixelHotspot(RoomView.StudentId, 380f, 245f, 780f, 535f,
            "학생증을 확인하고 엔딩 보기", controller.BeginEnding);
    }

    private void OpenDoyunLocker()
    {
        if (controller.DoyunLockerUnlocked)
        {
            controller.OpenDoyunLocker();
            return;
        }

        ResetLockDigits();
        OpenCabinetView(RoomView.DoyunLock);
        ShowMessage("네 자리 자물쇠다. 각 숫자판을 눌러 비밀번호를 맞추자.");
    }

    private void CycleLockDigit(int index)
    {
        if (unlockFeedbackPending || controller.TimeExpired || controller.EndingStarted) return;
        lockDigits[index] = (lockDigits[index] + 1) % 10;
        RefreshLockDigits();
        if (controller.MatchesDoyunPassword(string.Concat(lockDigits[0], lockDigits[1], lockDigits[2], lockDigits[3])))
            SubmitDoyunLock();
    }

    private void ResetLockDigits()
    {
        for (int i = 0; i < lockDigits.Length; i++)
            lockDigits[i] = 0;
        RefreshLockDigits();
    }

    private void RefreshLockDigits()
    {
        for (int i = 0; i < lockDigitTexts.Length; i++)
        {
            if (lockDigitTexts[i] != null)
                lockDigitTexts[i].text = lockDigits[i].ToString();
        }
    }

    private void SubmitDoyunLock()
    {
        if (unlockFeedbackPending) return;
        string enteredPassword = string.Concat(lockDigits[0], lockDigits[1], lockDigits[2], lockDigits[3]);
        if (controller.SubmitDoyunPassword(enteredPassword))
        {
            if (lockErrorRoutine != null) StopCoroutine(lockErrorRoutine);
            lockErrorRoutine = null;
            lockErrorVisible = false;
            unlockFeedbackPending = true;
            RefreshCurrentView();
            StartCoroutine(FinishLockerUnlock());
            return;
        }

        if (lockErrorRoutine != null)
            StopCoroutine(lockErrorRoutine);
        lockErrorRoutine = StartCoroutine(ShowWrongLockBriefly());
    }

    private IEnumerator FinishLockerUnlock()
    {
        yield return new WaitForSecondsRealtime(InteractionTimingSettings.Current.UnlockDelay);
        unlockFeedbackPending = false;
        if (controller.TimeExpired || controller.EndingStarted) yield break;
        controller.OpenDoyunLocker();
        CloseCabinet();
        RefreshCurrentView();
    }

    private IEnumerator ShowWrongLockBriefly()
    {
        lockErrorVisible = true;
        RefreshCurrentView();
        yield return new WaitForSecondsRealtime(0.65f);
        lockErrorVisible = false;
        RefreshCurrentView();
        lockErrorRoutine = null;
    }

    private void SetView(RoomView nextView, bool rememberCurrent)
    {
        if (hasCurrentView && nextView == currentView)
            return;

        if (rememberCurrent && hasCurrentView)
            history.Push(currentView);

        currentView = nextView;
        hasCurrentView = true;
        sceneImage.sprite = GetSprite(nextView);
        screenTitle.text = GetViewTitle(nextView);
        hintText.text = GetViewHint(nextView);
        backButton.gameObject.SetActive(history.Count > 0);
        lockOverlay.SetActive(nextView == RoomView.DoyunLock);
        RefreshInterviewRecordObject();
        RefreshLockerWallLayers();
        ClearHotspotHighlights();
    }

    private void GoBack()
    {
        if (history.Count == 0)
            return;

        RoomView previousView = history.Pop();
        SetView(previousView, false);
    }

    private Sprite GetSprite(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview:
                return controller.InterviewRecordCollected ? library.overviewWithoutPaper : library.overview;
            case RoomView.RightWall:
                return controller.BlackboardOpened ? library.rightWallOpened : library.rightWall;
            case RoomView.Lockers:
                return library.lockers;
            case RoomView.DoyunLock:
                return lockErrorVisible && library.doyunLockWrong != null
                    ? library.doyunLockWrong
                    : library.doyunLock;
            case RoomView.DoyunLocker:
                return controller.BetrayalNoteCollected ? library.doyunLocker : library.doyunLockerWithNote;
            case RoomView.Note:
                return library.noteDetail;
            case RoomView.Desks:
                if (controller.LastMovedDesk > 0 &&
                    controller.LastMovedDesk <= library.movedDesks.Length)
                    return library.movedDesks[controller.LastMovedDesk - 1];
                return library.desksWithoutPaper;
            case RoomView.InterviewRecord:
                return library.interviewRecordDetail;
            case RoomView.MinjunLocker:
                return library.minjunLockerWithStudentId;
            case RoomView.StudentId:
                return library.studentIdDetail;
            default:
                return library.overview;
        }
    }

    private static string GetViewTitle(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview: return "5번 방 · 교실";
            case RoomView.RightWall: return "오른쪽 칠판";
            case RoomView.Lockers: return "학생 캐비넷";
            case RoomView.DoyunLock: return "강도윤의 자물쇠";
            case RoomView.DoyunLocker: return "강도윤의 캐비넷";
            case RoomView.Note: return "배신을 모의한 쪽지";
            case RoomView.Desks: return "다섯 개의 책상";
            case RoomView.InterviewRecord: return "면담 기록";
            case RoomView.MinjunLocker: return "김민준의 캐비넷";
            case RoomView.StudentId: return "김민준 학생증";
            default: return string.Empty;
        }
    }

    private string GetViewHint(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview:
                return "왼쪽 캐비넷 · 오른쪽 칠판 · 책상 · 면담 기록을 눌러 조사";
            case RoomView.RightWall:
                return controller.BlackboardOpened
                    ? "열린 칠판 뒤에 숨겨진 글씨를 확인"
                    : "칠판 중심을 눌러 열기";
            case RoomView.Lockers:
                return "강도윤 또는 김민준의 캐비넷을 눌러 확인";
            case RoomView.DoyunLock:
                return "각 숫자를 눌러 변경 · 초기화 또는 자물쇠 열기";
            case RoomView.DoyunLocker:
                return controller.BetrayalNoteCollected
                    ? "도윤의 사물함은 비어 있다"
                    : "바닥의 구겨진 쪽지를 눌러 습득";
            case RoomView.Note:
                return "쪽지의 글씨체와 다섯 책상의 낙서를 대조해 보자";
            case RoomView.Desks:
                if (controller.MinjunLockerUnlocked)
                    return "민준의 캐비넷 잠금이 해제됐다. 뒤로 가서 캐비넷을 확인";
                return controller.BetrayalNoteCollected
                    ? "쪽지와 같은 글씨체의 책상을 선택 · 오답은 1분 차감"
                    : "민준의 책상을 움직이시오 · 다른 책상은 1분 차감";
            case RoomView.InterviewRecord:
                return "면담 내용을 읽은 뒤 뒤로 이동";
            case RoomView.MinjunLocker:
                return "캐비넷 안의 학생증을 눌러 확인";
            case RoomView.StudentId:
                return "학생증을 한 번 더 눌러 엔딩 크레딧 시작";
            default:
                return "왼쪽 위 ‘뒤로’를 눌러 이전 화면으로 이동";
        }
    }

    private void UpdateHotspotHighlight(Vector2 pointerPosition)
    {
        ClearHotspotHighlights();

        for (int i = hotspots.Count - 1; i >= 0; i--)
        {
            Hotspot hotspot = hotspots[i];
            if (!IsHotspotEnabled(hotspot))
                continue;

            if (!RectTransformUtility.RectangleContainsScreenPoint(
                    hotspot.rect, pointerPosition, canvas.worldCamera))
                continue;

            if (hotspot.highlight != null)
                HotspotVisualSettings.Current.ApplyHover(hotspot.highlight, hotspot.normalColor);
            hintText.text = hotspot.hoverText;
            return;
        }

        hintText.text = GetViewHint(InteractionView);
    }

    private void ClearHotspotHighlights()
    {
        foreach (Hotspot hotspot in hotspots)
        {
            if (hotspot.highlight != null)
                hotspot.highlight.color = hotspot.normalColor;
        }
    }

    private bool IsHotspotEnabled(Hotspot hotspot)
    {
        return hotspot.view == InteractionView &&
               hotspot.rect.gameObject.activeInHierarchy &&
               (hotspot.isEnabled == null || hotspot.isEnabled());
    }

    private void AdvanceEnding()
    {
        // Final page is a terminal clear display, not a restart control.
        if (endingPage >= 2) return;

        endingPage++;
        RefreshEndingPage();
    }

    private void RefreshEndingPage()
    {
        if (endingStudentIdImage != null) endingStudentIdImage.gameObject.SetActive(endingPage == 0);
        endingBody.gameObject.SetActive(endingPage != 0);
        endingPageText.text = $"{endingPage + 1} / 3";
        endingButtonText.text = endingPage == 2 ? "게임 클리어" : "다음";

        switch (endingPage)
        {
            case 0:
                endingTitle.text = "마지막 진실";
                endingBody.text =
                    "민준의 학생증을 발견했다.\n\n" +
                    "칠판 뒤의 글씨와 배신을 모의한 쪽지,\n" +
                    "그리고 책상 위에 남은 필체가 하나의 진실을 가리킨다.";
                break;
            case 1:
                endingTitle.text = "그날의 진실";
                endingBody.text =
                    "모두가 아무 일 없었다는 듯 졸업했지만,\n" +
                    "민준의 이름만은 그날의 교실에 남아 있었다.\n\n" +
                    "마지막 캐비넷이 열리며 멈춰 있던 시간이 다시 흐르기 시작한다.";
                break;
            default:
                endingTitle.text = "ENDING CREDITS";
                endingBody.text =
                    "ROOM 1–5 ESCAPE PROJECT\n\n" +
                    "기획팀  ·  아트팀  ·  개발팀\n\n" +
                    "함께해 주셔서 감사합니다.\n\nTHE END";
                break;
        }
    }

    private void AddPixelHotspot(
        RoomView view,
        float x,
        float y,
        float width,
        float height,
        string hoverText,
        Action action,
        Func<bool> isEnabled = null)
    {
        Image highlight = CreateImage(imageFrame, $"Hotspot_{view}_{hotspots.Count}", Color.clear);
        SetNormalizedRect(highlight.rectTransform, x, y, width, height);
        AddHotspot(view, highlight.rectTransform, hoverText, action, isEnabled, highlight);
    }

    private void AddHotspot(
        RoomView view,
        RectTransform rect,
        string hoverText,
        Action action,
        Func<bool> isEnabled = null,
        Image highlight = null)
    {
        hotspots.Add(new Hotspot
        {
            view = view,
            rect = rect,
            highlight = highlight,
            hoverText = hoverText,
            action = action,
            isEnabled = isEnabled,
            normalColor = highlight != null ? highlight.color : Color.clear
        });
    }

    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(InteractionTimingSettings.Current.MessageDuration);
        messageBar.SetActive(false);
        messageRoutine = null;
    }

    private Image CreateImage(RectTransform parent, string objectName, Color color)
    {
        GameObject imageObject = new GameObject(objectName);
        imageObject.transform.SetParent(parent, false);
        imageObject.AddComponent<RectTransform>();
        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text CreateText(
        RectTransform parent,
        string objectName,
        string content,
        int fontSize,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        textObject.AddComponent<RectTransform>();
        Text text = textObject.AddComponent<Text>();
        text.font = uiFont;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static void SetNormalizedRect(
        RectTransform rect,
        float x,
        float y,
        float width,
        float height)
    {
        Vector2 min = new Vector2(x / ImageWidth, 1f - (y + height) / ImageHeight);
        Vector2 max = new Vector2((x + width) / ImageWidth, 1f - y / ImageHeight);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect, float margin = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(margin, margin);
        rect.offsetMax = new Vector2(-margin, -margin);
    }

    private static Font CreateRuntimeFont()
    {
        return GameUiFont.Current;
    }
}
