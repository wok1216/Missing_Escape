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
    private readonly Stack<RoomView> history = new Stack<RoomView>();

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
    private GameObject doorPasswordDisplayObject;
    private Text doorPasswordDisplayText;
    private GameObject doorStatusObject;
    private Text doorStatusText;
    private GameObject clearOverlay;
    private RectTransform clearContinueButton;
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
    private string enteredPassword = string.Empty;
    private string enteredDoorPassword = string.Empty;
    private bool initialized;
    private bool doorUnlockFeedbackPending;

    public bool HasMagnifier => magnifierButton != null && magnifierRoot != null;
    public bool IsScreenTitleVisible => screenTitle != null && screenTitle.gameObject.activeInHierarchy;
    public bool UsesPhoneFreeOverview =>
        controller != null &&
        library != null &&
        controller.PhoneCollected &&
        library.overviewWithoutPhone != null &&
        GetSprite(RoomView.Overview) == library.overviewWithoutPhone;
    public bool IsPhoneInterfaceOpen => phoneOverlay != null && phoneOverlay.activeSelf;
    public bool IsPhoneHomeButtonVisible => phoneHomeButton != null && phoneHomeButton.gameObject.activeInHierarchy;
    public bool IsLeftDrawerCloseVisible => leftDrawerCloseButton != null && leftDrawerCloseButton.activeInHierarchy;
    public bool IsRightDrawerCloseVisible => rightDrawerCloseButton != null && rightDrawerCloseButton.activeInHierarchy;
    private GameObject phoneOverlay;
    private RectTransform phoneBounds;
    private RectTransform phoneHomeButton;
    private GameObject leftDrawerCloseButton;
    private GameObject rightDrawerCloseButton;
    private RawImage phoneScreen;
    private RoomView phoneView;
    private RawImage leftDrawerObject;
    private RawImage rightDrawerObject;
    private Image drawerPhotoObject;
    private Image drawerUsbObject;

    private FieldChoiceModal fieldChoiceModal;
    private Image fieldInspectImage;
    public bool IsFieldChoiceOpen => fieldChoiceModal != null && fieldChoiceModal.IsOpen;
    public void InvokeFieldChoiceAction(int index) => fieldChoiceModal?.InvokeAction(index);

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
        CreateDoorPasswordOverlay();
        CreateDoorStatus();
        CreateClearOverlay();
        RegisterHotspots();
        CreateMagnifier();
        CreateDrawerObjects();
        CreatePhoneObject();
        fieldChoiceModal = new FieldChoiceModal(imageFrame, uiFont,
            "Room1FieldModal", "FieldChoice", new[] { "Inspect", "Acquire", "Cancel" },
            new Vector2(690f, 250f), new Vector2(150f, 52f),
            new Vector2(.5f, .75f), new Vector2(610f, 56f), 29,
            new Vector2(.5f, .55f), new Vector2(610f, 58f), 23,
            new[] { new Vector2(-215f, -80f), Vector2.down * 80f, new Vector2(215f, -80f) },
            false);
        fieldInspectImage = CreateImage(fieldChoiceModal.RootTransform, "FieldInspectImage", Color.white);
        SetAnchoredRect(fieldInspectImage.rectTransform, new Vector2(.5f, .8f), new Vector2(400f, 240f));
        fieldInspectImage.preserveAspect = true;
        fieldInspectImage.gameObject.SetActive(false);

        initialized = true;
        SetView(RoomView.Overview, false);
        ShowMessage("방 안의 책상, 문, 오른쪽 벽을 눌러 자세히 살펴보자.");
    }

    private void Update()
    {
        if (!initialized || Pointer.current == null)
            return;

        if (doorUnlockFeedbackPending)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();

        if (inventory != null && (inventory.ConsumedPointerDownThisFrame ||
            inventory.IsPointerOverInventory(pointerPosition)))
        {
            magnifierRoot.gameObject.SetActive(false);
            ClearHotspotHighlights();
            return;
        }

        if (IsPhoneInterfaceOpen)
        {
            magnifierRoot.gameObject.SetActive(false);
            ClearHotspotHighlights();
            if (Pointer.current.press.wasPressedThisFrame)
                ProcessPhonePointer(pointerPosition);
            return;
        }

        if (IsFieldChoiceOpen)
        {
            magnifierRoot.gameObject.SetActive(false);
            ClearHotspotHighlights();
            if (Pointer.current.press.wasPressedThisFrame)
                for (int i = 0; i < 3; i++)
                    if (fieldChoiceModal.IsActionVisible(i) &&
                        RectTransformUtility.RectangleContainsScreenPoint(
                            fieldChoiceModal.GetActionRect(i), pointerPosition, canvas.worldCamera))
                    {
                        fieldChoiceModal.InvokeAction(i);
                        break;
                    }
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

        if (!Pointer.current.press.wasPressedThisFrame)
            return;

        if (clearOverlay.activeSelf)
        {
            if (clearContinueButton != null && RectTransformUtility.RectangleContainsScreenPoint(
                    clearContinueButton, pointerPosition, canvas.worldCamera))
                controller.ContinueToRoom2();
            return;
        }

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

    public void HideCollectible(InventoryItemType type)
    {
        // 이미지 기반 화면에서는 신문이 배경 그림에 포함되어 있으므로 별도로 숨기지 않습니다.
    }

    public void SetDrawerOpened(bool opened)
    {
        RefreshDrawerObjects();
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
        fieldChoiceModal?.Close();
        SetPhoneView(alreadyUnlocked ? RoomView.PhoneHome : RoomView.Phone);
    }

    public void ShowPhoneHome()
    {
        SetPhoneView(RoomView.PhoneHome);
    }

    public void ShowRoomClear()
    {
        clearOverlay.SetActive(true);
        clearOverlay.transform.SetAsLastSibling();
    }

    public void ClosePhone()
    {
        phoneOverlay.SetActive(false);
        passwordDisplayObject.SetActive(false);
    }

    public void ProcessPhonePointer(Vector2 position)
    {
        if (!IsPhoneInterfaceOpen) return;
        if (!RectTransformUtility.RectangleContainsScreenPoint(phoneBounds, position, canvas.worldCamera))
        {
            ClosePhone();
            return;
        }
        // A visible phone-local control, independent of the room back button.
        if (controller.PhoneUnlocked && phoneHomeButton.gameObject.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(phoneHomeButton, position, canvas.worldCamera))
        {
            SetPhoneView(RoomView.PhoneHome);
            return;
        }
        for (int i = hotspots.Count - 1; i >= 0; i--)
        {
            Hotspot hotspot = hotspots[i];
            if (hotspot.view == phoneView && (hotspot.isEnabled == null || hotspot.isEnabled()) &&
                RectTransformUtility.RectangleContainsScreenPoint(hotspot.rect, position, canvas.worldCamera))
            {
                hotspot.action?.Invoke();
                return;
            }
        }
    }

    private void CreatePhoneObject()
    {
        Image overlay = CreateImage(imageFrame, "PhoneObjectOverlay", new Color(0f, 0f, 0f, .4f));
        phoneOverlay = overlay.gameObject;
        Stretch(overlay.rectTransform);
        GameObject contentObject = new GameObject("PhoneContent", typeof(RectTransform));
        contentObject.transform.SetParent(overlay.transform, false);
        RectTransform content = contentObject.GetComponent<RectTransform>();
        Stretch(content);
        content.anchoredPosition += new Vector2(0f, 90f);
        content.localScale = Vector3.one * 1.2f;
        Image phone = CreateImage(content, "PhoneBody", Color.white);
        phone.sprite = library.phoneItem;
        phoneBounds = phone.rectTransform;
        SetNormalizedRect(phoneBounds, 582f, 226f, 390f, 744f);
        GameObject screen = new GameObject("PhoneScreen", typeof(RectTransform), typeof(RawImage));
        screen.transform.SetParent(content, false);
        phoneScreen = screen.GetComponent<RawImage>();
        phoneScreen.raycastTarget = false;
        SetNormalizedRect(phoneScreen.rectTransform, 602f, 276f, 318f, 635f);
        passwordDisplayObject.transform.SetParent(content, false);
        foreach (Hotspot hotspot in hotspots)
            if (IsPhoneView(hotspot.view)) hotspot.rect.SetParent(content, false);
        Image home = CreateImage(content, "PhoneHomeButton", new Color(.12f, .12f, .15f, 1f));
        phoneHomeButton = home.rectTransform;
        SetNormalizedRect(phoneHomeButton, 690f, 920f, 170f, 38f);
        Text homeLabel = CreateText(phoneHomeButton, "Label", "홈", 23, TextAnchor.MiddleCenter, Color.white);
        Stretch(homeLabel.rectTransform);
        phoneOverlay.SetActive(false);
    }

    private static bool IsPhoneView(RoomView view) => view == RoomView.Phone ||
        view == RoomView.PhoneHome || view == RoomView.PhoneMessages || view == RoomView.PhoneGallery;

    private void SetPhoneView(RoomView view)
    {
        phoneView = view;
        phoneOverlay.SetActive(true);
        phoneOverlay.transform.SetAsLastSibling();
        phoneHomeButton.gameObject.SetActive(controller.PhoneUnlocked);
        phoneScreen.gameObject.SetActive(view != RoomView.Phone);
        if (view != RoomView.Phone)
        {
            Sprite source = GetSprite(view);
            // Reuse the existing screen artwork inside the cutout phone body; no room background is replaced.
            phoneScreen.texture = source.texture;
            Rect r = source.rect;
            phoneScreen.uvRect = new Rect((r.x + r.width * 602f / ImageWidth) / source.texture.width,
                (r.y + r.height * (ImageHeight - 911f) / ImageHeight) / source.texture.height,
                r.width * 318f / ImageWidth / source.texture.width,
                r.height * 635f / ImageHeight / source.texture.height);
        }
        passwordDisplayObject.SetActive(view == RoomView.Phone && !controller.PhoneUnlocked);
    }

    private void CreateDrawerObjects()
    {
        leftDrawerObject = CreateDrawerCrop("LeftDrawerObject", 140f, 740f, 380f, 284f);
        rightDrawerObject = CreateDrawerCrop("RightDrawerObject", 1000f, 740f, 380f, 284f);
        drawerPhotoObject = CreateImage(imageFrame, "DrawerPhotoObject", Color.white);
        drawerPhotoObject.sprite = library.photoFragmentItem;
        drawerPhotoObject.preserveAspect = true;
        SetNormalizedRect(drawerPhotoObject.rectTransform, 247f, 797f, 145f, 96f);
        drawerUsbObject = CreateImage(imageFrame, "DrawerUsbObject", Color.white);
        drawerUsbObject.sprite = library.usbItem;
        drawerUsbObject.preserveAspect = true;
        SetNormalizedRect(drawerUsbObject.rectTransform, 1110f, 795f, 120f, 82f);
        AddPixelHotspot(RoomView.Desk, 247f, 797f, 145f, 96f, "사진 조각 확인",
            () => OpenItemChoice(InventoryItemType.PhotoFragment),
            () => controller.LeftDrawerOpen && !controller.LeftDrawerCompleted && !controller.PhotoFragmentCollected);
        AddPixelHotspot(RoomView.Desk, 1110f, 795f, 120f, 82f, "USB 확인",
            () => OpenItemChoice(InventoryItemType.USB),
            () => controller.RightDrawerOpen && !controller.RightDrawerCompleted && !controller.UsbCollected);
        leftDrawerCloseButton = CreateDrawerCloseButton("LeftDrawerClose", 250f, controller.ToggleLeftDrawer);
        rightDrawerCloseButton = CreateDrawerCloseButton("RightDrawerClose", 1100f, controller.ToggleRightDrawer);
    }

    private GameObject CreateDrawerCloseButton(string name, float x, Action close)
    {
        Image button = CreateImage(imageFrame, name, new Color(.08f, .06f, .04f, .95f));
        SetNormalizedRect(button.rectTransform, x, 925f, 150f, 48f);
        Text label = CreateText(button.rectTransform, "Label", "서랍 닫기", 23, TextAnchor.MiddleCenter, Color.white);
        Stretch(label.rectTransform);
        AddPixelHotspot(RoomView.Desk, x, 925f, 150f, 48f, "서랍 닫기", close,
            () => button.gameObject.activeInHierarchy);
        return button.gameObject;
    }

    private RawImage CreateDrawerCrop(string name, float x, float y, float width, float height)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        obj.transform.SetParent(imageFrame, false);
        RawImage image = obj.GetComponent<RawImage>();
        image.raycastTarget = false;
        SetNormalizedRect(image.rectTransform, x, y, width, height);
        return image;
    }

    private static void BindDrawerCrop(RawImage image, Sprite source, float x, float y, float width, float height)
    {
        if (source == null) return;
        Rect r = source.rect;
        image.texture = source.texture;
        image.uvRect = new Rect((r.x + r.width * x / ImageWidth) / source.texture.width,
            (r.y + r.height * (ImageHeight - y - height) / ImageHeight) / source.texture.height,
            r.width * width / ImageWidth / source.texture.width,
            r.height * height / ImageHeight / source.texture.height);
    }

    private void RefreshDrawerObjects()
    {
        if (leftDrawerObject == null) return;
        bool desk = currentView == RoomView.Desk;
        leftDrawerCloseButton.SetActive(desk && controller.LeftDrawerOpen && !controller.LeftDrawerCompleted);
        rightDrawerCloseButton.SetActive(desk && controller.RightDrawerOpen && !controller.RightDrawerCompleted);
        leftDrawerObject.gameObject.SetActive(desk && controller.LeftDrawerOpen);
        rightDrawerObject.gameObject.SetActive(desk && controller.RightDrawerOpen);
        BindDrawerCrop(leftDrawerObject, library.emptyPhotoDrawer != null ? library.emptyPhotoDrawer : library.photoDrawer,
            140f, 740f, 380f, 284f);
        BindDrawerCrop(rightDrawerObject, library.emptyUsbDrawer != null ? library.emptyUsbDrawer : library.usbDrawer,
            1000f, 740f, 380f, 284f);
        drawerPhotoObject.gameObject.SetActive(desk && controller.LeftDrawerOpen && !controller.LeftDrawerCompleted && !controller.PhotoFragmentCollected);
        // Until empty USB artwork arrives, the USB already painted in the fallback image remains visible.
        drawerUsbObject.gameObject.SetActive(desk && controller.RightDrawerOpen &&
            !controller.RightDrawerCompleted && !controller.UsbCollected && library.emptyUsbDrawer != null);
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
        titleBackground.gameObject.SetActive(false);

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

    private void CreateDoorPasswordOverlay()
    {
        Image display = CreateImage(imageFrame, "DoorPasswordDisplay",
            new Color(0.015f, 0.01f, 0.012f, 0.86f));
        doorPasswordDisplayObject = display.gameObject;
        SetNormalizedRect(display.rectTransform, 666f, 278f, 236f, 82f);
        doorPasswordDisplayText = CreateText(display.rectTransform, "Digits", "_ _ _", 34,
            TextAnchor.MiddleCenter, new Color(1f, 0.22f, 0.18f, 1f));
        Stretch(doorPasswordDisplayText.rectTransform, 5f);
        doorPasswordDisplayObject.SetActive(false);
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
            "전자 잠금장치를 풀고 필요한 단서를 모두 챙겼다.\n문 너머의 암실로 이동할 수 있다.",
            31, TextAnchor.MiddleCenter, new Color(0.9f, 0.88f, 0.82f, 1f));
        SetAnchoredRect(body.rectTransform, new Vector2(0.5f, 0.46f), new Vector2(900f, 150f));

        Image continueBackground = CreateImage(overlay.rectTransform, "ContinueToRoom2Button",
            new Color(0.28f, 0.20f, 0.07f, 0.98f));
        clearContinueButton = continueBackground.rectTransform;
        SetAnchoredRect(clearContinueButton, new Vector2(0.5f, 0.30f), new Vector2(360f, 86f));
        Text continueText = CreateText(clearContinueButton, "Label", "2번 방으로", 31,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(continueText.rectTransform, 8f);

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
        AddPixelHotspot(RoomView.Overview, 710f, 800f, 190f, 170f,
            "바닥의 휴대전화 확인", () => OpenItemChoice(InventoryItemType.Phone),
            () => !controller.PhoneCollected);

        AddPixelHotspot(RoomView.Desk, 548f, 105f, 150f, 205f,
            "To Do List 읽기", () => SetView(RoomView.TodoList, true));
        AddPixelHotspot(RoomView.Desk, 700f, 105f, 165f, 205f,
            "하루일과 읽기", () => SetView(RoomView.DailySchedule, true));
        AddPixelHotspot(RoomView.Desk, 555f, 440f, 345f, 180f,
            "신문 읽기", controller.ReadNewspaper);
        AddPixelHotspot(RoomView.Desk, 140f, 740f, 380f, 284f,
            "왼쪽 서랍 열기·닫기", OpenPhotoDrawerView, () => !controller.LeftDrawerCompleted);
        AddPixelHotspot(RoomView.Desk, 1000f, 740f, 380f, 284f,
            "오른쪽 서랍 열기·닫기", OpenUsbDrawerView, () => !controller.RightDrawerCompleted);

        AddPixelHotspot(RoomView.UsbDrawer, 1040f, 700f, 275f, 230f,
            "서랍 안 USB 확인", () => OpenItemChoice(InventoryItemType.USB),
            () => controller.RightDrawerOpen && !controller.RightDrawerCompleted && !controller.UsbCollected);
        AddPixelHotspot(RoomView.PhotoDrawer, 180f, 735f, 260f, 190f,
            "오래된 단체사진 조각 확인", () => OpenItemChoice(InventoryItemType.PhotoFragment),
            () => controller.LeftDrawerOpen && !controller.LeftDrawerCompleted && !controller.PhotoFragmentCollected);

        AddPixelHotspot(RoomView.RightWall, 320f, 120f, 810f, 660f,
            "벽에 걸린 범행 도구 살펴보기", controller.InspectTools);

        AddPixelHotspot(RoomView.Door, 520f, 85f, 500f, 820f,
            "출입문 열기", controller.TryExitRoom);
        AddPixelHotspot(RoomView.Door, 1055f, 310f, 145f, 190f,
            "전자 잠금장치 확인", InspectDoorKeypad);

        AddPixelHotspot(RoomView.PhoneHome, 630f, 275f, 120f, 150f,
            "민서와 서윤의 문자 확인", () => SetPhoneView(RoomView.PhoneMessages));
        AddPixelHotspot(RoomView.PhoneHome, 750f, 275f, 120f, 150f,
            "갤러리의 문 비밀번호 힌트 확인", () => SetPhoneView(RoomView.PhoneGallery));

        RegisterDoorKey(1, 664f, 420f);
        RegisterDoorKey(2, 747f, 420f);
        RegisterDoorKey(3, 830f, 420f);
        RegisterDoorKey(4, 664f, 507f);
        RegisterDoorKey(5, 747f, 507f);
        RegisterDoorKey(6, 830f, 507f);
        RegisterDoorKey(7, 664f, 594f);
        RegisterDoorKey(8, 747f, 594f);
        RegisterDoorKey(9, 830f, 594f);
        AddPixelHotspot(RoomView.DoorKeypad, 664f, 681f, 72f, 72f,
            "한 자리 지우기", DeleteDoorPasswordDigit, () => !controller.DoorUnlocked);
        RegisterDoorKey(0, 747f, 681f);
        AddPixelHotspot(RoomView.DoorKeypad, 830f, 681f, 72f, 72f,
            "문 비밀번호 확인", SubmitDoorPassword, () => !controller.DoorUnlocked);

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

    private void RegisterDoorKey(int number, float x, float y)
    {
        AddPixelHotspot(RoomView.DoorKeypad, x, y, 72f, 72f, $"숫자 {number}",
            () => AddDoorPasswordDigit(number), () => !controller.DoorUnlocked);
    }

    private void OpenUsbDrawerView() => controller.ToggleRightDrawer();

    private void OpenPhotoDrawerView() => controller.ToggleLeftDrawer();

    public void OpenItemChoice(InventoryItemType type)
    {
        if (inventory.HasItem(type)) return;
        string title;
        Sprite sprite;
        Action acquire;
        switch (type)
        {
            case InventoryItemType.Phone:
                title = "휴대전화"; sprite = library.phoneItem; acquire = controller.OpenPhone;
                break;
            case InventoryItemType.USB:
                if (!controller.RightDrawerOpen || controller.RightDrawerCompleted) return;
                title = "USB"; sprite = library.usbItem; acquire = controller.CollectUsb;
                break;
            case InventoryItemType.PhotoFragment:
                if (!controller.LeftDrawerOpen || controller.LeftDrawerCompleted) return;
                title = "사진 조각"; sprite = library.photoFragmentItem; acquire = controller.CollectPhotoFragment;
                break;
            default: return;
        }
        fieldInspectImage.gameObject.SetActive(false);
        Action pickup = () =>
        {
            fieldChoiceModal.Close();
            acquire();
            sceneImage.sprite = GetSprite(currentView);
            magnifierSceneImage.sprite = sceneImage.sprite;
            RefreshDrawerObjects();
        };
        fieldChoiceModal.Bind(title, string.Empty,
            type == InventoryItemType.Phone ? "사용한다" : "확인한다", () =>
            {
                if (type == InventoryItemType.Phone)
                {
                    fieldChoiceModal.Close();
                    controller.UsePhone();
                    return;
                }
                fieldInspectImage.sprite = sprite;
                fieldInspectImage.gameObject.SetActive(sprite != null);
                fieldChoiceModal.BindTwoActions(title, string.Empty,
                    "획득한다", pickup, "닫기", () => fieldChoiceModal.Close());
            }, "획득한다", pickup, "취소", () => fieldChoiceModal.Close());
        fieldChoiceModal.Open();
    }

    private void InspectDoorKeypad()
    {
        enteredDoorPassword = string.Empty;
        RefreshDoorPasswordDisplay();
        SetView(RoomView.DoorKeypad, true);
        if (!controller.DoorUnlocked)
            ShowMessage("세 자리 비밀번호가 필요하다. 휴대전화 갤러리의 격자 힌트와 관련 있어 보인다.");
    }

    private void AddDoorPasswordDigit(int number)
    {
        if (enteredDoorPassword.Length >= 3)
            return;

        enteredDoorPassword += number.ToString();
        RefreshDoorPasswordDisplay();
    }

    private void DeleteDoorPasswordDigit()
    {
        if (enteredDoorPassword.Length == 0)
            return;

        enteredDoorPassword = enteredDoorPassword.Substring(0, enteredDoorPassword.Length - 1);
        RefreshDoorPasswordDisplay();
    }

    private void SubmitDoorPassword()
    {
        if (doorUnlockFeedbackPending) return;
        if (controller.SubmitDoorPassword(enteredDoorPassword))
        {
            doorUnlockFeedbackPending = true;
            doorPasswordDisplayText.text = "잠금 해제";
            StartCoroutine(ReturnAfterDoorUnlock());
            return;
        }

        enteredDoorPassword = string.Empty;
        RefreshDoorPasswordDisplay();
    }

    private IEnumerator ReturnAfterDoorUnlock()
    {
        yield return new WaitForSecondsRealtime(1f);
        doorUnlockFeedbackPending = false;
        if (currentView == RoomView.DoorKeypad)
            GoBack();
    }

    private void RefreshDoorPasswordDisplay()
    {
        if (doorPasswordDisplayText == null)
            return;

        string display = string.Empty;
        for (int i = 0; i < 3; i++)
        {
            display += i < enteredDoorPassword.Length ? enteredDoorPassword[i].ToString() : "_";
            if (i < 2)
                display += " ";
        }

        doorPasswordDisplayText.text = display;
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
        if (hasCurrentView && nextView == currentView)
            return;

        if (rememberCurrent && hasCurrentView)
            history.Push(currentView);

        currentView = nextView;
        hasCurrentView = true;
        RefreshDrawerObjects();
        sceneImage.sprite = GetSprite(nextView);
        magnifierSceneImage.sprite = sceneImage.sprite;
        magnifierHiddenImage.sprite = GetHiddenSprite(nextView);
        magnifierHiddenImage.gameObject.SetActive(magnifierHiddenImage.sprite != null);
        screenTitle.text = GetViewTitle(nextView);
        backButton.gameObject.SetActive(history.Count > 0);
        hintText.text = GetViewHint(nextView);

        passwordDisplayObject.SetActive(nextView == RoomView.Phone && !controller.PhoneUnlocked);
        doorPasswordDisplayObject.SetActive(nextView == RoomView.DoorKeypad && !controller.DoorUnlocked);
        doorStatusObject.SetActive(nextView == RoomView.Door);
        RefreshDoorStatus();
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
                return controller.PhoneCollected && library.overviewWithoutPhone != null
                    ? library.overviewWithoutPhone
                    : library.overview;
            case RoomView.Desk: return library.desk;
            case RoomView.RightWall: return library.rightWall;
            case RoomView.Door: return library.door;
            case RoomView.DoorKeypad: return library.doorKeypad;
            case RoomView.TodoList: return library.todoList;
            case RoomView.Newspaper: return library.newspaper;
            case RoomView.DailySchedule: return library.dailySchedule;
            case RoomView.Drawer: return library.drawer;
            case RoomView.UsbDrawer:
                return controller.RightDrawerCompleted && library.emptyUsbDrawer != null
                    ? library.emptyUsbDrawer
                    : library.usbDrawer;
            case RoomView.UsbDetail: return library.usbDetail;
            case RoomView.PhotoDrawer:
                return controller.LeftDrawerCompleted && library.emptyPhotoDrawer != null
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
            case RoomView.Phone: return "힌트: To Do List를 숫자로 바꿔 입력 · * 지우기 · # 확인";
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
        foreach (Hotspot hotspot in hotspots)
        {
            if (hotspot.highlight != null)
                hotspot.highlight.color = Color.clear;
        }
    }

    private bool IsHotspotEnabled(Hotspot hotspot)
    {
        return hotspot.view == currentView &&
               hotspot.rect.gameObject.activeInHierarchy &&
               (hotspot.isEnabled == null || hotspot.isEnabled());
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
        hotspots.Add(new Hotspot
        {
            view = view,
            rect = rect,
            highlight = highlight,
            hoverText = hoverText,
            action = action,
            isEnabled = isEnabled
        });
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
