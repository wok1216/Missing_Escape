using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Room4ImageNavigationUI : MonoBehaviour
{
    private enum RoomView
    {
        Overview,
        LeftWall,
        Map,
        RightWall,
        NewspaperOne,
        NewspaperTwo,
        MemoOne,
        MemoTwo,
        DrawerKeypad,
        Drawer,
        Door,
        DoorKeypad
    }

    private sealed class Hotspot
    {
        public RoomView view;
        public RectTransform rect;
        public Image highlight;
        public Color normalColor;
        public string hoverText;
        public Action action;
        public Func<bool> isEnabled;
    }

    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;

    private readonly List<Hotspot> hotspots = new List<Hotspot>();
    private readonly Stack<RoomView> history = new Stack<RoomView>();

    private Room4GameController controller;
    private InventoryManager inventory;
    private Room4ImageLibrary library;
    private Room4PuzzleSettings settings;
    private Canvas canvas;
    private AspectRatioFitter imageAspect;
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

    private GameObject drawerKeypadControls;
    private GameObject doorKeypadControls;
    private Text drawerKeypadDisplay;
    private Text doorKeypadDisplay;
    private string enteredPassword = string.Empty;

    private GameObject mapClueRoot;
    private Text firstMapClueText;
    private Text secondMapClueText;

    private Canvas resultCanvas;
    private GameObject roomClearOverlay;
    private RectTransform nextRoomButton;

    public bool IsMapView => hasCurrentView && currentView == RoomView.Map;
    public bool HasAdjustableMapClues => firstMapClueText != null && secondMapClueText != null;
    public bool HasArtworkAlignedKeypads =>
        drawerKeypadControls != null && doorKeypadControls != null &&
        drawerKeypadDisplay != null && doorKeypadDisplay != null;
    public bool IsFilmResultVisible => IsMapView && controller != null && controller.FilmPlacedOnMap;

    public void Initialize(
        Room4GameController roomController,
        InventoryManager inventoryManager,
        Room4ImageLibrary imageLibrary,
        Room4PuzzleSettings puzzleSettings)
    {
        controller = roomController;
        inventory = inventoryManager;
        library = imageLibrary;
        settings = puzzleSettings;
        uiFont = CreateRuntimeFont();

        CreateCanvas();
        CreateNavigationChrome();
        CreateMapClueOverlay();
        CreateKeypadOverlay();
        CreateRoomClearOverlay();
        RegisterHotspots();

        initialized = true;
        SetView(RoomView.Overview, false);
        ShowMessage("4번 방 시작. 양쪽 벽의 기록과 출입문을 조사하자. 남은 시간은 앞 방과 공유된다.");
    }

    private void Update()
    {
        if (!initialized || Pointer.current == null)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();
        bool pressed = Pointer.current.press.wasPressedThisFrame;

        if (roomClearOverlay.activeSelf)
        {
            if (pressed && RectTransformUtility.RectangleContainsScreenPoint(
                    nextRoomButton, pointerPosition, resultCanvas.worldCamera))
                controller.MoveToNextRoom();
            return;
        }

        if (controller.TimeExpired)
            return;

        if (inventory != null && (inventory.ConsumedPointerDownThisFrame ||
            inventory.IsPointerOverInventory(pointerPosition)))
        {
            ClearHotspotHighlights();
            return;
        }

        bool pointerOverBack = backButton.gameObject.activeSelf &&
            RectTransformUtility.RectangleContainsScreenPoint(backButton, pointerPosition, canvas.worldCamera);

        if (pointerOverBack)
            ClearHotspotHighlights();
        else
            UpdateHotspotHighlight(pointerPosition);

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

        ApplySprite(GetSprite(currentView));
        hintText.text = GetViewHint(currentView);
        RefreshMapClueOverlay();
    }

    public void ShowMessage(string message)
    {
        if (messageText == null)
            return;

        if (messageRoutine != null)
            StopCoroutine(messageRoutine);

        messageText.text = message;
        messageBar.SetActive(true);
        messageRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    public void ShowMap()
    {
        inventory?.CloseInventory();
        SetView(RoomView.Map, true);
    }

    public void ShowRoomClear()
    {
        roomClearOverlay.SetActive(true);
    }

    public void HideRoomClear()
    {
        roomClearOverlay.SetActive(false);
    }

    private void CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Room4Canvas");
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

        Image background = CreateImage(canvasRect, "LetterboxBackground", Color.black);
        Stretch(background.rectTransform);

        GameObject frameObject = new GameObject("ImageFrame");
        frameObject.transform.SetParent(canvasRect, false);
        imageFrame = frameObject.AddComponent<RectTransform>();
        Stretch(imageFrame);

        imageAspect = frameObject.AddComponent<AspectRatioFitter>();
        imageAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        imageAspect.aspectRatio = ImageWidth / ImageHeight;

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
        SetNormalizedRect(titleBackground.rectTransform, 578f, 28f, 380f, 64f);
        screenTitle = CreateText(titleBackground.rectTransform, "ScreenTitle", string.Empty, 28,
            TextAnchor.MiddleCenter, new Color(0.95f, 0.88f, 0.72f, 1f));
        Stretch(screenTitle.rectTransform, 8f);

        Image hintBackground = CreateImage(imageFrame, "HintBackground",
            new Color(0.015f, 0.018f, 0.028f, 0.86f));
        SetNormalizedRect(hintBackground.rectTransform, 270f, 952f, 996f, 54f);
        hintText = CreateText(hintBackground.rectTransform, "Hint", string.Empty, 22,
            TextAnchor.MiddleCenter, new Color(0.9f, 0.86f, 0.77f, 1f));
        Stretch(hintText.rectTransform, 10f);

        Image messageBackground = CreateImage(imageFrame, "MessageBar",
            new Color(0.015f, 0.014f, 0.019f, 0.95f));
        messageBar = messageBackground.gameObject;
        SetNormalizedRect(messageBackground.rectTransform, 268f, 824f, 1000f, 112f);
        messageText = CreateText(messageBackground.rectTransform, "Message", string.Empty, 27,
            TextAnchor.MiddleCenter, new Color(0.98f, 0.93f, 0.82f, 1f));
        Stretch(messageText.rectTransform, 24f);
        messageBar.SetActive(false);
    }

    private void CreateMapClueOverlay()
    {
        mapClueRoot = new GameObject("AdjustableMapClues");
        mapClueRoot.transform.SetParent(imageFrame, false);
        RectTransform rootRect = mapClueRoot.AddComponent<RectTransform>();
        Stretch(rootRect);

        firstMapClueText = CreateText(rootRect, "FirstMapClue", settings.firstMapClue,
            settings.mapClueFontSize, TextAnchor.MiddleCenter, settings.mapClueColor);
        secondMapClueText = CreateText(rootRect, "SecondMapClue", settings.secondMapClue,
            settings.mapClueFontSize, TextAnchor.MiddleCenter, settings.mapClueColor);
        RefreshMapClueOverlay();
    }

    private void RefreshMapClueOverlay()
    {
        if (mapClueRoot == null)
            return;

        bool shouldShow = IsMapView && controller.FilmPlacedOnMap;
        mapClueRoot.SetActive(shouldShow);
        if (!shouldShow)
            return;

        ConfigureMapClue(firstMapClueText, settings.firstMapClue,
            settings.firstMapCluePosition);
        ConfigureMapClue(secondMapClueText, settings.secondMapClue,
            settings.secondMapCluePosition);
    }

    private void ConfigureMapClue(Text clueText, string content, Vector2 position)
    {
        clueText.text = content;
        clueText.fontSize = settings.mapClueFontSize;
        clueText.color = settings.mapClueColor;
        SetPixelCenteredRect(clueText.rectTransform, position, settings.mapClueSize);
    }

    private void CreateKeypadOverlay()
    {
        CreateDrawerKeypadControls();
        CreateDoorKeypadControls();
    }

    private void CreateDrawerKeypadControls()
    {
        drawerKeypadControls = CreateStretchRoot("DrawerKeypadControls");
        RectTransform rootRect = drawerKeypadControls.GetComponent<RectTransform>();

        float[] columns = { 155f, 567f, 978f };
        float[] columnWidths = { 366f, 356f, 393f };
        float[] rows = { 110f, 389f, 655f };
        float[] rowHeights = { 227f, 220f, 240f };

        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                string digit = (row * 3 + column + 1).ToString();
                Image hitArea = CreateImage(rootRect, $"DrawerKey_{digit}", Color.clear);
                SetNormalizedRect(hitArea.rectTransform, columns[column], rows[row],
                    columnWidths[column], rowHeights[row]);

                string capturedDigit = digit;
                AddHotspot(RoomView.DrawerKeypad, hitArea.rectTransform, $"숫자 {digit}",
                    () => AddPasswordDigit(capturedDigit), null, hitArea);
            }
        }

        Image footer = CreateImage(rootRect, "DrawerKeypadFooter",
            new Color(0.015f, 0.015f, 0.018f, 0.9f));
        SetNormalizedRect(footer.rectTransform, 70f, 908f, 1396f, 106f);

        drawerKeypadDisplay = CreateText(rootRect, "DrawerDigits", "_ _ _ _ _", 35,
            TextAnchor.MiddleCenter, new Color(0.78f, 1f, 0.82f, 1f));
        SetNormalizedRect(drawerKeypadDisplay.rectTransform, 160f, 920f, 540f, 82f);

        CreateVisibleKeypadButton(rootRect, RoomView.DrawerKeypad,
            "DrawerZero", "0", 720f, 920f, 150f, 82f,
            () => AddPasswordDigit("0"), "숫자 0");
        CreateVisibleKeypadButton(rootRect, RoomView.DrawerKeypad,
            "DrawerDelete", "←", 890f, 920f, 190f, 82f,
            DeletePasswordDigit, "마지막 숫자 지우기");
        CreateVisibleKeypadButton(rootRect, RoomView.DrawerKeypad,
            "DrawerSubmit", "확인", 1100f, 920f, 226f, 82f,
            SubmitCurrentPassword, "서랍 비밀번호 확인", true);

        drawerKeypadControls.SetActive(false);
    }

    private void CreateDoorKeypadControls()
    {
        doorKeypadControls = CreateStretchRoot("DoorKeypadControls");
        RectTransform rootRect = doorKeypadControls.GetComponent<RectTransform>();

        doorKeypadDisplay = CreateText(rootRect, "DoorDigits", "_ _ _ _", 34,
            TextAnchor.MiddleCenter, new Color(0.5f, 1f, 0.62f, 0.9f));
        SetNormalizedRect(doorKeypadDisplay.rectTransform, 854f, 257f, 298f, 92f);

        float[] columns = { 716f, 875f, 1037f };
        float[] columnWidths = { 116f, 119f, 110f };
        float[] rows = { 430f, 525f, 621f, 722f };
        float[] rowHeights = { 75f, 78f, 82f, 84f };
        string[] labels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "*", "0", "#" };

        for (int i = 0; i < labels.Length; i++)
        {
            string label = labels[i];
            int column = i % 3;
            int row = i / 3;
            Image hitArea = CreateImage(rootRect, $"DoorKey_{label}_{i}", Color.clear);
            SetNormalizedRect(hitArea.rectTransform, columns[column], rows[row],
                columnWidths[column], rowHeights[row]);

            Action action;
            string hoverText;
            if (label == "*")
            {
                action = DeletePasswordDigit;
                hoverText = "마지막 숫자 지우기";
            }
            else if (label == "#")
            {
                action = SubmitCurrentPassword;
                hoverText = "출입문 비밀번호 확인";
            }
            else
            {
                string capturedDigit = label;
                action = () => AddPasswordDigit(capturedDigit);
                hoverText = $"숫자 {label}";
            }

            AddHotspot(RoomView.DoorKeypad, hitArea.rectTransform,
                hoverText, action, null, hitArea);
        }

        doorKeypadControls.SetActive(false);
    }

    private GameObject CreateStretchRoot(string objectName)
    {
        GameObject root = new GameObject(objectName);
        root.transform.SetParent(imageFrame, false);
        RectTransform rect = root.AddComponent<RectTransform>();
        Stretch(rect);
        return root;
    }

    private void CreateVisibleKeypadButton(
        RectTransform parent,
        RoomView view,
        string objectName,
        string label,
        float x,
        float y,
        float width,
        float height,
        Action action,
        string hoverText,
        bool isSubmit = false)
    {
        Image button = CreateImage(parent, objectName,
            isSubmit ? new Color(0.42f, 0.23f, 0.06f, 0.96f) : new Color(0.13f, 0.13f, 0.15f, 0.96f));
        SetNormalizedRect(button.rectTransform, x, y, width, height);

        Text labelText = CreateText(button.rectTransform, "Label", label,
            isSubmit ? 25 : 34, TextAnchor.MiddleCenter, Color.white);
        Stretch(labelText.rectTransform, 5f);
        AddHotspot(view, button.rectTransform, hoverText, action, null, button);
    }

    private void CreateRoomClearOverlay()
    {
        GameObject canvasObject = new GameObject("Room4ResultCanvas");
        canvasObject.transform.SetParent(transform, false);
        resultCanvas = canvasObject.AddComponent<Canvas>();
        resultCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        resultCanvas.sortingOrder = 300;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ImageWidth, ImageHeight);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        Image overlay = CreateImage(canvasRect, "RoomClearOverlay",
            new Color(0.006f, 0.007f, 0.012f, 0.985f));
        roomClearOverlay = overlay.gameObject;
        Stretch(overlay.rectTransform);

        Text title = CreateText(overlay.rectTransform, "Title", "ROOM 4  CLEAR", 62,
            TextAnchor.MiddleCenter, new Color(0.86f, 0.68f, 0.24f, 1f));
        SetNormalizedRect(title.rectTransform, 270f, 210f, 996f, 120f);

        Text body = CreateText(overlay.rectTransform, "Body",
            "지도와 필름의 좌표를 조합해 출입문을 열었다.\n다음 방에서도 남은 시간이 그대로 이어진다.",
            32, TextAnchor.MiddleCenter, new Color(0.92f, 0.9f, 0.84f, 1f));
        SetNormalizedRect(body.rectTransform, 290f, 360f, 956f, 210f);

        Image nextButtonImage = CreateImage(overlay.rectTransform, "NextRoomButton",
            new Color(0.44f, 0.25f, 0.08f, 0.96f));
        nextRoomButton = nextButtonImage.rectTransform;
        SetNormalizedRect(nextRoomButton, 608f, 670f, 320f, 92f);
        Text buttonText = CreateText(nextRoomButton, "Label", "5번 방으로", 30,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(buttonText.rectTransform, 8f);
        roomClearOverlay.SetActive(false);
    }

    private void RegisterHotspots()
    {
        AddPixelHotspot(RoomView.Overview, 0f, 140f, 470f, 760f,
            "왼쪽 벽의 사진과 지도 살펴보기", () => SetView(RoomView.LeftWall, true));
        AddPixelHotspot(RoomView.Overview, 520f, 160f, 500f, 720f,
            "출입문을 자세히 살펴보기", () => SetView(RoomView.Door, true));
        AddPixelHotspot(RoomView.Overview, 1030f, 110f, 506f, 790f,
            "오른쪽 벽의 신문과 책상 살펴보기", () => SetView(RoomView.RightWall, true));

        AddPixelHotspot(RoomView.LeftWall, 720f, 55f, 710f, 470f,
            "벽에 붙은 지도 확대", ShowMap);
        AddPixelHotspot(RoomView.Map, 120f, 100f, 1296f, 790f,
            "인벤토리의 필름을 지도 위에 올리기", PlaceFilmOnMap,
            () => !controller.FilmPlacedOnMap);

        AddPixelHotspot(RoomView.RightWall, 475f, 45f, 450f, 525f,
            "첫 번째 신문 읽기", () => SetView(RoomView.NewspaperOne, true));
        AddPixelHotspot(RoomView.RightWall, 925f, 45f, 450f, 525f,
            "낱말퀴즈 신문 읽기", () => SetView(RoomView.NewspaperTwo, true));
        AddPixelHotspot(RoomView.RightWall, 185f, 565f, 225f, 250f,
            "W 메모 읽기", () => SetView(RoomView.MemoOne, true));
        AddPixelHotspot(RoomView.RightWall, 445f, 565f, 225f, 250f,
            "X 메모 읽기", () => SetView(RoomView.MemoTwo, true));
        AddPixelHotspot(RoomView.RightWall, 700f, 565f, 225f, 250f,
            "메모장 확인", () => ShowMessage("메모장에는 ‘시작의 숫자를 순서대로’라고 적혀 있다."));
        AddPixelHotspot(RoomView.RightWall, 1190f, 830f, 235f, 180f,
            "서랍 키패드 확인", OpenDrawerOrKeypad);

        AddPixelHotspot(RoomView.Drawer, 1085f, 760f, 400f, 210f,
            "서랍 안의 투명 필름 습득", controller.CollectFilm,
            () => !controller.FilmCollected);

        AddPixelHotspot(RoomView.Door, 360f, 455f, 340f, 250f,
            "출입문 키패드 확대", () => SetView(RoomView.DoorKeypad, true));
    }

    private void OpenDrawerOrKeypad()
    {
        SetView(controller.DrawerOpened ? RoomView.Drawer : RoomView.DrawerKeypad, true);
    }

    private void PlaceFilmOnMap()
    {
        // bool 반환값은 클릭 처리에서 필요하지 않으므로 여기서 소비합니다.
        controller.TryPlaceFilmOnMap();
    }

    private void AddPasswordDigit(string digit)
    {
        if (enteredPassword.Length >= GetRequiredPasswordLength())
            return;

        enteredPassword += digit;
        RefreshKeypadDisplay();
    }

    private void DeletePasswordDigit()
    {
        if (enteredPassword.Length == 0)
            return;

        enteredPassword = enteredPassword.Substring(0, enteredPassword.Length - 1);
        RefreshKeypadDisplay();
    }

    private void SubmitCurrentPassword()
    {
        int requiredLength = GetRequiredPasswordLength();
        if (enteredPassword.Length != requiredLength)
        {
            ShowMessage($"숫자 {GetKoreanDigitCount(requiredLength)} 자리를 모두 입력하세요.");
            return;
        }

        if (currentView == RoomView.DrawerKeypad)
        {
            if (controller.SubmitDrawerPassword(enteredPassword))
                SetView(RoomView.Drawer, false);
            else
                ResetEnteredPassword();
            return;
        }

        if (currentView == RoomView.DoorKeypad)
        {
            if (!controller.SubmitDoorPassword(enteredPassword))
                ResetEnteredPassword();
        }
    }

    private void ResetEnteredPassword()
    {
        enteredPassword = string.Empty;
        RefreshKeypadDisplay();
    }

    private void RefreshKeypadDisplay()
    {
        if (drawerKeypadDisplay != null)
            drawerKeypadDisplay.text = BuildPasswordDisplay(5);
        if (doorKeypadDisplay != null)
            doorKeypadDisplay.text = BuildPasswordDisplay(4);
    }

    private string BuildPasswordDisplay(int requiredLength)
    {
        string display = string.Empty;
        for (int i = 0; i < requiredLength; i++)
        {
            display += i < enteredPassword.Length ? enteredPassword[i].ToString() : "_";
            if (i < requiredLength - 1)
                display += " ";
        }

        return display;
    }

    private int GetRequiredPasswordLength()
    {
        return currentView == RoomView.DrawerKeypad ? 5 : 4;
    }

    private static string GetKoreanDigitCount(int requiredLength)
    {
        return requiredLength == 5 ? "다섯" : "네";
    }

    private void SetView(RoomView nextView, bool rememberCurrent)
    {
        if (hasCurrentView && nextView == currentView)
            return;

        if (rememberCurrent && hasCurrentView)
            history.Push(currentView);

        currentView = nextView;
        hasCurrentView = true;
        ApplySprite(GetSprite(nextView));
        screenTitle.text = GetViewTitle(nextView);
        hintText.text = GetViewHint(nextView);
        backButton.gameObject.SetActive(history.Count > 0);

        bool isDrawerKeypad = nextView == RoomView.DrawerKeypad;
        bool isDoorKeypad = nextView == RoomView.DoorKeypad;
        drawerKeypadControls.SetActive(isDrawerKeypad);
        doorKeypadControls.SetActive(isDoorKeypad);
        bool isKeypadView = isDrawerKeypad || isDoorKeypad;
        if (isKeypadView)
            ResetEnteredPassword();

        RefreshMapClueOverlay();
        ClearHotspotHighlights();
    }

    private void ApplySprite(Sprite sprite)
    {
        sceneImage.sprite = sprite;
        if (sprite != null && sprite.rect.height > 0f)
            imageAspect.aspectRatio = sprite.rect.width / sprite.rect.height;
    }

    private void GoBack()
    {
        if (history.Count == 0)
            return;

        SetView(history.Pop(), false);
    }

    private Sprite GetSprite(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview: return library.overview;
            case RoomView.LeftWall: return library.leftWall;
            case RoomView.Map: return controller.FilmPlacedOnMap ? library.mapWithFilm : library.map;
            case RoomView.RightWall:
                return controller.DrawerOpened ? library.rightWallDrawerOpened : library.rightWall;
            case RoomView.NewspaperOne: return library.newspaperOne;
            case RoomView.NewspaperTwo: return library.newspaperTwo;
            case RoomView.MemoOne: return library.memoOne;
            case RoomView.MemoTwo: return library.memoTwo;
            case RoomView.DrawerKeypad: return library.drawerKeypad;
            case RoomView.Drawer:
                return controller.FilmCollected ? library.drawerEmpty : library.drawerWithFilm;
            case RoomView.Door: return library.door;
            case RoomView.DoorKeypad: return library.doorKeypad;
            default: return library.overview;
        }
    }

    private static string GetViewTitle(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview: return "4번 방";
            case RoomView.LeftWall: return "왼쪽 벽";
            case RoomView.Map: return "94지구 지도";
            case RoomView.RightWall: return "오른쪽 벽";
            case RoomView.NewspaperOne: return "화재 사건 신문";
            case RoomView.NewspaperTwo: return "낱말퀴즈 신문";
            case RoomView.MemoOne: return "W 메모";
            case RoomView.MemoTwo: return "X 메모";
            case RoomView.DrawerKeypad: return "서랍 키패드";
            case RoomView.Drawer: return "열린 서랍";
            case RoomView.Door: return "출입문";
            case RoomView.DoorKeypad: return "출입문 키패드";
            default: return string.Empty;
        }
    }

    private string GetViewHint(RoomView view)
    {
        switch (view)
        {
            case RoomView.Overview:
                return "왼쪽 벽 · 출입문 · 오른쪽 벽을 눌러 조사";
            case RoomView.LeftWall:
                return "오른쪽 위의 지도를 눌러 확대";
            case RoomView.Map:
                if (controller.FilmPlacedOnMap)
                    return $"필름에 나타난 글자: {settings.firstMapClue}, {settings.secondMapClue}";
                return controller.FilmCollected
                    ? "지도를 누르거나 인벤토리의 필름을 더블클릭"
                    : "지도와 겹쳐 볼 투명한 물건을 찾아야 한다";
            case RoomView.RightWall:
                return controller.DrawerOpened
                    ? "신문 · 메모 · 열린 서랍을 눌러 확인"
                    : "신문 2장 · 메모 · 서랍 키패드를 눌러 확인";
            case RoomView.NewspaperOne:
                return "사건 기사와 시간 기록을 읽고 뒤로 이동";
            case RoomView.NewspaperTwo:
                return "가로·세로 낱말을 풀고 시작 칸의 숫자 다섯 자리를 확인";
            case RoomView.MemoOne:
            case RoomView.MemoTwo:
                return "시간과 행동 기록을 신문 단서와 대조";
            case RoomView.DrawerKeypad:
                return "신문 낱말퀴즈에서 찾은 숫자 다섯 자리를 입력하고 확인";
            case RoomView.Drawer:
                return controller.FilmCollected
                    ? "필름을 챙긴 빈 서랍"
                    : "서랍 안의 투명 필름을 눌러 인벤토리에 추가";
            case RoomView.Door:
                return "손잡이 옆 키패드를 눌러 확대";
            case RoomView.DoorKeypad:
                return "지도와 필름 단서로 얻은 숫자 네 자리를 입력하고 확인";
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
                hotspot.highlight.color = hotspot.normalColor.a <= 0.001f
                    ? new Color(1f, 0.72f, 0.2f, 0.14f)
                    : Color.Lerp(hotspot.normalColor, new Color(1f, 0.72f, 0.2f, 1f), 0.24f);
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
                hotspot.highlight.color = hotspot.normalColor;
        }
    }

    private bool IsHotspotEnabled(Hotspot hotspot)
    {
        return hotspot.view == currentView &&
               hotspot.rect.gameObject.activeInHierarchy &&
               (hotspot.isEnabled == null || hotspot.isEnabled());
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
            hoverText = hoverText,
            action = action,
            isEnabled = isEnabled,
            highlight = highlight,
            normalColor = highlight != null ? highlight.color : Color.clear
        });
    }

    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(4.5f);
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
        rect.anchorMin = new Vector2(x / ImageWidth, 1f - (y + height) / ImageHeight);
        rect.anchorMax = new Vector2((x + width) / ImageWidth, 1f - y / ImageHeight);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetPixelCenteredRect(RectTransform rect, Vector2 center, Vector2 size)
    {
        Vector2 anchor = new Vector2(center.x / ImageWidth, 1f - center.y / ImageHeight);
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
