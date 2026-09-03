using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Room1ImageNavigationUI : MonoBehaviour, IRoom1View
{
    private enum RoomView
    {
        Overview,
        Desk,
        RightWall,
        Door,
        DoorKeypad,
        TodoList,
        Newspaper,
        DailySchedule,
        Drawer,
        UsbDrawer,
        UsbDetail,
        PhotoDrawer,
        Phone,
        PhoneHome,
        PhoneMessages,
        PhoneGallery
    }

    private enum FieldItemKind
    {
        None,
        PhotoFragment,
        Usb,
        Phone,
        Newspaper
    }

    private sealed class Hotspot
    {
        public RoomView view;
        public RectTransform rect;
        public Image highlight;
        public Action action;
        public Func<bool> isEnabled;
        public string hoverText;
    }

    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;
    private const float MagnifierSize = 300f;
    private const float MagnifierZoom = 2.2f;

    private readonly List<Hotspot> hotspots = new List<Hotspot>();
    private ContextualImageSurface<RoomView, RectTransform> contextualSurface;

    private Room1GameController controller;
    private InventoryManager inventory;
    private Room1ImageLibrary library;
    private Canvas canvas;
    private RectTransform imageFrame;
    private Image sceneImage;
    private Font uiFont;
    private RoomView currentView;
    private bool hasCurrentView;
    private RectTransform backButton;
    private Text screenTitle;
    private Text hintText;
    private GameObject messageBar;
    private Text messageText;
    private Coroutine messageRoutine;
    private GameObject passwordDisplayObject;
    private Text passwordDisplayText;
    private GameObject doorStatusObject;
    private Text doorStatusText;
    private GameObject clearOverlay;
    private RectTransform magnifierButton;
    private Text magnifierButtonText;
    private RectTransform magnifierRoot;
    private RectTransform magnifierContent;
    private Image magnifierSceneImage;
    private Image magnifierHiddenImage;
    private Sprite magnifierMaskSprite;
    private Sprite magnifierBorderSprite;
    private Texture2D magnifierMaskTexture;
    private Texture2D magnifierBorderTexture;
    private bool magnifierEnabled;
    private GameObject phoneLayer;
    private Image phoneLayerImage;
    private Text phoneLayerLabel;
    private GameObject newspaperLayer;
    private Image newspaperLayerImage;
    private Text newspaperLayerLabel;
    private GameObject leftDrawerLayer;
    private GameObject rightDrawerLayer;
    private GameObject photoFragmentLayer;
    private Image photoFragmentLayerImage;
    private Text photoFragmentLayerLabel;
    private GameObject usbLayer;
    private Image usbLayerImage;
    private Text usbLayerLabel;
    private GameObject fieldItemChoiceOverlay;
    private GameObject fieldItemInspectOverlay;
    private Text fieldChoiceTitle;
    private Text fieldChoiceDescription;
    private Text fieldInspectTitle;
    private Text fieldInspectDescription;
    private Image fieldInspectVisual;
    private Text fieldInspectVisualLabel;
    private RectTransform fieldChoiceInspectButton;
    private RectTransform fieldChoiceAcquireButton;
    private RectTransform fieldChoiceCancelButton;
    private RectTransform fieldInspectAcquireButton;
    private RectTransform fieldInspectCloseButton;
    private FieldItemKind activeFieldItem;
    private string enteredPassword = string.Empty;
    private bool initialized;

    public bool HasMagnifier => magnifierButton != null && magnifierRoot != null;
    public bool IsOverviewView => hasCurrentView && currentView == RoomView.Overview;
    public bool IsDeskView => hasCurrentView && currentView == RoomView.Desk;
    public bool IsPhoneView => hasCurrentView &&
        (currentView == RoomView.Phone || currentView == RoomView.PhoneHome);
    public bool IsNewspaperView => hasCurrentView && currentView == RoomView.Newspaper;
    public bool PhoneLayerVisible => phoneLayer != null && phoneLayer.activeSelf;
    public bool PhoneHotspotEnabled => initialized && IsOverviewView && !OwnsPhone();
    public bool NewspaperLayerVisible => newspaperLayer != null && newspaperLayer.activeSelf;
    public bool NewspaperHotspotEnabled => initialized && IsDeskView && !OwnsNewspaper();
    public bool LeftDrawerLayerVisible => leftDrawerLayer != null && leftDrawerLayer.activeSelf;
    public bool RightDrawerLayerVisible => rightDrawerLayer != null && rightDrawerLayer.activeSelf;
    public bool PhotoFragmentLayerVisible => photoFragmentLayer != null && photoFragmentLayer.activeSelf;
    public bool PhotoFragmentHotspotEnabled => initialized && IsDeskView &&
        controller.LeftDrawerOpen && !OwnsPhotoFragment();
    public bool UsbLayerVisible => usbLayer != null && usbLayer.activeSelf;
    public bool UsbHotspotEnabled => initialized && IsDeskView &&
        controller.RightDrawerOpen && !OwnsUsb();
    public bool PhotoFragmentChoiceOpen => activeFieldItem == FieldItemKind.PhotoFragment &&
        fieldItemChoiceOverlay != null && fieldItemChoiceOverlay.activeSelf;
    public bool PhotoFragmentInspectOpen => activeFieldItem == FieldItemKind.PhotoFragment &&
        fieldItemInspectOverlay != null && fieldItemInspectOverlay.activeSelf;
    public bool UsbChoiceOpen => activeFieldItem == FieldItemKind.Usb &&
        fieldItemChoiceOverlay != null && fieldItemChoiceOverlay.activeSelf;
    public bool UsbInspectOpen => activeFieldItem == FieldItemKind.Usb &&
        fieldItemInspectOverlay != null && fieldItemInspectOverlay.activeSelf;
    public bool UsbInspectUsesLibrarySprite => UsbInspectOpen &&
        fieldInspectVisual != null && fieldInspectVisual.sprite == library.usbItem;
    public bool PhoneChoiceOpen => activeFieldItem == FieldItemKind.Phone &&
        fieldItemChoiceOverlay != null && fieldItemChoiceOverlay.activeSelf;
    public bool PhoneInspectOpen => activeFieldItem == FieldItemKind.Phone &&
        fieldItemInspectOverlay != null && fieldItemInspectOverlay.activeSelf;
    public bool PhoneInspectUsesLibrarySprite => PhoneInspectOpen &&
        fieldInspectVisual != null && fieldInspectVisual.sprite == library.phoneItem;
    public bool NewspaperChoiceOpen => activeFieldItem == FieldItemKind.Newspaper &&
        fieldItemChoiceOverlay != null && fieldItemChoiceOverlay.activeSelf;
    public bool NewspaperInspectOpen => activeFieldItem == FieldItemKind.Newspaper &&
        fieldItemInspectOverlay != null && fieldItemInspectOverlay.activeSelf;
    public bool NewspaperInspectUsesLibrarySprite => NewspaperInspectOpen &&
        fieldInspectVisual != null && fieldInspectVisual.sprite == library.newspaperItem;
    private bool FieldItemOverlayOpen => fieldItemChoiceOverlay != null &&
        (fieldItemChoiceOverlay.activeSelf || fieldItemInspectOverlay.activeSelf);

    public void Initialize(
        Room1GameController roomController,
        InventoryManager inventoryManager,
        Room1ImageLibrary imageLibrary)
    {
        controller = roomController;
        inventory = inventoryManager;
        library = imageLibrary;
        uiFont = CreateRuntimeFont();

        CreateCanvas();
        CreateNavigationChrome();
        CreatePhoneOverlays();
        CreateDoorStatus();
        CreateDeskDrawerUI();
        CreateClearOverlay();
        contextualSurface = new ContextualImageSurface<RoomView, RectTransform>(IsRoomInteractionBlockedForHotspots);
        contextualSurface.SetHighlightClearer(ClearHotspotHighlightById);
        RegisterHotspots();
        CreateMagnifier();

        if (inventory != null)
            inventory.ItemAdded += HandleItemAdded;

        initialized = true;
        SetView(RoomView.Overview, false);
        ShowMessage("방 안의 책상, 문, 오른쪽 벽을 눌러 자세히 살펴보자.");
    }

    private void Update()
    {
        if (!initialized || Pointer.current == null)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();

        if (IsPointerBlockedByInventory(pointerPosition))
        {
            magnifierRoot.gameObject.SetActive(false);
            ClearHotspotHighlights();
            return;
        }

        if (FieldItemOverlayOpen)
        {
            magnifierRoot.gameObject.SetActive(false);
            ClearHotspotHighlights();

            if (Pointer.current.press.wasPressedThisFrame)
                HandleFieldItemOverlayPointer(pointerPosition);

            return;
        }

        bool pointerOverBack = backButton.gameObject.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(backButton, pointerPosition, canvas.worldCamera);
        bool pointerOverMagnifierButton = RectTransformUtility.RectangleContainsScreenPoint(
            magnifierButton, pointerPosition, canvas.worldCamera);

        UpdateMagnifier(pointerPosition, pointerOverBack || pointerOverMagnifierButton);

        if (magnifierEnabled)
        {
            ClearHotspotHighlights();
            hintText.text = magnifierHiddenImage.sprite != null
                ? "렌즈 안에서만 보이는 단서를 찾아보자 · 돋보기 끄기로 이동 모드 복귀"
                : "화면을 움직이며 확대해서 살펴보자 · 돋보기 끄기로 이동 모드 복귀";
        }
        else
        {
            UpdateHotspotHighlight(pointerPosition);
        }

        if (!Pointer.current.press.wasPressedThisFrame || clearOverlay.activeSelf)
            return;

        if (pointerOverBack)
        {
            GoBack();
            return;
        }

        if (pointerOverMagnifierButton)
        {
            ToggleMagnifier();
            return;
        }

        // 돋보기로 조사하는 동안에는 아래의 화면 이동 지점이 실수로 눌리지 않습니다.
        if (magnifierEnabled)
            return;

        for (int i = hotspots.Count - 1; i >= 0; i--)
        {
            Hotspot hotspot = hotspots[i];
            if (!IsHotspotEnabled(hotspot))
                continue;

            if (!RectTransformUtility.RectangleContainsScreenPoint(hotspot.rect, pointerPosition, canvas.worldCamera))
                continue;

            hotspot.action?.Invoke();
            return;
        }
    }

    public bool IsPointerBlockedByInventory(Vector2 screenPosition)
    {
        // A consumed outside click stays blocked even though it already closed the panel.
        return inventory != null &&
            (inventory.ConsumedPointerDownThisFrame ||
             inventory.IsPointerOverInventory(screenPosition));
    }

    private bool IsRoomInteractionBlockedForHotspots()
    {
        return FieldItemOverlayOpen;
    }

    public void HideCollectible(InventoryItemType type)
    {
        RefreshDeskDrawerPresentation();
    }

    public void SetDrawerOpened(bool opened)
    {
        RefreshDeskDrawerPresentation();

        if (opened && currentView == RoomView.Desk)
            ShowMessage("오른쪽 서랍이 열렸다. 안쪽의 USB를 확인하자.");
    }

    public void SetDoorUnlocked(bool unlocked)
    {
        RefreshDoorStatus();
    }

    public void ShowMessage(string message)
    {
        if (messageBar == null)
            return;

        messageText.text = message;
        messageBar.SetActive(true);

        if (messageRoutine != null)
            StopCoroutine(messageRoutine);

        messageRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    public void ShowNewspaper()
    {
        SetView(RoomView.Newspaper, true);
    }

    public void ShowPhone(bool alreadyUnlocked)
    {
        enteredPassword = string.Empty;
        RefreshPasswordDisplay();
        SetView(alreadyUnlocked ? RoomView.PhoneHome : RoomView.Phone, true);
    }

    public void ShowPhoneHome()
    {
        SetView(RoomView.PhoneHome, false);
    }

    public void ShowRoomClear()
    {
        clearOverlay.SetActive(true);
        clearOverlay.transform.SetAsLastSibling();
    }

    private void CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Room1Canvas");
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ImageWidth, ImageHeight);
        scaler.matchWidthOrHeight = 0.5f;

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
        Image backBackground = CreateImage(imageFrame, "BackButton", new Color(0.02f, 0.02f, 0.025f, 0.82f));
        backButton = backBackground.rectTransform;
        SetNormalizedRect(backButton, 42f, 38f, 165f, 72f);
        Text backText = CreateText(backButton, "Label", "← 뒤로", 27, TextAnchor.MiddleCenter, Color.white);
        Stretch(backText.rectTransform, 8f);

        Image titleBackground = CreateImage(imageFrame, "ScreenTitleBackground",
            new Color(0.02f, 0.02f, 0.025f, 0.72f));
        SetNormalizedRect(titleBackground.rectTransform, 608f, 28f, 320f, 64f);
        screenTitle = CreateText(titleBackground.rectTransform, "ScreenTitle", string.Empty, 28,
            TextAnchor.MiddleCenter, new Color(0.94f, 0.91f, 0.82f, 1f));
        Stretch(screenTitle.rectTransform, 8f);

        Image hintBackground = CreateImage(imageFrame, "HintBackground",
            new Color(0.02f, 0.02f, 0.025f, 0.74f));
        SetNormalizedRect(hintBackground.rectTransform, 318f, 948f, 900f, 58f);
        hintText = CreateText(hintBackground.rectTransform, "Hint", string.Empty, 23,
            TextAnchor.MiddleCenter, new Color(0.86f, 0.83f, 0.76f, 1f));
        Stretch(hintText.rectTransform, 10f);

        Image bar = CreateImage(imageFrame, "MessageBar", new Color(0.025f, 0.022f, 0.02f, 0.94f));
        messageBar = bar.gameObject;
        SetNormalizedRect(bar.rectTransform, 310f, 105f, 916f, 100f);
        messageText = CreateText(bar.rectTransform, "Message", string.Empty, 27,
            TextAnchor.MiddleCenter, new Color(0.96f, 0.92f, 0.83f, 1f));
        Stretch(messageText.rectTransform, 24f);
    }

    private void CreatePhoneOverlays()
    {
        Image display = CreateImage(imageFrame, "PhonePasswordDisplay", new Color(0.01f, 0.01f, 0.012f, 0.9f));
        passwordDisplayObject = display.gameObject;
        SetNormalizedRect(display.rectTransform, 658f, 426f, 205f, 48f);
        passwordDisplayText = CreateText(display.rectTransform, "Digits", "_ _ _ _", 28,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(passwordDisplayText.rectTransform, 4f);

        passwordDisplayObject.SetActive(false);
    }

    private void CreateDoorStatus()
    {
        Image status = CreateImage(imageFrame, "DoorStatus", new Color(0.02f, 0.02f, 0.025f, 0.86f));
        doorStatusObject = status.gameObject;
        SetNormalizedRect(status.rectTransform, 1018f, 222f, 240f, 76f);
        doorStatusText = CreateText(status.rectTransform, "Label", string.Empty, 23,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(doorStatusText.rectTransform, 6f);
        doorStatusObject.SetActive(false);
    }

    private void CreateDeskDrawerUI()
    {
        Image phone = CreateImage(imageFrame, "PhoneFieldLayer",
            library.phoneItem != null ? Color.white : new Color(0.22f, 0.52f, 0.68f, 0.98f));
        phoneLayer = phone.gameObject;
        phoneLayerImage = phone;
        SetNormalizedRect(phone.rectTransform, 710f, 800f, 190f, 170f);
        phone.sprite = library.phoneItem;
        phone.preserveAspect = true;
        phoneLayerLabel = CreateText(phone.rectTransform, "PlaceholderLabel", "휴대전화", 23,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(phoneLayerLabel.rectTransform, 5f);

        Image newspaper = CreateImage(imageFrame, "NewspaperFieldLayer",
            library.newspaperItem != null ? Color.white : new Color(0.72f, 0.68f, 0.54f, 0.98f));
        newspaperLayer = newspaper.gameObject;
        newspaperLayerImage = newspaper;
        SetNormalizedRect(newspaper.rectTransform, 555f, 440f, 345f, 180f);
        newspaper.sprite = library.newspaperItem;
        newspaper.preserveAspect = true;
        newspaperLayerLabel = CreateText(newspaper.rectTransform, "PlaceholderLabel", "신문", 23,
            TextAnchor.MiddleCenter, new Color(0.12f, 0.1f, 0.07f, 1f));
        Stretch(newspaperLayerLabel.rectTransform, 5f);

        Image leftDrawer = CreateImage(imageFrame, "LeftDrawerOpenLayer",
            new Color(0.28f, 0.18f, 0.09f, 0.94f));
        leftDrawerLayer = leftDrawer.gameObject;
        SetNormalizedRect(leftDrawer.rectTransform, 205f, 625f, 305f, 170f);
        Text leftLabel = CreateText(leftDrawer.rectTransform, "PlaceholderLabel", "왼쪽 서랍 열림", 21,
            TextAnchor.UpperCenter, new Color(0.95f, 0.82f, 0.52f, 1f));
        Stretch(leftLabel.rectTransform, 8f);

        Image layer = CreateImage(leftDrawer.rectTransform, "PhotoFragmentLayer",
            new Color(0.78f, 0.62f, 0.28f, 0.96f));
        photoFragmentLayer = layer.gameObject;
        photoFragmentLayerImage = layer;
        SetChildRect(layer.rectTransform, 42f, 52f, 145f, 96f, 305f, 170f);
        layer.preserveAspect = true;

        photoFragmentLayerLabel = CreateText(layer.rectTransform, "PlaceholderLabel", "사진 조각", 22,
            TextAnchor.MiddleCenter, new Color(0.12f, 0.08f, 0.03f, 1f));
        Stretch(photoFragmentLayerLabel.rectTransform, 6f);

        Image rightDrawer = CreateImage(imageFrame, "RightDrawerOpenLayer",
            new Color(0.22f, 0.16f, 0.1f, 0.94f));
        rightDrawerLayer = rightDrawer.gameObject;
        SetNormalizedRect(rightDrawer.rectTransform, 1020f, 625f, 310f, 170f);
        Text rightLabel = CreateText(rightDrawer.rectTransform, "PlaceholderLabel", "오른쪽 서랍 열림", 21,
            TextAnchor.UpperCenter, new Color(0.95f, 0.82f, 0.52f, 1f));
        Stretch(rightLabel.rectTransform, 8f);

        Image usb = CreateImage(rightDrawer.rectTransform, "UsbLayer",
            library.usbItem != null ? Color.white : new Color(0.3f, 0.62f, 0.72f, 0.98f));
        usbLayer = usb.gameObject;
        usbLayerImage = usb;
        SetChildRect(usb.rectTransform, 118f, 58f, 120f, 82f, 310f, 170f);
        usb.sprite = library.usbItem;
        usb.preserveAspect = true;
        usbLayerLabel = CreateText(usb.rectTransform, "PlaceholderLabel", "USB", 23,
            TextAnchor.MiddleCenter, new Color(0.04f, 0.1f, 0.13f, 1f));
        Stretch(usbLayerLabel.rectTransform, 5f);

        fieldItemChoiceOverlay = CreateFieldOverlay("FieldItemChoiceOverlay");
        RectTransform choicePanel = CreateFieldPanel(fieldItemChoiceOverlay.transform,
            string.Empty, string.Empty, out fieldChoiceTitle, out fieldChoiceDescription);
        fieldChoiceInspectButton = CreateFieldButton(choicePanel, "InspectButton", "확인한다",
            new Vector2(-250f, -105f));
        fieldChoiceAcquireButton = CreateFieldButton(choicePanel, "AcquireButton", "획득한다",
            new Vector2(0f, -105f));
        fieldChoiceCancelButton = CreateFieldButton(choicePanel, "CancelButton", "취소",
            new Vector2(250f, -105f));

        fieldItemInspectOverlay = CreateFieldOverlay("FieldItemInspectOverlay");
        RectTransform inspectPanel = CreateFieldPanel(fieldItemInspectOverlay.transform,
            string.Empty, string.Empty, out fieldInspectTitle, out fieldInspectDescription);
        CreateFieldItemInspectVisual(inspectPanel);
        fieldInspectAcquireButton = CreateFieldButton(inspectPanel, "AcquireButton", "획득한다",
            new Vector2(-140f, -150f));
        fieldInspectCloseButton = CreateFieldButton(inspectPanel, "CloseButton", "닫기",
            new Vector2(140f, -150f));

        fieldItemChoiceOverlay.SetActive(false);
        fieldItemInspectOverlay.SetActive(false);
        RefreshDeskDrawerPresentation();
    }

    private GameObject CreateFieldOverlay(string objectName)
    {
        Image overlay = CreateImage(imageFrame, objectName, new Color(0.01f, 0.01f, 0.015f, 0.84f));
        Stretch(overlay.rectTransform);
        return overlay.gameObject;
    }

    private RectTransform CreateFieldPanel(
        Transform parent, string title, string description, out Text titleText, out Text descriptionText)
    {
        Image panel = CreateImage((RectTransform)parent, "Panel", new Color(0.07f, 0.065f, 0.055f, 0.98f));
        SetAnchoredRect(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(920f, 430f));

        titleText = CreateText(panel.rectTransform, "Title", title, 38,
            TextAnchor.MiddleCenter, new Color(0.95f, 0.79f, 0.36f, 1f));
        SetAnchoredRect(titleText.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(780f, 70f));

        descriptionText = CreateText(panel.rectTransform, "Description", description, 27,
            TextAnchor.MiddleCenter, new Color(0.94f, 0.92f, 0.86f, 1f));
        SetAnchoredRect(descriptionText.rectTransform, new Vector2(0.5f, 0.57f), new Vector2(760f, 105f));
        return panel.rectTransform;
    }

    private RectTransform CreateFieldButton(
        RectTransform parent, string objectName, string label, Vector2 position)
    {
        Image button = CreateImage(parent, objectName, new Color(0.16f, 0.14f, 0.1f, 1f));
        SetAnchoredRect(button.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(220f, 72f));
        button.rectTransform.anchoredPosition = position;
        Text text = CreateText(button.rectTransform, "Label", label, 27,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(text.rectTransform, 6f);
        return button.rectTransform;
    }

    private void CreateFieldItemInspectVisual(RectTransform panel)
    {
        fieldInspectVisual = CreateImage(panel, "ItemVisual", Color.white);
        SetAnchoredRect(fieldInspectVisual.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(180f, 105f));
        fieldInspectVisual.rectTransform.anchoredPosition = new Vector2(0f, -28f);
        fieldInspectVisual.preserveAspect = true;
        fieldInspectVisualLabel = CreateText(fieldInspectVisual.rectTransform, "PlaceholderLabel", string.Empty, 24,
            TextAnchor.MiddleCenter, new Color(0.12f, 0.08f, 0.03f, 1f));
        Stretch(fieldInspectVisualLabel.rectTransform, 6f);
    }

    private void CreateClearOverlay()
    {
        Image overlay = CreateImage(canvas.GetComponent<RectTransform>(), "RoomClearOverlay",
            new Color(0.008f, 0.009f, 0.012f, 0.97f));
        clearOverlay = overlay.gameObject;
        Stretch(overlay.rectTransform);

        Text title = CreateText(overlay.rectTransform, "ClearTitle", "1번 방 탈출 성공", 58,
            TextAnchor.MiddleCenter, new Color(0.9f, 0.73f, 0.24f, 1f));
        SetAnchoredRect(title.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(900f, 120f));

        Text body = CreateText(overlay.rectTransform, "ClearBody",
            "전자 잠금장치를 풀고 필요한 단서를 모두 챙겼다.\n문 너머에는 또 다른 방이 기다리고 있다.",
            31, TextAnchor.MiddleCenter, new Color(0.9f, 0.88f, 0.82f, 1f));
        SetAnchoredRect(body.rectTransform, new Vector2(0.5f, 0.43f), new Vector2(900f, 190f));

        clearOverlay.SetActive(false);
    }

    private void CreateMagnifier()
    {
        Image buttonBackground = CreateImage(imageFrame, "MagnifierButton",
            new Color(0.06f, 0.09f, 0.11f, 0.92f));
        magnifierButton = buttonBackground.rectTransform;
        SetNormalizedRect(magnifierButton, 1190f, 38f, 230f, 72f);
        magnifierButtonText = CreateText(magnifierButton, "Label", "돋보기 켜기", 25,
            TextAnchor.MiddleCenter, new Color(0.88f, 0.76f, 0.35f, 1f));
        Stretch(magnifierButtonText.rectTransform, 8f);

        GameObject rootObject = new GameObject("MagnifierLens");
        rootObject.transform.SetParent(imageFrame, false);
        magnifierRoot = rootObject.AddComponent<RectTransform>();
        SetAnchoredRect(magnifierRoot, new Vector2(0.5f, 0.5f),
            new Vector2(MagnifierSize, MagnifierSize));

        magnifierMaskSprite = CreateCircleSprite("MagnifierMaskSprite", false,
            out magnifierMaskTexture);
        magnifierBorderSprite = CreateCircleSprite("MagnifierBorderSprite", true,
            out magnifierBorderTexture);

        Image maskImage = CreateImage(magnifierRoot, "CircularMask", Color.white);
        Stretch(maskImage.rectTransform);
        maskImage.sprite = magnifierMaskSprite;
        Mask mask = maskImage.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject contentObject = new GameObject("ZoomedImageContent");
        contentObject.transform.SetParent(maskImage.rectTransform, false);
        magnifierContent = contentObject.AddComponent<RectTransform>();
        SetAnchoredRect(magnifierContent, new Vector2(0.5f, 0.5f), Vector2.zero);

        magnifierSceneImage = CreateImage(magnifierContent, "ZoomedSceneImage", Color.white);
        Stretch(magnifierSceneImage.rectTransform);
        magnifierSceneImage.preserveAspect = false;

        magnifierHiddenImage = CreateImage(magnifierContent, "HiddenClueImage", Color.white);
        Stretch(magnifierHiddenImage.rectTransform);
        magnifierHiddenImage.preserveAspect = false;

        Image border = CreateImage(magnifierRoot, "LensBorder",
            new Color(0.9f, 0.72f, 0.25f, 1f));
        Stretch(border.rectTransform);
        border.sprite = magnifierBorderSprite;

        magnifierRoot.gameObject.SetActive(false);
    }

    private void RegisterHotspots()
    {
        AddPixelHotspot(RoomView.Overview, 40f, 445f, 520f, 455f,
            "책상을 자세히 살펴보기", () => SetView(RoomView.Desk, true));
        AddPixelHotspot(RoomView.Overview, 610f, 245f, 315f, 425f,
            "잠긴 문을 자세히 살펴보기", () => SetView(RoomView.Door, true));
        AddPixelHotspot(RoomView.Overview, 1170f, 175f, 366f, 585f,
            "오른쪽 벽의 도구 살펴보기", () => SetView(RoomView.RightWall, true));
        AddHotspot(RoomView.Overview, phoneLayerImage.rectTransform,
            "바닥의 휴대전화 확인", OpenPhoneChoice, () => !OwnsPhone());

        AddPixelHotspot(RoomView.Desk, 548f, 105f, 150f, 205f,
            "To Do List 읽기", () => SetView(RoomView.TodoList, true));
        AddPixelHotspot(RoomView.Desk, 700f, 105f, 165f, 205f,
            "하루일과 읽기", () => SetView(RoomView.DailySchedule, true));
        AddHotspot(RoomView.Desk, newspaperLayerImage.rectTransform,
            "책상 위 신문 확인", OpenNewspaperChoice, () => !OwnsNewspaper());
        AddPixelHotspot(RoomView.Desk, 205f, 625f, 305f, 170f,
            "왼쪽 첫 번째 서랍 열기/닫기", ToggleLeftDrawer);
        AddPixelHotspot(RoomView.Desk, 1020f, 625f, 310f, 170f,
            "오른쪽 첫 번째 서랍 열기/닫기", ToggleRightDrawer);

        // Item hotspots are registered after drawer regions because hit testing runs in reverse order.
        // The remaining visible drawer area therefore always stays available for closing.
        AddHotspot(RoomView.Desk, photoFragmentLayerImage.rectTransform,
            "오래된 단체사진 조각 확인", OpenPhotoFragmentChoice,
            () => controller.LeftDrawerOpen && !OwnsPhotoFragment());
        AddHotspot(RoomView.Desk, usbLayerImage.rectTransform,
            "서랍 안 USB 확인", OpenUsbChoice,
            () => controller.RightDrawerOpen && !OwnsUsb());

        AddPixelHotspot(RoomView.RightWall, 320f, 120f, 810f, 660f,
            "벽에 걸린 범행 도구 살펴보기", controller.InspectTools);

        AddPixelHotspot(RoomView.Door, 520f, 85f, 500f, 820f,
            "출입문 열기", controller.TryExitRoom);
        AddPixelHotspot(RoomView.Door, 1055f, 310f, 145f, 190f,
            "전자 잠금장치 확인", InspectDoorKeypad);

        AddPixelHotspot(RoomView.PhoneHome, 630f, 275f, 120f, 150f,
            "민서와 서윤의 문자 확인", () => SetView(RoomView.PhoneMessages, true));
        AddPixelHotspot(RoomView.PhoneHome, 750f, 275f, 120f, 150f,
            "갤러리의 문 비밀번호 힌트 확인", () => SetView(RoomView.PhoneGallery, true));

        RegisterPhoneKey(1, 655f, 493f);
        RegisterPhoneKey(2, 726f, 493f);
        RegisterPhoneKey(3, 797f, 493f);
        RegisterPhoneKey(4, 655f, 562f);
        RegisterPhoneKey(5, 726f, 562f);
        RegisterPhoneKey(6, 797f, 562f);
        RegisterPhoneKey(7, 655f, 631f);
        RegisterPhoneKey(8, 726f, 631f);
        RegisterPhoneKey(9, 797f, 631f);
        AddPixelHotspot(RoomView.Phone, 655f, 700f, 70f, 70f,
            "한 자리 지우기", DeletePasswordDigit, () => !controller.PhoneUnlocked);
        RegisterPhoneKey(0, 726f, 700f);
        AddPixelHotspot(RoomView.Phone, 797f, 700f, 70f, 70f,
            "비밀번호 확인", SubmitPassword, () => !controller.PhoneUnlocked);
    }

    private void RegisterPhoneKey(int number, float x, float y)
    {
        AddPixelHotspot(RoomView.Phone, x, y, 70f, 70f, $"숫자 {number}",
            () => AddPasswordDigit(number), () => !controller.PhoneUnlocked);
    }

    public void OpenDesk()
    {
        SetView(RoomView.Desk, hasCurrentView && currentView != RoomView.Desk);
    }

    public void NavigateBack()
    {
        GoBack();
    }

    public void ToggleLeftDrawer()
    {
        controller.ToggleLeftDrawer();
        RefreshDeskDrawerPresentation();
    }

    public void ToggleRightDrawer()
    {
        controller.ToggleRightDrawer();
        RefreshDeskDrawerPresentation();
    }

    public void OpenPhotoFragmentChoice()
    {
        if (PhotoFragmentHotspotEnabled)
            OpenFieldItemChoice(FieldItemKind.PhotoFragment);
    }

    public void OpenUsbChoice()
    {
        if (UsbHotspotEnabled)
            OpenFieldItemChoice(FieldItemKind.Usb);
    }

    public void OpenPhoneChoice()
    {
        if (PhoneHotspotEnabled)
            OpenFieldItemChoice(FieldItemKind.Phone);
    }

    public void OpenNewspaperChoice()
    {
        if (NewspaperHotspotEnabled)
            OpenFieldItemChoice(FieldItemKind.Newspaper);
    }

    private void OpenFieldItemChoice(FieldItemKind item)
    {
        activeFieldItem = item;
        ConfigureFieldItemPresentation(item);
        fieldItemInspectOverlay.SetActive(false);
        fieldItemChoiceOverlay.SetActive(true);
        fieldItemChoiceOverlay.transform.SetAsLastSibling();
        magnifierRoot.gameObject.SetActive(false);
    }

    public void ChoosePhotoFragmentInspect()
    {
        ChooseFieldItemInspect(FieldItemKind.PhotoFragment);
    }

    public void ChooseUsbInspect()
    {
        ChooseFieldItemInspect(FieldItemKind.Usb);
    }

    public void ChoosePhoneInspect()
    {
        ChooseFieldItemInspect(FieldItemKind.Phone);
    }

    public void ChooseNewspaperInspect()
    {
        ChooseFieldItemInspect(FieldItemKind.Newspaper);
    }

    private void ChooseFieldItemInspect(FieldItemKind item)
    {
        if (activeFieldItem != item || !fieldItemChoiceOverlay.activeSelf)
            return;

        ConfigureFieldItemPresentation(item);
        fieldItemChoiceOverlay.SetActive(false);
        fieldItemInspectOverlay.SetActive(true);
        fieldItemInspectOverlay.transform.SetAsLastSibling();
    }

    public Room1FieldItemAcquisitionResult ChoosePhotoFragmentAcquire()
    {
        return AcquireFieldItem(FieldItemKind.PhotoFragment);
    }

    public Room1FieldItemAcquisitionResult ChooseUsbAcquire()
    {
        return AcquireFieldItem(FieldItemKind.Usb);
    }

    public Room1FieldItemAcquisitionResult ChoosePhoneAcquire()
    {
        return AcquireFieldItem(FieldItemKind.Phone);
    }

    public Room1FieldItemAcquisitionResult ChooseNewspaperAcquire()
    {
        return AcquireFieldItem(FieldItemKind.Newspaper);
    }

    private Room1FieldItemAcquisitionResult AcquireFieldItem(FieldItemKind item)
    {
        Room1FieldItemAcquisitionResult result;
        switch (item)
        {
            case FieldItemKind.PhotoFragment:
                result = controller.AcquirePhotoFragment();
                break;
            case FieldItemKind.Usb:
                result = controller.AcquireUsb();
                break;
            case FieldItemKind.Phone:
                result = controller.AcquirePhone();
                break;
            case FieldItemKind.Newspaper:
                result = controller.AcquireNewspaper();
                break;
            default:
                result = Room1FieldItemAcquisitionResult.Rejected;
                break;
        }

        CloseFieldItemOverlay();
        RefreshDeskDrawerPresentation();

        string itemName = GetFieldItemName(item);
        switch (result)
        {
            case Room1FieldItemAcquisitionResult.Acquired:
                ShowMessage(item == FieldItemKind.PhotoFragment
                    ? "사진 조각을 인벤토리에 넣었다. 다음 방에서도 필요할 것 같다."
                    : $"{itemName}을(를) 인벤토리에 넣었다.");
                break;
            case Room1FieldItemAcquisitionResult.AlreadyOwned:
                ShowMessage($"이미 챙긴 {itemName}이다.");
                break;
            default:
                ShowMessage($"{itemName}을(를) 챙길 수 없다. 인벤토리를 확인하자.");
                break;
        }

        return result;
    }

    private void ConfigureFieldItemPresentation(FieldItemKind item)
    {
        Sprite sprite;
        string title;
        string description;
        Color placeholderColor;

        switch (item)
        {
            case FieldItemKind.PhotoFragment:
                sprite = library.photoFragmentItem;
                title = "오래된 사진 조각";
                description = "흐릿한 오래된 단체사진의 왼쪽 조각이다.\n다음 방에서도 필요할 것 같다.";
                placeholderColor = new Color(0.78f, 0.62f, 0.28f, 1f);
                break;
            case FieldItemKind.Usb:
                sprite = library.usbItem;
                title = "USB";
                description = "작은 USB 메모리다. 사건과 관련된 자료가 들어 있을 것 같다.";
                placeholderColor = new Color(0.3f, 0.62f, 0.72f, 0.98f);
                break;
            case FieldItemKind.Phone:
                sprite = library.phoneItem;
                title = "휴대전화";
                description = "바닥에 떨어진 휴대전화다. 잠금 화면이 켜져 있다.";
                placeholderColor = new Color(0.22f, 0.52f, 0.68f, 0.98f);
                break;
            case FieldItemKind.Newspaper:
                sprite = library.newspaperItem;
                title = "신문";
                description = "실종 사건을 다룬 신문이다. 챙긴 뒤 자세히 읽을 수 있다.";
                placeholderColor = new Color(0.72f, 0.68f, 0.54f, 0.98f);
                break;
            default:
                sprite = null;
                title = string.Empty;
                description = string.Empty;
                placeholderColor = Color.gray;
                break;
        }

        fieldChoiceTitle.text = title;
        fieldChoiceDescription.text = "어떻게 할까?";
        fieldInspectTitle.text = title;
        fieldInspectDescription.text = description;
        fieldInspectVisual.sprite = sprite;
        fieldInspectVisual.color = sprite != null ? Color.white : placeholderColor;
        fieldInspectVisualLabel.text = title;
        fieldInspectVisualLabel.gameObject.SetActive(sprite == null);
    }

    private static string GetFieldItemName(FieldItemKind item)
    {
        switch (item)
        {
            case FieldItemKind.PhotoFragment: return "사진 조각";
            case FieldItemKind.Usb: return "USB";
            case FieldItemKind.Phone: return "휴대전화";
            case FieldItemKind.Newspaper: return "신문";
            default: return "아이템";
        }
    }

    public void CancelPhotoFragmentChoice()
    {
        ClosePhotoFragmentFieldOverlay();
    }

    public void CancelUsbChoice()
    {
        CloseUsbFieldOverlay();
    }

    public void CancelPhoneChoice()
    {
        ClosePhoneFieldOverlay();
    }

    public void CancelNewspaperChoice()
    {
        CloseNewspaperFieldOverlay();
    }

    public void ClosePhotoFragmentFieldOverlay()
    {
        if (activeFieldItem == FieldItemKind.PhotoFragment)
            CloseFieldItemOverlay();
    }

    public void CloseUsbFieldOverlay()
    {
        if (activeFieldItem == FieldItemKind.Usb)
            CloseFieldItemOverlay();
    }

    public void ClosePhoneFieldOverlay()
    {
        if (activeFieldItem == FieldItemKind.Phone)
            CloseFieldItemOverlay();
    }

    public void CloseNewspaperFieldOverlay()
    {
        if (activeFieldItem == FieldItemKind.Newspaper)
            CloseFieldItemOverlay();
    }

    private void CloseFieldItemOverlay()
    {
        if (fieldItemChoiceOverlay != null)
            fieldItemChoiceOverlay.SetActive(false);
        if (fieldItemInspectOverlay != null)
            fieldItemInspectOverlay.SetActive(false);
        activeFieldItem = FieldItemKind.None;
    }

    private void HandleFieldItemOverlayPointer(Vector2 pointerPosition)
    {
        FieldItemKind item = activeFieldItem;
        if (fieldItemChoiceOverlay.activeSelf)
        {
            if (ContainsPointer(fieldChoiceInspectButton, pointerPosition))
                ChooseFieldItemInspect(item);
            else if (ContainsPointer(fieldChoiceAcquireButton, pointerPosition))
                AcquireFieldItem(item);
            else if (ContainsPointer(fieldChoiceCancelButton, pointerPosition))
                CloseFieldItemOverlay();
            return;
        }

        if (ContainsPointer(fieldInspectAcquireButton, pointerPosition))
            AcquireFieldItem(item);
        else if (ContainsPointer(fieldInspectCloseButton, pointerPosition))
            CloseFieldItemOverlay();
    }

    private bool ContainsPointer(RectTransform rect, Vector2 pointerPosition)
    {
        return rect != null && RectTransformUtility.RectangleContainsScreenPoint(
            rect, pointerPosition, canvas.worldCamera);
    }

    private void HandleItemAdded(InventoryItemType type)
    {
        if (type == InventoryItemType.PhotoFragment || type == InventoryItemType.USB ||
            type == InventoryItemType.Phone || type == InventoryItemType.Newspaper)
            RefreshDeskDrawerPresentation();
    }

    private bool OwnsPhone()
    {
        return inventory != null && inventory.HasItem(InventoryItemType.Phone);
    }

    private bool OwnsNewspaper()
    {
        return inventory != null && inventory.HasItem(InventoryItemType.Newspaper);
    }

    private bool OwnsPhotoFragment()
    {
        return inventory != null && inventory.HasItem(InventoryItemType.PhotoFragment);
    }

    private bool OwnsUsb()
    {
        return inventory != null && inventory.HasItem(InventoryItemType.USB);
    }

    private void RefreshDeskDrawerPresentation()
    {
        if (leftDrawerLayer == null || rightDrawerLayer == null)
            return;

        bool overviewVisible = hasCurrentView && currentView == RoomView.Overview;
        phoneLayer.SetActive(overviewVisible && !OwnsPhone());
        phoneLayerImage.sprite = library.phoneItem;
        phoneLayerImage.color = library.phoneItem != null
            ? Color.white
            : new Color(0.22f, 0.52f, 0.68f, 0.98f);
        phoneLayerLabel.gameObject.SetActive(library.phoneItem == null);

        bool deskVisible = hasCurrentView && currentView == RoomView.Desk;
        newspaperLayer.SetActive(deskVisible && !OwnsNewspaper());
        newspaperLayerImage.sprite = library.newspaperItem;
        newspaperLayerImage.color = library.newspaperItem != null
            ? Color.white
            : new Color(0.72f, 0.68f, 0.54f, 0.98f);
        newspaperLayerLabel.gameObject.SetActive(library.newspaperItem == null);

        leftDrawerLayer.SetActive(deskVisible && controller.LeftDrawerOpen);
        rightDrawerLayer.SetActive(deskVisible && controller.RightDrawerOpen);

        bool photoVisible = deskVisible && controller.LeftDrawerOpen && !OwnsPhotoFragment();
        photoFragmentLayer.SetActive(photoVisible);
        photoFragmentLayerImage.sprite = library.photoFragmentItem;
        photoFragmentLayerImage.color = library.photoFragmentItem != null
            ? Color.white
            : new Color(0.78f, 0.62f, 0.28f, 0.96f);
        photoFragmentLayerLabel.gameObject.SetActive(library.photoFragmentItem == null);

        bool usbVisible = deskVisible && controller.RightDrawerOpen && !OwnsUsb();
        usbLayer.SetActive(usbVisible);
        usbLayerImage.sprite = library.usbItem;
        usbLayerImage.color = library.usbItem != null
            ? Color.white
            : new Color(0.3f, 0.62f, 0.72f, 0.98f);
        usbLayerLabel.gameObject.SetActive(library.usbItem == null);

        if ((OwnsPhotoFragment() && activeFieldItem == FieldItemKind.PhotoFragment) ||
            (OwnsUsb() && activeFieldItem == FieldItemKind.Usb) ||
            (OwnsPhone() && activeFieldItem == FieldItemKind.Phone) ||
            (OwnsNewspaper() && activeFieldItem == FieldItemKind.Newspaper))
            CloseFieldItemOverlay();
    }

    private void InspectDoorKeypad()
    {
        SetView(RoomView.DoorKeypad, true);
        if (!controller.DoorUnlocked)
            ShowMessage("세 자리 비밀번호가 필요하다. 휴대전화 갤러리의 격자 힌트와 관련 있어 보인다.");
    }

    private void AddPasswordDigit(int number)
    {
        if (enteredPassword.Length >= 4)
            return;

        enteredPassword += number.ToString();
        RefreshPasswordDisplay();
    }

    private void DeletePasswordDigit()
    {
        if (enteredPassword.Length == 0)
            return;

        enteredPassword = enteredPassword.Substring(0, enteredPassword.Length - 1);
        RefreshPasswordDisplay();
    }

    private void SubmitPassword()
    {
        if (controller.SubmitPhonePassword(enteredPassword))
            return;

        enteredPassword = string.Empty;
        RefreshPasswordDisplay();
    }

    private void RefreshPasswordDisplay()
    {
        if (passwordDisplayText == null)
            return;

        string display = string.Empty;
        for (int i = 0; i < 4; i++)
        {
            display += i < enteredPassword.Length ? "●" : "_";
            if (i < 3)
                display += " ";
        }

        passwordDisplayText.text = display;
    }

    private void SetView(RoomView nextView, bool rememberCurrent)
    {
        CloseFieldItemOverlay();

        if (hasCurrentView && nextView == currentView)
        {
            RefreshDeskDrawerPresentation();
            return;
        }

        contextualSurface.Navigate(nextView, rememberCurrent && hasCurrentView);
        currentView = contextualSurface.CurrentSurface;
        hasCurrentView = contextualSurface.HasCurrentSurface;
        sceneImage.sprite = GetSprite(nextView);
        magnifierSceneImage.sprite = sceneImage.sprite;
        magnifierHiddenImage.sprite = GetHiddenSprite(nextView);
        magnifierHiddenImage.gameObject.SetActive(magnifierHiddenImage.sprite != null);
        screenTitle.text = GetViewTitle(nextView);
        backButton.gameObject.SetActive(contextualSurface.CanGoBack);
        hintText.text = GetViewHint(nextView);

        passwordDisplayObject.SetActive(nextView == RoomView.Phone && !controller.PhoneUnlocked);
        doorStatusObject.SetActive(nextView == RoomView.Door);
        RefreshDoorStatus();
        RefreshDeskDrawerPresentation();
        ClearHotspotHighlights();
    }

    private void GoBack()
    {
        if (!contextualSurface.CanGoBack)
            return;

        CloseFieldItemOverlay();
        contextualSurface.GoBack();
        SetView(contextualSurface.CurrentSurface, false);
    }

    private Sprite GetSprite(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview: return library.overview;
            case RoomView.Desk: return library.desk;
            case RoomView.RightWall: return library.rightWall;
            case RoomView.Door: return library.door;
            case RoomView.DoorKeypad: return library.doorKeypad;
            case RoomView.TodoList: return library.todoList;
            case RoomView.Newspaper: return library.newspaper;
            case RoomView.DailySchedule: return library.dailySchedule;
            case RoomView.Drawer: return library.drawer;
            case RoomView.UsbDrawer: return library.usbDrawer;
            case RoomView.UsbDetail: return library.usbDetail;
            case RoomView.PhotoDrawer: return library.emptyPhotoDrawer != null
                ? library.emptyPhotoDrawer
                : library.photoDrawer;
            case RoomView.Phone: return library.phone;
            case RoomView.PhoneHome: return library.phoneHome;
            case RoomView.PhoneMessages: return library.phoneMessages;
            case RoomView.PhoneGallery: return library.phoneGallery;
            default: return library.overview;
        }
    }

    private Sprite GetHiddenSprite(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview: return library.hiddenOverview;
            case RoomView.Desk: return library.hiddenDesk;
            case RoomView.RightWall: return library.hiddenRightWall;
            case RoomView.Door: return library.hiddenDoor;
            case RoomView.DoorKeypad: return library.hiddenDoor;
            case RoomView.TodoList: return library.hiddenTodoList;
            case RoomView.Newspaper: return library.hiddenNewspaper;
            case RoomView.DailySchedule: return library.hiddenDailySchedule;
            case RoomView.Drawer: return library.hiddenDrawer;
            case RoomView.UsbDrawer:
            case RoomView.UsbDetail:
            case RoomView.PhotoDrawer: return library.hiddenDrawer;
            case RoomView.Phone: return library.hiddenPhone;
            case RoomView.PhoneHome:
            case RoomView.PhoneMessages:
            case RoomView.PhoneGallery: return library.hiddenPhone;
            default: return null;
        }
    }

    private static string GetViewTitle(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview: return "1번 방 · 전체";
            case RoomView.Desk: return "책상";
            case RoomView.RightWall: return "오른쪽 벽";
            case RoomView.Door: return "잠긴 문";
            case RoomView.DoorKeypad: return "전자 잠금장치";
            case RoomView.TodoList: return "To Do List";
            case RoomView.Newspaper: return "신문";
            case RoomView.DailySchedule: return "하루일과";
            case RoomView.Drawer: return "열린 서랍";
            case RoomView.UsbDrawer: return "USB가 든 서랍";
            case RoomView.UsbDetail: return "USB";
            case RoomView.PhotoDrawer: return "사진 조각이 든 서랍";
            case RoomView.Phone: return "휴대전화";
            case RoomView.PhoneHome: return "휴대전화";
            case RoomView.PhoneMessages: return "문자 메시지";
            case RoomView.PhoneGallery: return "갤러리";
            default: return string.Empty;
        }
    }

    private static string GetViewHint(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview: return "책상 · 문 · 오른쪽 벽 · 바닥의 휴대전화를 눌러 확인";
            case RoomView.Desk: return "투두리스트 · 하루일과 · 신문 · 양쪽 첫 번째 서랍을 눌러 확인";
            case RoomView.UsbDrawer: return "서랍 속 USB를 눌러 인벤토리에 넣기";
            case RoomView.PhotoDrawer: return "서랍 속 사진 조각을 눌러 확인";
            case RoomView.Phone: return "힌트: To Do List에 적힌 항목의 수 · * 지우기 · # 확인";
            case RoomView.PhoneHome: return "메시지 또는 갤러리 앱을 눌러 확인";
            case RoomView.PhoneMessages: return "민서와 서윤의 메시지에서 사건의 흔적을 확인";
            case RoomView.PhoneGallery: return "격자와 세 기호를 문 옆 키패드와 대조";
            case RoomView.Door: return "잠금이 풀렸다면 문을 눌러 탈출";
            case RoomView.DoorKeypad: return "휴대전화 갤러리에서 본 세 자리 힌트를 입력해야 한다";
            default: return "왼쪽 위 ‘뒤로’를 눌러 이전 화면으로 이동";
        }
    }

    private void RefreshDoorStatus()
    {
        if (doorStatusText == null)
            return;

        doorStatusText.text = controller.DoorUnlocked ? "잠금 해제됨" : "잠김";
        doorStatusText.color = controller.DoorUnlocked
            ? new Color(0.35f, 0.95f, 0.52f, 1f)
            : new Color(0.95f, 0.35f, 0.3f, 1f);
    }

    private void UpdateHotspotHighlight(Vector2 pointerPosition)
    {
        ClearHotspotHighlights();

        for (int i = hotspots.Count - 1; i >= 0; i--)
        {
            Hotspot hotspot = hotspots[i];
            if (!IsHotspotEnabled(hotspot))
                continue;

            if (!RectTransformUtility.RectangleContainsScreenPoint(hotspot.rect, pointerPosition, canvas.worldCamera))
                continue;

            if (hotspot.highlight != null)
                hotspot.highlight.color = new Color(0.95f, 0.72f, 0.25f, 0.11f);
            hintText.text = hotspot.hoverText;
            return;
        }

        hintText.text = GetViewHint(currentView);
    }

    private void ClearHotspotHighlights()
    {
        if (contextualSurface != null)
        {
            contextualSurface.ClearHighlights();
            return;
        }

        foreach (Hotspot hotspot in hotspots)
        {
            if (hotspot.highlight != null)
                hotspot.highlight.color = Color.clear;
        }
    }

    private void ClearHotspotHighlightById(string id)
    {
        if (contextualSurface == null)
            return;
        foreach (ContextualImageHotspot<RoomView, RectTransform> registered in contextualSurface.AllHotspots)
        {
            if (registered.Id != id)
                continue;
            Hotspot hotspot = registered.Metadata as Hotspot;
            if (hotspot != null && hotspot.highlight != null)
                hotspot.highlight.color = Color.clear;
            return;
        }
    }

    private bool IsHotspotEnabled(Hotspot hotspot)
    {
        if (contextualSurface == null || !hotspot.rect.gameObject.activeInHierarchy)
            return false;
        foreach (ContextualImageHotspot<RoomView, RectTransform> registered in contextualSurface.AllHotspots)
            if (ReferenceEquals(registered.Metadata, hotspot))
                return contextualSurface.IsHotspotActive(registered);
        return false;
    }

    private void ToggleMagnifier()
    {
        magnifierEnabled = !magnifierEnabled;
        magnifierButtonText.text = magnifierEnabled ? "돋보기 끄기" : "돋보기 켜기";
        magnifierButtonText.color = magnifierEnabled
            ? new Color(0.45f, 0.95f, 0.68f, 1f)
            : new Color(0.88f, 0.76f, 0.35f, 1f);

        if (!magnifierEnabled)
        {
            magnifierRoot.gameObject.SetActive(false);
            hintText.text = GetViewHint(currentView);
            return;
        }

        ShowMessage(magnifierHiddenImage.sprite != null
            ? "돋보기를 움직여 평소에는 보이지 않는 단서를 찾아보자."
            : "돋보기를 켰다. 화면을 움직이며 자세히 살펴보자.");
    }

    private void UpdateMagnifier(Vector2 pointerPosition, bool pointerOverChrome)
    {
        if (!magnifierEnabled || pointerOverChrome ||
            !RectTransformUtility.RectangleContainsScreenPoint(imageFrame, pointerPosition, canvas.worldCamera) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                imageFrame, pointerPosition, canvas.worldCamera, out Vector2 localPoint))
        {
            magnifierRoot.gameObject.SetActive(false);
            return;
        }

        Rect frameRect = imageFrame.rect;
        float radius = MagnifierSize * 0.5f;
        Vector2 lensPosition = new Vector2(
            Mathf.Clamp(localPoint.x, frameRect.xMin + radius, frameRect.xMax - radius),
            Mathf.Clamp(localPoint.y, frameRect.yMin + radius, frameRect.yMax - radius));

        magnifierRoot.anchoredPosition = lensPosition;
        magnifierContent.sizeDelta = frameRect.size * MagnifierZoom;
        magnifierContent.anchoredPosition = -localPoint * MagnifierZoom;
        magnifierRoot.gameObject.SetActive(true);
        magnifierRoot.SetAsLastSibling();
    }

    private static Sprite CreateCircleSprite(string spriteName, bool borderOnly, out Texture2D texture)
    {
        const int textureSize = 128;
        texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false);
        texture.name = spriteName + "Texture";
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[textureSize * textureSize];
        Vector2 center = new Vector2((textureSize - 1) * 0.5f, (textureSize - 1) * 0.5f);
        float outerRadius = textureSize * 0.49f;
        float innerRadius = textureSize * 0.445f;

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                bool visible = borderOnly
                    ? distance <= outerRadius && distance >= innerRadius
                    : distance <= outerRadius;
                pixels[y * textureSize + x] = visible ? Color.white : Color.clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, textureSize, textureSize),
            new Vector2(0.5f, 0.5f), 100f);
        sprite.name = spriteName;
        return sprite;
    }

    private void OnDestroy()
    {
        if (inventory != null)
            inventory.ItemAdded -= HandleItemAdded;

        if (magnifierMaskSprite != null)
            Destroy(magnifierMaskSprite);
        if (magnifierBorderSprite != null)
            Destroy(magnifierBorderSprite);
        if (magnifierMaskTexture != null)
            Destroy(magnifierMaskTexture);
        if (magnifierBorderTexture != null)
            Destroy(magnifierBorderTexture);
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
        Hotspot hotspot = new Hotspot
        {
            view = view,
            rect = rect,
            highlight = highlight,
            hoverText = hoverText,
            action = action,
            isEnabled = isEnabled
        };
        hotspots.Add(hotspot);
        contextualSurface.RegisterHotspot(new ContextualImageHotspot<RoomView, RectTransform>(
            view, $"{view}:{hotspots.Count - 1}", rect, isEnabled, action, hotspot));
    }

    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(4f);
        messageBar.SetActive(false);
        messageRoutine = null;
    }

    private Image CreateImage(RectTransform parent, string objectName, Color color)
    {
        GameObject imageObject = new GameObject(objectName);
        imageObject.transform.SetParent(parent, false);
        RectTransform rect = imageObject.AddComponent<RectTransform>();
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
        RectTransform rect = textObject.AddComponent<RectTransform>();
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

    private static void SetAnchoredRect(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void SetChildRect(
        RectTransform rect,
        float x,
        float y,
        float width,
        float height,
        float parentWidth,
        float parentHeight)
    {
        rect.anchorMin = new Vector2(x / parentWidth, 1f - (y + height) / parentHeight);
        rect.anchorMax = new Vector2((x + width) / parentWidth, 1f - y / parentHeight);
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
        string[] preferredFonts =
        {
            "Apple SD Gothic Neo",
            "Malgun Gothic",
            "Noto Sans CJK KR",
            "Arial Unicode MS",
            "Arial"
        };

        return Font.CreateDynamicFontFromOSFont(preferredFonts, 32);
    }
}
