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
        CrosswordCloseup,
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

    private RoomExitOverlay roomClearOverlay;
    private RectTransform filmDropTarget;
    private GameObject hintBackgroundObject;
    private Room4MapRouteGraphic mapRoute;
    private RectTransform mapControls;
    private Text filmToggleLabel;
    private GameObject clearRouteButton;
    private bool mapExampleInitialized;
    public bool CanDrawMapRoute => IsMapView && controller != null &&
        (!controller.FilmPlacedOnMap || !controller.FilmOverlayVisible) && !controller.TimeExpired && !controller.RoomCleared;
    public int MapRoutePointCount => mapRoute != null ? mapRoute.PointCount : 0;
    public bool MapExampleInitialized => mapExampleInitialized;
    public Vector2[] CaptureMapRoute() => mapRoute.CapturePoints();
    public void RestoreMapRoute(bool initialized, Vector2[] points)
    {
        mapExampleInitialized = initialized;
        mapRoute.ClearRoute();
        if (points != null) foreach (Vector2 point in points) mapRoute.Append(point);
        RefreshMapInvestigation();
    }
    private FieldChoiceModal filmModal;
    private Image filmObject;
    private Image filmInspectImage;
    private bool unlockFeedbackPending;

    public bool IsMapView => hasCurrentView && currentView == RoomView.Map;
    public bool HasAdjustableMapClues => firstMapClueText != null && secondMapClueText != null;
    public bool HasArtworkAlignedKeypads =>
        drawerKeypadControls != null && doorKeypadControls != null &&
        drawerKeypadDisplay != null && doorKeypadDisplay != null;
    public bool IsFilmResultVisible => IsMapView && controller != null && controller.FilmPlacedOnMap && controller.FilmOverlayVisible;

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
        CreateMapInvestigation();
        filmObject = CreateImage(imageFrame, "FilmObject", Color.white);
        filmObject.sprite = library.filmItem;
        filmObject.preserveAspect = true;
        SetNormalizedRect(filmObject.rectTransform, 1085f, 760f, 160f, 100f);
        filmModal = new FieldChoiceModal(imageFrame, uiFont,
            "Room4FilmModal", "FilmChoice", new[] { "Inspect", "Acquire", "Cancel" },
            new Vector2(690f, 250f), new Vector2(150f, 52f),
            new Vector2(.5f, .75f), new Vector2(610f, 56f), 29,
            new Vector2(.5f, .55f), new Vector2(610f, 58f), 23,
            new[] { new Vector2(-215f, -80f), new Vector2(0f, -80f), new Vector2(215f, -80f) }, false);
        filmInspectImage = CreateImage(filmModal.RootTransform, "FilmInspect", Color.white);
        filmInspectImage.sprite = library.filmItem;
        filmInspectImage.preserveAspect = true;
        SetPixelCenteredRect(filmInspectImage.rectTransform, new Vector2(768f, 260f), new Vector2(450f, 250f));
        filmInspectImage.gameObject.SetActive(false);

        inventory?.RegisterOutsideNavigation(this, position => backButton != null && backButton.gameObject.activeInHierarchy &&
            !filmModal.IsOpen && !roomClearOverlay.IsVisible && !controller.TimeExpired && !unlockFeedbackPending &&
            !SceneEntryInputGuard.IsBlocked && RoomCountdownTimer.SharedRemainingSeconds > 0f &&
            RectTransformUtility.RectangleContainsScreenPoint(backButton, position, canvas.worldCamera));
        initialized = true;
        SetView(RoomView.Overview, false);
        ShowMessage("4번 방 시작. 양쪽 벽의 기록과 출입문을 조사하자. 남은 시간은 앞 방과 공유된다.");
    }

    private void OnDestroy()
    {
        inventory?.UnregisterOutsideNavigation(this);
    }

    private void LateUpdate()
    {
        if (hintBackgroundObject != null)
            hintBackgroundObject.SetActive(false);
    }

    private void Update()
    {
        if (SceneEntryInputGuard.IsBlocked) return;
        if (!initialized || Pointer.current == null)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();
        bool pressed = Pointer.current.press.wasPressedThisFrame;

        if (roomClearOverlay.IsVisible)
            return;

        if (controller.TimeExpired || unlockFeedbackPending)
            return;

        if (inventory != null && (inventory.ConsumedPointerDownThisFrame ||
            inventory.IsPointerOverInventory(pointerPosition)))
        {
            ClearHotspotHighlights();
            return;
        }

        if (filmModal.IsOpen)
        {
            ClearHotspotHighlights();
            if (pressed)
                for (int i = 0; i < 3; i++)
                    if (filmModal.IsActionVisible(i) && RectTransformUtility.RectangleContainsScreenPoint(
                        filmModal.GetActionRect(i), pointerPosition, canvas.worldCamera))
                    {
                        filmModal.InvokeAction(i);
                        break;
                    }
            return;
        }

        if (pressed && ProcessInspectionOutsideClick(pointerPosition)) return;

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
        RefreshFilmObject();
    }

    public bool ProcessInspectionOutsideClick(Vector2 position)
    {
        if (!initialized || controller.TimeExpired || unlockFeedbackPending || roomClearOverlay.IsVisible ||
            SceneEntryInputGuard.IsBlocked || filmModal.IsOpen ||
            (inventory != null && (inventory.ConsumedPointerDownThisFrame || inventory.IsPointerOverInventory(position)))) return false;
        bool paper = currentView == RoomView.NewspaperOne || currentView == RoomView.NewspaperTwo ||
            currentView == RoomView.MemoOne || currentView == RoomView.MemoTwo || currentView == RoomView.CrosswordCloseup;
        // Each paper is already sprite-cropped and aspect-fitted to imageFrame.
        if (!paper || history.Count == 0 || RectTransformUtility.RectangleContainsScreenPoint(imageFrame, position, canvas.worldCamera)) return false;
        GoBack();
        return true; // Update returns: this press cannot activate the newly exposed wall/newspaper.
    }

    public void ClearMessage()
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = null;
        messageBar.SetActive(false);
    }

    private void RefreshFilmObject()
    {
        if (filmObject != null)
            filmObject.gameObject.SetActive(false); // Film is included in the supplied drawer artwork.
    }

    public void OpenFilmChoice()
    {
        if (!controller.DrawerOpened || controller.FilmCollected || controller.TimeExpired) return;
        filmModal.Close();
        controller.CollectFilm();
    }

    public void ShowMessage(string message)
    {
        if (messageText == null)
            return;

        if (messageRoutine != null)
            StopCoroutine(messageRoutine);

        messageText.text = message;
        messageBar.SetActive(false);
        messageRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    public void ShowMap()
    {
        inventory?.CloseInventory();
        SetView(RoomView.Map, true);
    }

    public void ShowRoomClear()
    {
        roomClearOverlay.Show();
    }

    public void HideRoomClear()
    {
        roomClearOverlay.Hide();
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
        titleBackground.gameObject.SetActive(false);

        Image hintBackground = CreateImage(imageFrame, "HintBackground",
            new Color(0.015f, 0.018f, 0.028f, 0.86f));
        hintBackgroundObject = hintBackground.gameObject;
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

        RefreshMapInvestigation();
        bool shouldShow = false; // Do not overlay Y6/Z8 answers on the film artwork.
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

        Image backdrop = CreateImage(rootRect, "DrawerKeypadBackdrop", new Color(0f, 0f, 0f, .7f));
        Stretch(backdrop.rectTransform);
        Image keypadArt = CreateImage(rootRect, "DrawerKeypadArtwork", Color.white);
        keypadArt.sprite = library.drawerKeypad;
        SetNormalizedRect(keypadArt.rectTransform, 510f, 160f, 510f, 480f);
        float[] columns = { 586f, 716f, 844f };
        float[] columnWidths = { 110f, 110f, 110f };
        float[] rows = { 215f, 347f, 476f };
        float[] rowHeights = { 110f, 110f, 110f };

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
        SetNormalizedRect(footer.rectTransform, 480f, 660f, 600f, 90f);

        drawerKeypadDisplay = CreateText(rootRect, "DrawerDigits", "_ _ _ _", 35,
            TextAnchor.MiddleCenter, new Color(0.78f, 1f, 0.82f, 1f));
        SetNormalizedRect(drawerKeypadDisplay.rectTransform, 500f, 670f, 560f, 70f);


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
            if (label == "*" || label == "#") continue;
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

    private void CreateMapInvestigation()
    {
        GameObject routeObject = new GameObject("MapRoute", typeof(RectTransform));
        routeObject.transform.SetParent(imageFrame, false);
        mapRoute = routeObject.AddComponent<Room4MapRouteGraphic>();
        Stretch(mapRoute.rectTransform);
        mapRoute.color = new Color(.7f, .12f, .06f, .95f);
        mapRoute.raycastTarget = false;

        string[] names = { "병원", "경찰서", "학교", "마트", "법원", "도서관", "카페", "은행", "우체국", "보관함" };
        Vector2[] positions = {
            new Vector2(475f, 215f), new Vector2(835f, 225f), new Vector2(1160f, 195f),
            new Vector2(500f, 465f), new Vector2(760f, 500f), new Vector2(1070f, 535f),
            new Vector2(515f, 715f), new Vector2(745f, 745f), new Vector2(1020f, 780f),
            new Vector2(1260f, 865f)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            Vector2 point = positions[i];
            AddPixelHotspot(RoomView.Map, point.x - 75f, point.y - 45f, 150f, 90f,
                names[i], () => AppendMapRoutePoint(point), () => CanDrawMapRoute);
        }

        GameObject controls = new GameObject("MapInvestigationControls", typeof(RectTransform));
        controls.transform.SetParent(imageFrame, false);
        mapControls = controls.GetComponent<RectTransform>();
        Stretch(mapControls);
        CreateVisibleKeypadButton(mapControls, RoomView.Map, "ToggleFilm", "필름 ON → OFF", 34f, 920f, 310f, 65f,
            controller.ToggleMapFilm, "필름 겹쳐 보기 전환");
        filmToggleLabel = mapControls.Find("ToggleFilm").GetComponentInChildren<Text>();
        CreateVisibleKeypadButton(mapControls, RoomView.Map, "ClearMapRoute", "경로 지우기", 365f, 920f, 275f, 65f,
            ClearMapRoute, "그린 경로 전체 지우기");
        clearRouteButton = mapControls.Find("ClearMapRoute").gameObject;
        RefreshMapInvestigation();
    }

    public void AppendMapRoutePoint(Vector2 point)
    {
        if (CanDrawMapRoute && controller.RemainingSeconds > 0f) mapRoute.Append(point);
    }

    public void ClearMapRoute()
    {
        if (CanDrawMapRoute && controller.RemainingSeconds > 0f) mapRoute.ClearRoute();
    }

    private void RefreshMapInvestigation()
    {
        if (mapControls == null || mapRoute == null) return;
        mapControls.gameObject.SetActive(IsMapView);
        filmToggleLabel.transform.parent.gameObject.SetActive(IsMapView && controller.FilmPlacedOnMap);
        mapRoute.gameObject.SetActive(CanDrawMapRoute);
        clearRouteButton.SetActive(CanDrawMapRoute);
        filmToggleLabel.text = controller.FilmOverlayVisible ? "필름 ON → OFF" : "필름 OFF → ON";
    }

    private void CreateRoomClearOverlay()
    {
        roomClearOverlay = gameObject.AddComponent<RoomExitOverlay>();
        roomClearOverlay.Initialize(4, controller.MoveToNextRoom);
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
            "지도 살펴보기", () => { },
            () => !controller.FilmPlacedOnMap);
        filmDropTarget = hotspots[hotspots.Count - 1].rect;

        AddPixelHotspot(RoomView.RightWall, 475f, 45f, 450f, 525f,
            "첫 번째 신문 읽기", () => SetView(RoomView.NewspaperOne, true));
        AddPixelHotspot(RoomView.RightWall, 925f, 45f, 450f, 525f,
            "낱말퀴즈 신문 읽기", () => SetView(RoomView.NewspaperTwo, true));
        // Newspaper sprite is cropped to 870x1310; only its upper crossword panel opens the closeup.
        AddPixelHotspot(RoomView.NewspaperTwo, 45f, 72f, 1450f, 380f,
            "낱말퀴즈 자세히 보기", () => SetView(RoomView.CrosswordCloseup, true));
        AddPixelHotspot(RoomView.RightWall, 185f, 565f, 225f, 250f,
            "W 메모 읽기", () => SetView(RoomView.MemoOne, true));
        AddPixelHotspot(RoomView.RightWall, 445f, 565f, 225f, 250f,
            "X 메모 읽기", () => SetView(RoomView.MemoTwo, true));
        AddPixelHotspot(RoomView.RightWall, 730f, 580f, 235f, 210f,
            "메모장 확인", () => ShowMessage("세상에 공짜는 없다. 시작의 숫자를 순서대로"));
        AddPixelHotspot(RoomView.RightWall, 1190f, 830f, 235f, 180f,
            "서랍 열기·닫기", OpenDrawerOrKeypad);
        AddPixelHotspot(RoomView.RightWall, 1065f, 825f, 360f, 80f,
            "투명 필름 확인", OpenFilmChoice, () => controller.DrawerOpened && !controller.FilmCollected);

        AddPixelHotspot(RoomView.Drawer, 1065f, 825f, 360f, 80f,
            "서랍 안의 투명 필름 확인", OpenFilmChoice,
            () => !controller.FilmCollected);

        AddPixelHotspot(RoomView.Door, 360f, 455f, 340f, 250f,
            "출입문 키패드 확대", () => SetView(RoomView.DoorKeypad, true), () => !controller.DoorUnlocked);
        AddPixelHotspot(RoomView.Door, 360f, 160f, 820f, 760f,
            "열린 문으로 나가기", controller.TryExitRoom, () => controller.DoorUnlocked);
    }

    private void OpenDrawerOrKeypad()
    {
        if (controller.DrawerUnlocked) controller.ToggleDrawer();
        else SetView(RoomView.DrawerKeypad, true);
    }

    public bool IsFilmDropTarget(Vector2 screenPosition)
    {
        return initialized && IsMapView && !controller.TimeExpired && !controller.RoomCleared &&
            !controller.FilmPlacedOnMap && !filmModal.IsOpen &&
            filmDropTarget != null && filmDropTarget.gameObject.activeInHierarchy &&
            (inventory == null || !inventory.IsPointerOverInventory(screenPosition)) &&
            RectTransformUtility.RectangleContainsScreenPoint(filmDropTarget, screenPosition, canvas.worldCamera);
    }

    private void AddPasswordDigit(string digit)
    {
        if (unlockFeedbackPending || controller.TimeExpired || enteredPassword.Length >= GetRequiredPasswordLength())
            return;

        enteredPassword += digit;
        RefreshKeypadDisplay();
        if (enteredPassword.Length == GetRequiredPasswordLength()) SubmitCurrentPassword();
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
            {
                unlockFeedbackPending = true;
                drawerKeypadDisplay.text = "잠금 해제";
                StartCoroutine(FinishDrawerUnlock());
            }
            else
                ResetEnteredPassword();
            return;
        }

        if (currentView == RoomView.DoorKeypad)
        {
            if (controller.SubmitDoorPassword(enteredPassword))
            {
                unlockFeedbackPending = true;
                doorKeypadDisplay.text = "잠금 해제";
                StartCoroutine(FinishDrawerUnlock());
            }
            else
                ResetEnteredPassword();
        }
    }

    private IEnumerator FinishDrawerUnlock()
    {
        yield return new WaitForSecondsRealtime(InteractionTimingSettings.Current.UnlockDelay);
        unlockFeedbackPending = false;
        if (controller.TimeExpired) yield break;
        bool door = currentView == RoomView.DoorKeypad;
        GoBack();
        if (door) controller.TryExitRoom();
    }

    private void ResetEnteredPassword()
    {
        enteredPassword = string.Empty;
        RefreshKeypadDisplay();
    }

    private void RefreshKeypadDisplay()
    {
        if (drawerKeypadDisplay != null)
            drawerKeypadDisplay.text = BuildPasswordDisplay(4);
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
        return 4;
    }

    private static string GetKoreanDigitCount(int requiredLength)
    {
        return "네";
    }

    private void SetView(RoomView nextView, bool rememberCurrent)
    {
        if (hasCurrentView && nextView == currentView)
            return;

        if (rememberCurrent && hasCurrentView)
            history.Push(currentView);

        currentView = nextView;
        hasCurrentView = true;
        if (nextView == RoomView.Map && !mapExampleInitialized)
        {
            mapExampleInitialized = true;
            // A short editable sample, not a puzzle solution. Never restore it after clearing.
            mapRoute.Append(new Vector2(475f, 215f));
            mapRoute.Append(new Vector2(835f, 225f));
            mapRoute.Append(new Vector2(500f, 465f));
        }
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
        RefreshFilmObject();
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
            case RoomView.Map: return controller.FilmOverlayVisible ? library.mapWithFilm : library.map;
            case RoomView.RightWall:
                return controller.DrawerOpened
                    ? (controller.FilmCollected ? library.rightWallDrawerOpened : library.drawerWithFilm)
                    : library.rightWall;
            case RoomView.NewspaperOne: return library.newspaperOne;
            case RoomView.NewspaperTwo: return library.newspaperTwo;
            case RoomView.CrosswordCloseup: return library.crosswordCloseup;
            case RoomView.MemoOne: return library.memoOne;
            case RoomView.MemoTwo: return library.memoTwo;
            case RoomView.DrawerKeypad: return library.rightWall;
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
            case RoomView.CrosswordCloseup: return "낱말퀴즈 확대";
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
                    return string.Empty;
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
            case RoomView.CrosswordCloseup:
                return "가로·세로 낱말퀴즈를 살펴보자";
            case RoomView.MemoOne:
            case RoomView.MemoTwo:
                return "시간과 행동 기록을 신문 단서와 대조";
            case RoomView.DrawerKeypad:
                return "신문 낱말퀴즈에서 찾은 숫자 네 자리를 입력하고 확인";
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
                hotspot.highlight.color = hotspot.normalColor; // Field targets remain transparent; retain actual control artwork.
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
        return GameUiFont.Current;
    }
}
