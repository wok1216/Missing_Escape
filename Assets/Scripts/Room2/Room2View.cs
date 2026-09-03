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
    private GameObject modalBlocker;
    private GameObject choicePanel;
    private Text choiceTitle;
    private Text choiceDescription;
    private Text inspectButtonLabel;
    private Text acquireButtonLabel;
    private GameObject keypadPanel;
    private InputField keypadInput;
    private Text keypadStatus;
    private GameObject hookObjectLayer;
    private Text hookPlaceholderLabel;
    private GameObject drawerOpenPatch;
    private GameObject rightPhotoPatch;
    private GameObject computerMemoPatch;
    private GameObject drainedSinkPatch;
    private GameObject sinkPhotosPatch;
    private GameObject keypadUnlockedPatch;
    private GameObject revealedMappingPatch;
    private Text revealedMappingLabel;
    private Room2FieldChoice pendingChoice;
    private bool roomPointerGestureBlocked;
    private bool ownsPhonePresentationOverride;

    public Room2ViewSurface CurrentSurface { get; private set; }
    public Room2FieldChoice PendingChoice => pendingChoice;
    public bool IsDrawerVisualOpen => controller != null && controller.IsDrawerOpen;
    public bool IsSinkDrainedVisual => controller != null && controller.Rules.IsSinkDrained;
    public bool IsKeypadUnlockedVisual => controller != null && controller.Rules.IsExitUnlocked;
    public bool IsHookLayerVisible => hookObjectLayer != null && hookObjectLayer.activeSelf;
    public bool IsHookPlaceholderVisible => hookObjectLayer != null && hookObjectLayer.activeSelf && library != null && library.oldMetalHook == null;
    public Sprite HookLayerSprite => hookObjectLayer != null ? hookObjectLayer.GetComponent<Image>().sprite : null;
    public bool IsDrawerLayerVisible => drawerOpenPatch != null && drawerOpenPatch.activeSelf;
    public bool IsComputerMemoLayerVisible => computerMemoPatch != null && computerMemoPatch.activeSelf;
    public bool IsSinkDrainedLayerVisible => drainedSinkPatch != null && drainedSinkPatch.activeSelf;
    public bool IsRevealedMappingLayerVisible => revealedMappingPatch != null && revealedMappingPatch.activeSelf;
    public bool IsFieldModalOpen => modalBlocker != null && modalBlocker.activeSelf;
    public bool FieldModalBlocksRaycasts => modalBlocker != null && modalBlocker.GetComponent<Image>().raycastTarget;
    public Sprite CurrentBackgroundSprite => background != null ? background.sprite : null;
    public string ActiveMappingLabel { get; private set; }
    public Room2EnlargerWorkspaceKind ActiveEnlargerWorkspaceKind => controller != null ? controller.EnlargerWorkspace.Kind : Room2EnlargerWorkspaceKind.Closed;
    public bool IsEnlargerWorkspaceOpen => controller != null && controller.EnlargerWorkspace.IsOpen;
    public bool IsEnlargerResultUsingFallback => controller != null && controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo) &&
        library != null && library.EnlargerResultFor(photo) == null;
    public string MessageText => message != null ? message.text : string.Empty;
    public string KeypadInputText => keypadInput != null ? keypadInput.text : string.Empty;
    public IReadOnlyList<string> ActiveHotspotIds => GetActiveHotspotIds();
    public bool HasBackControl => backButton != null && backButton.gameObject.activeInHierarchy;
    public int HistoryDepth => contextualSurface != null ? contextualSurface.HistoryDepth : 0;

    public void Initialize(Room2GameController roomController, InventoryManager inventoryManager, Room2ImageLibrary imageLibrary)
    {
        controller = roomController ?? throw new ArgumentNullException(nameof(roomController));
        inventory = inventoryManager;
        library = imageLibrary;
        CreateUi();
        contextualSurface = new ContextualImageSurface<Room2ViewSurface, RectTransform>(IsRoomInteractionBlockedForHotspots);
        contextualSurface.SetHighlightClearer(ClearHotspotHighlightById);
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
        if (!TryGetActiveItemUseTarget(screenPosition, out Room2ItemUseTarget target))
        {
            ShowMessage("그곳에는 사용할 수 없다.");
            return ItemUseResult.WrongItem;
        }

        ItemUseResult result = controller.UseItemOnTarget(itemType, target);
        bool showEnlargerWorkspace = target == Room2ItemUseTarget.Enlarger &&
            (result == ItemUseResult.Success || result == ItemUseResult.AlreadyComplete) &&
            controller.EnlargerWorkspace.IsOpen;
        if (result == ItemUseResult.Success || result == ItemUseResult.AlreadyComplete)
            RefreshActiveMapping();

        ShowItemUseResult(target, result);
        if (showEnlargerWorkspace)
            Navigate(Room2ViewSurface.EnlargerReveal, CurrentSurface != Room2ViewSurface.EnlargerReveal);
        else
            Refresh();
        return result;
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
        foreach (Hotspot hotspot in hotspots)
            if (hotspot.id == id)
                return hotspot.highlight.color.a >= .4f;
        return false;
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

        background.sprite = GetBackground(CurrentSurface);
        title.text = GetTitle(CurrentSurface);
        hintText.text = GetDefaultHint(CurrentSurface);
        RefreshActiveMapping();
        RefreshPatches();
        RefreshHotspots();
        if (keypadPanel != null)
            keypadPanel.SetActive(CurrentSurface == Room2ViewSurface.Keypad);
        if (keypadStatus != null)
            keypadStatus.text = controller.Rules.IsExitUnlocked ? "잠금이 풀렸다" : "네 자리 숫자를 입력한다";
    }

    public void BeginCollection(Room2FieldChoice choice)
    {
        pendingChoice = choice;
        ConfigureChoice(choice);
        bool open = choice != Room2FieldChoice.None;
        modalBlocker.SetActive(open);
        choicePanel.SetActive(open);
        if (open)
            modalBlocker.transform.SetAsLastSibling();
    }

    public Room2ActionResult InspectCollection()
    {
        switch (pendingChoice)
        {
            case Room2FieldChoice.Hook:
                ShowMessage(controller.Rules.HasHook ? "고리가 있던 자리만 남았다." : "낡은 금속 고리다. 마개를 당길 수 있을 것 같다.");
                return Room2ActionResult.Success;
            case Room2FieldChoice.RightOldPhotoPiece:
                ShowMessage(controller.Rules.HasRightOldPhotoPiece ? "흐릿한 오른쪽 사진 조각을 다시 확인했다." : "흐릿한 사진 조각이다. 누군가 한 명만 보인다.");
                return Room2ActionResult.Success;
            case Room2FieldChoice.SinkPhotos:
                ShowMessage(controller.Rules.IsSinkDrained ? "물이 빠진 싱크대 바닥에 젖은 사진 네 장이 남아 있다." : "물이 차 있어 사진을 집을 수 없다.");
                return controller.Rules.IsSinkDrained ? Room2ActionResult.Success : Room2ActionResult.MissingPrerequisite;
            case Room2FieldChoice.EnlargerObject:
                ShowMessage("사진을 올리면 바닥에 비친 상을 크게 확인할 수 있을 것 같다.");
                return Room2ActionResult.Success;
            default:
                return Room2ActionResult.IncorrectInput;
        }
    }

    public Room2ActionResult ConfirmCollection()
    {
        if (pendingChoice == Room2FieldChoice.EnlargerObject)
            return UseEnlargerFromChoice();
        return AcquireCollection();
    }

    public Room2ActionResult AcquireCollection()
    {
        Room2ActionResult result;
        switch (pendingChoice)
        {
            case Room2FieldChoice.Hook:
                result = controller.CollectHook();
                break;
            case Room2FieldChoice.RightOldPhotoPiece:
                result = controller.CollectRightOldPhotoPiece();
                break;
            case Room2FieldChoice.SinkPhotos:
                result = controller.CollectSinkPhotos();
                break;
            case Room2FieldChoice.EnlargerObject:
                return UseEnlargerFromChoice();
            default:
                result = Room2ActionResult.IncorrectInput;
                break;
        }

        CloseFieldModal();
        ShowResult(result);
        Refresh();
        return result;
    }

    public void CancelCollection()
    {
        CloseFieldModal();
        Refresh();
    }

    private Room2ActionResult UseEnlargerFromChoice()
    {
        controller.OpenEnlargerBaseWorkspace();
        CloseFieldModal();
        Navigate(Room2ViewSurface.EnlargerReveal);
        return Room2ActionResult.Success;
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
        Room2ActionResult result = controller.SubmitKeypad(code);
        ShowResult(result);
        Refresh();
        return result;
    }

    public Room2ActionResult SubmitKeypadInput()
    {
        Room2ActionResult result = SubmitKeypad(keypadInput != null ? keypadInput.text : string.Empty);
        if (result != Room2ActionResult.Success && keypadInput != null)
            keypadInput.text = string.Empty;
        return result;
    }

    public void SetKeypadInput(string code)
    {
        if (keypadInput != null)
            keypadInput.text = code ?? string.Empty;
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

        CreateStatePatches(font);
        CreateKeypad(font);
        CreateFieldModal(font);
    }

    private void CreateStatePatches(Font font)
    {
        hookObjectLayer = CreateHookObjectLayer(font);
        drawerOpenPatch = CreatePatch("DrawerOpenPatch", 730f, 525f, 340f, 230f, "열린 서랍", font);
        rightPhotoPatch = CreatePatch("RightPhotoPatch", 812f, 590f, 125f, 82f, "사진 조각", font);
        computerMemoPatch = CreatePatch("ComputerMemoScreenPatch", 300f, 690f, 220f, 54f, "메모 화면", font);
        drainedSinkPatch = CreatePatch("DrainedSinkPatch", 325f, 730f, 360f, 82f, "물이 빠진 싱크대", font);
        sinkPhotosPatch = CreatePatch("SinkPhotosPatch", 350f, 700f, 270f, 70f, "젖은 사진 네 장", font);
        keypadUnlockedPatch = CreatePatch("KeypadUnlockedPatch", 760f, 382f, 190f, 52f, "해제됨", font);
        revealedMappingPatch = CreatePatch("RevealedMappingPatch", 515f, 470f, 370f, 120f, string.Empty, font);
        revealedMappingLabel = revealedMappingPatch.GetComponentInChildren<Text>();
    }

    private GameObject CreateHookObjectLayer(Font font)
    {
        Image layer = CreateImage(imageFrame, "OldMetalHookObject", new Color(.09f, .075f, .055f, .88f), false);
        SetPixelRect(layer.rectTransform, 760f, 925f, 320f, 115f);
        hookPlaceholderLabel = CreateText(layer.rectTransform, "Label", "낡은 금속 고리", 22, TextAnchor.MiddleCenter, new Color(.95f, .78f, .42f, 1f), font);
        Stretch(hookPlaceholderLabel.rectTransform, 4f);
        layer.gameObject.SetActive(false);
        return layer.gameObject;
    }

    private GameObject CreatePatch(string name, float x, float y, float width, float height, string label, Font font)
    {
        Image patch = CreateImage(imageFrame, name, new Color(.03f, .02f, .018f, .72f), false);
        SetPixelRect(patch.rectTransform, x, y, width, height);
        Text text = CreateText(patch.rectTransform, "Label", label, 22, TextAnchor.MiddleCenter, new Color(.95f, .78f, .42f, 1f), font);
        Stretch(text.rectTransform, 4f);
        patch.gameObject.SetActive(false);
        return patch.gameObject;
    }

    private void CreateKeypad(Font font)
    {
        keypadPanel = new GameObject("KeypadEntry", typeof(RectTransform), typeof(Image));
        keypadPanel.transform.SetParent(imageFrame, false);
        SetPixelRect(keypadPanel.GetComponent<RectTransform>(), 870f, 290f, 360f, 465f);
        keypadPanel.GetComponent<Image>().color = new Color(.018f, .014f, .012f, .9f);

        keypadStatus = CreateText(keypadPanel.transform as RectTransform, "Status", string.Empty, 22, TextAnchor.MiddleCenter, Color.white, font);
        SetAnchored(keypadStatus.rectTransform, new Vector2(.5f, .9f), new Vector2(300f, 42f));
        GameObject input = new GameObject("CodeInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        input.transform.SetParent(keypadPanel.transform, false);
        SetAnchored(input.GetComponent<RectTransform>(), new Vector2(.5f, .78f), new Vector2(250f, 52f));
        input.GetComponent<Image>().color = Color.black;
        keypadInput = input.GetComponent<InputField>();
        keypadInput.characterLimit = 4;
        keypadInput.contentType = InputField.ContentType.IntegerNumber;
        Text inputText = CreateText(input.GetComponent<RectTransform>(), "Text", string.Empty, 27, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(inputText.rectTransform, 6f);
        keypadInput.textComponent = inputText;

        int digit = 1;
        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                string value = digit.ToString();
                CreateVisibleButton(keypadPanel.transform, "Digit" + value, value, new Vector2(-86f + col * 86f, 52f - row * 62f), () => AppendKeypad(value), font);
                digit++;
            }
        }
        CreateVisibleButton(keypadPanel.transform, "Clear", "CLR", new Vector2(-86f, -145f), ClearKeypad, font);
        CreateVisibleButton(keypadPanel.transform, "Digit0", "0", new Vector2(0f, -145f), () => AppendKeypad("0"), font);
        CreateVisibleButton(keypadPanel.transform, "Submit", "입력", new Vector2(86f, -145f), () => SubmitKeypadInput(), font);
        keypadPanel.SetActive(false);
    }

    private void CreateFieldModal(Font font)
    {
        modalBlocker = new GameObject("FieldModalBlocker", typeof(RectTransform), typeof(Image));
        modalBlocker.transform.SetParent(imageFrame, false);
        Stretch(modalBlocker.GetComponent<RectTransform>());
        Image blocker = modalBlocker.GetComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, .45f);
        blocker.raycastTarget = true;

        choicePanel = new GameObject("FieldChoice", typeof(RectTransform), typeof(Image));
        choicePanel.transform.SetParent(modalBlocker.transform, false);
        SetAnchored(choicePanel.GetComponent<RectTransform>(), new Vector2(.5f, .5f), new Vector2(690f, 250f));
        choicePanel.GetComponent<Image>().color = new Color(.055f, .045f, .04f, .98f);
        choiceTitle = CreateText(choicePanel.GetComponent<RectTransform>(), "Title", string.Empty, 29, TextAnchor.MiddleCenter, new Color(.96f, .78f, .42f, 1f), font);
        SetAnchored(choiceTitle.rectTransform, new Vector2(.5f, .75f), new Vector2(610f, 56f));
        choiceDescription = CreateText(choicePanel.GetComponent<RectTransform>(), "Description", string.Empty, 23, TextAnchor.MiddleCenter, Color.white, font);
        SetAnchored(choiceDescription.rectTransform, new Vector2(.5f, .55f), new Vector2(610f, 58f));
        Button inspect = CreateVisibleButton(choicePanel.transform, "Inspect", "확인한다", new Vector2(-215f, -80f), () => InspectCollection(), font);
        inspect.GetComponent<RectTransform>().sizeDelta = new Vector2(150f, 52f);
        inspectButtonLabel = inspect.GetComponentInChildren<Text>();
        Button acquire = CreateVisibleButton(choicePanel.transform, "Acquire", "획득한다", new Vector2(0f, -80f), () => AcquireCollection(), font);
        acquire.GetComponent<RectTransform>().sizeDelta = new Vector2(150f, 52f);
        acquireButtonLabel = acquire.GetComponentInChildren<Text>();
        Button cancel = CreateVisibleButton(choicePanel.transform, "Cancel", "취소", new Vector2(215f, -80f), CancelCollection, font);
        cancel.GetComponent<RectTransform>().sizeDelta = new Vector2(150f, 52f);
        modalBlocker.SetActive(false);
        choicePanel.SetActive(false);
    }

    private Button CreateVisibleButton(Transform parent, string name, string label, Vector2 position, Action action, Font font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(82f, 52f);
        Image image = go.GetComponent<Image>();
        image.color = new Color(.14f, .11f, .09f, .96f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => { if (CanProcessRoomUiAction()) action(); });
        Text text = CreateText(rect, "Label", label, 21, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(text.rectTransform, 4f);
        return button;
    }

    private void RegisterHotspots()
    {
        AddHotspot(Room2ViewSurface.Overview, "ComputerArea", 45f, 475f, 455f, 320f, "컴퓨터 주변을 자세히 본다", () => Navigate(Room2ViewSurface.ComputerArea));
        AddHotspot(Room2ViewSurface.Overview, "SinkArea", 900f, 500f, 450f, 330f, "싱크대와 확대기를 본다", () => Navigate(Room2ViewSurface.SinkArea));
        AddHotspot(Room2ViewSurface.Overview, "DoorArea", 575f, 300f, 275f, 500f, "철문 쪽으로 간다", () => Navigate(Room2ViewSurface.DoorCloseup));
        AddHotspot(Room2ViewSurface.Overview, "FloorHook", 760f, 925f, 320f, 115f, "바닥의 금속 고리를 확인한다", () => BeginCollection(Room2FieldChoice.Hook), () => !controller.Rules.HasHook);

        AddHotspot(Room2ViewSurface.ComputerArea, "ComputerCloseup", 150f, 145f, 355f, 245f, "컴퓨터 화면을 가까이 본다", () => Navigate(Room2ViewSurface.ComputerCloseup));
        AddHotspot(Room2ViewSurface.ComputerArea, "Drawer", 730f, 455f, 365f, 330f, "서랍을 열어 본다", () => { controller.ToggleDrawer(); Refresh(); });
        AddHotspot(Room2ViewSurface.ComputerArea, "DrawerRightPhoto", 805f, 570f, 150f, 120f, "열린 서랍 안의 사진 조각", () => BeginCollection(Room2FieldChoice.RightOldPhotoPiece), () => controller.IsDrawerOpen && !controller.Rules.HasRightOldPhotoPiece);

        AddHotspot(Room2ViewSurface.ComputerCloseup, "ComputerUsbTarget", 215f, 600f, 365f, 170f, "USB를 이곳에 끌어 놓으면 컴퓨터의 메모를 열 수 있다", () => ShowMessage("인벤토리의 USB를 이곳으로 끌어 놓자."), () => !controller.Rules.IsMemoAvailable);
        AddHotspot(Room2ViewSurface.ComputerCloseup, "ComputerMemo", 220f, 110f, 760f, 430f, "화면의 메모를 읽는다", ShowComputerMemo, () => controller.Rules.IsMemoAvailable);

        AddHotspot(Room2ViewSurface.SinkArea, "SinkCloseup", 155f, 545f, 500f, 300f, "물이 찬 싱크대를 자세히 본다", () => Navigate(Room2ViewSurface.SinkCloseup));
        AddHotspot(Room2ViewSurface.SinkArea, "EnlargerCloseup", 875f, 210f, 410f, 610f, "확대기를 자세히 본다", () => Navigate(Room2ViewSurface.EnlargerCloseup));

        AddHotspot(Room2ViewSurface.SinkCloseup, "SinkDrainTarget", 415f, 615f, 340f, 250f, "마개를 당길 도구가 필요하다", () => ShowMessage("손으로는 마개를 빼기 어렵다. 고리 같은 도구가 필요하다."), () => !controller.Rules.IsSinkDrained);
        AddHotspot(Room2ViewSurface.SinkCloseup, "SinkPhotos", 350f, 690f, 330f, 150f, "물이 빠진 뒤 드러난 사진을 확인한다", () => BeginCollection(Room2FieldChoice.SinkPhotos), () => controller.Rules.IsSinkDrained && !controller.Rules.AreSinkPhotosCollected);

        AddHotspot(Room2ViewSurface.EnlargerCloseup, "EnlargerObjectChoice", 905f, 355f, 380f, 245f, "확대기를 확인하거나 사용한다", () => BeginCollection(Room2FieldChoice.EnlargerObject));
        AddHotspot(Room2ViewSurface.EnlargerCloseup, "EnlargerPhotoTarget", 905f, 635f, 380f, 250f, "젖은 사진을 이곳에 끌어 놓으면 확대할 수 있다", () => BeginCollection(Room2FieldChoice.EnlargerObject));
        AddHotspot(Room2ViewSurface.EnlargerReveal, "EnlargerWorkspacePhotoTarget", 380f, 295f, 650f, 465f, "다른 젖은 사진을 이 바닥에 끌어 놓아 바꿔 본다", () => ShowMessage(string.IsNullOrEmpty(ActiveMappingLabel) ? "사진을 올릴 빈 바닥이다." : ActiveMappingLabel));

        AddHotspot(Room2ViewSurface.DoorCloseup, "DoorKeypad", 770f, 350f, 170f, 250f, "문 옆 키패드를 누른다", () => Navigate(Room2ViewSurface.Keypad));
        AddHotspot(Room2ViewSurface.DoorCloseup, "DoorExit", 430f, 110f, 330f, 760f, "잠금이 풀리면 문을 연다", ShowDoorExitStatus);
    }

    private void AddHotspot(Room2ViewSurface surface, string id, float x, float y, float width, float height, string hint, Action action, Func<bool> enabled = null)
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
        contextualSurface.RegisterHotspot(new ContextualImageHotspot<Room2ViewSurface, RectTransform>(
            surface, id, rect, enabled, action, hotspot));
        EventTrigger trigger = go.GetComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { if (IsHotspotActive(hotspot)) { image.color = new Color(.95f, .72f, .25f, .16f); hintText.text = hint; } });
        trigger.triggers.Add(enter);
        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => { image.color = Color.clear; if (CurrentSurface == surface) hintText.text = GetDefaultHint(surface); });
        trigger.triggers.Add(exit);
        hotspots.Add(hotspot);
    }

    private void ShowDoorExitStatus()
    {
        if (!controller.Rules.IsExitUnlocked)
        {
            ShowMessage("문은 아직 잠겨 있다.");
            return;
        }

        Room2OnwardResult eligibility = controller.CheckOnwardEligibility();
        if (eligibility == Room2OnwardResult.MissingLeftPiece)
            ShowMessage("문은 열렸지만 ROOM1의 왼쪽 사진 조각이 필요하다.");
        else if (eligibility == Room2OnwardResult.MissingRightPiece)
            ShowMessage("문은 열렸지만 서랍의 오른쪽 사진 조각을 챙겨야 한다.");
        else
            ShowMessage("ROOM2 완료. 두 사진 조각을 가지고 ROOM3로 진행할 준비가 되었다.");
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

    private void RefreshPatches()
    {
        RefreshHookObjectLayer();
        drawerOpenPatch.SetActive(CurrentSurface == Room2ViewSurface.ComputerArea && controller.IsDrawerOpen);
        rightPhotoPatch.SetActive(CurrentSurface == Room2ViewSurface.ComputerArea && controller.IsDrawerOpen && !controller.Rules.HasRightOldPhotoPiece);
        computerMemoPatch.SetActive(CurrentSurface == Room2ViewSurface.ComputerCloseup && controller.Rules.IsMemoAvailable);
        drainedSinkPatch.SetActive(CurrentSurface == Room2ViewSurface.SinkCloseup && controller.Rules.IsSinkDrained);
        sinkPhotosPatch.SetActive(CurrentSurface == Room2ViewSurface.SinkCloseup && controller.Rules.IsSinkDrained && !controller.Rules.AreSinkPhotosCollected);
        keypadUnlockedPatch.SetActive(CurrentSurface == Room2ViewSurface.DoorCloseup && controller.Rules.IsExitUnlocked);
        revealedMappingPatch.SetActive(CurrentSurface == Room2ViewSurface.EnlargerReveal && !string.IsNullOrEmpty(ActiveMappingLabel));
    }

    private void RefreshHookObjectLayer()
    {
        if (hookObjectLayer == null)
            return;

        bool visible = CurrentSurface == Room2ViewSurface.Overview && !controller.Rules.HasHook;
        hookObjectLayer.SetActive(visible);
        Image layer = hookObjectLayer.GetComponent<Image>();
        Sprite hookSprite = library != null ? library.oldMetalHook : null;
        layer.sprite = hookSprite;
        layer.color = hookSprite != null ? Color.white : new Color(.09f, .075f, .055f, .88f);
        if (hookPlaceholderLabel != null)
            hookPlaceholderLabel.gameObject.SetActive(hookSprite == null);
    }

    private void RefreshActiveMapping()
    {
        if (controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo) &&
            controller.Rules.TryGetPhotoReveal(photo, out Room2PhotoReveal reveal))
            ActiveMappingLabel = reveal.HiddenMark + "=" + reveal.VisibleNumber;
        else
            ActiveMappingLabel = string.Empty;
        if (revealedMappingLabel != null)
            revealedMappingLabel.text = ActiveMappingLabel;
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
        foreach (Hotspot hotspot in hotspots)
            hotspot.highlight.color = IsCompatibleActiveDragTarget(itemType, hotspot)
                ? new Color(.98f, .82f, .18f, .58f)
                : Color.clear;
    }

    private bool IsCompatibleActiveDragTarget(InventoryItemType itemType, Hotspot hotspot)
    {
        if (!IsItemUseTargetActive(hotspot))
            return false;

        if (hotspot.id == "ComputerUsbTarget")
            return itemType == InventoryItemType.USB;
        if (hotspot.id == "SinkDrainTarget")
            return itemType == InventoryItemType.OldMetalHook && !controller.Rules.IsSinkDrained;
        if (hotspot.id == "EnlargerPhotoTarget" || hotspot.id == "EnlargerWorkspacePhotoTarget")
            return TryGetPhotoFromItem(itemType, out _);
        return false;
    }

    private bool TryGetActiveItemUseTarget(Vector2 screenPosition, out Room2ItemUseTarget target)
    {
        foreach (Hotspot hotspot in hotspots)
        {
            // Inventory drags intentionally remain pointer-blocked through release so the
            // same gesture cannot click a room hotspot. The trusted release adapter still
            // needs to resolve the contextual drop target on that release frame.
            if (!IsItemUseTargetActive(hotspot) ||
                !RectTransformUtility.RectangleContainsScreenPoint(hotspot.rect, screenPosition, canvas.worldCamera))
                continue;

            if (hotspot.id == "ComputerUsbTarget")
            {
                target = Room2ItemUseTarget.Computer;
                return true;
            }
            if (hotspot.id == "SinkDrainTarget")
            {
                target = Room2ItemUseTarget.Sink;
                return true;
            }
            if (hotspot.id == "EnlargerPhotoTarget" || hotspot.id == "EnlargerWorkspacePhotoTarget")
            {
                target = Room2ItemUseTarget.Enlarger;
                return true;
            }
        }

        target = default(Room2ItemUseTarget);
        return false;
    }

    private bool IsItemUseTargetActive(Hotspot hotspot)
    {
        return hotspot.surface == CurrentSurface && !IsFieldModalOpen &&
            (hotspot.enabled == null || hotspot.enabled());
    }

    private void ShowItemUseResult(Room2ItemUseTarget target, ItemUseResult result)
    {
        if (result == ItemUseResult.WrongItem)
        {
            ShowMessage("그 물건으로는 맞지 않는다.");
            return;
        }
        if (result == ItemUseResult.MissingPrerequisite)
        {
            ShowMessage("아직 그 물건을 가지고 있지 않다.");
            return;
        }

        switch (target)
        {
            case Room2ItemUseTarget.Computer:
                ShowMessage(result == ItemUseResult.AlreadyComplete ? "화면의 메모를 다시 열 수 있다." : "컴퓨터 화면에 메모가 열렸다.");
                break;
            case Room2ItemUseTarget.Sink:
                ShowMessage(result == ItemUseResult.AlreadyComplete ? "싱크대 물은 이미 빠져 있다." : "갈고리로 마개를 당기자 물이 빠졌다.");
                break;
            case Room2ItemUseTarget.Enlarger:
                ShowMessage(!string.IsNullOrEmpty(ActiveMappingLabel) ? ActiveMappingLabel : "사진의 숫자 대응이 드러났다.");
                break;
        }
    }

    private static bool TryGetPhotoFromItem(InventoryItemType itemType, out Room2SinkPhoto photo)
    {
        switch (itemType)
        {
            case InventoryItemType.SinkPhoto1:
                photo = Room2SinkPhoto.Photo1;
                return true;
            case InventoryItemType.SinkPhoto2:
                photo = Room2SinkPhoto.Photo2;
                return true;
            case InventoryItemType.SinkPhoto3:
                photo = Room2SinkPhoto.Photo3;
                return true;
            case InventoryItemType.SinkPhoto4:
                photo = Room2SinkPhoto.Photo4;
                return true;
            default:
                photo = default(Room2SinkPhoto);
                return false;
        }
    }

    private void ShowComputerMemo()
    {
        ShowMessage("① X가 죽었을 때 Y와 W 중 정확히 한 명만 살아 있었다. ② X와 Z는 연달아 죽지 않았다. ③ Y와 Z는 연달아 죽지 않았다. ④ W가 죽었을 때 X와 Y는 모두 살아 있었다.");
    }

    private void ConfigureChoice(Room2FieldChoice choice)
    {
        switch (choice)
        {
            case Room2FieldChoice.Hook:
                choiceTitle.text = "낡은 금속 고리";
                choiceDescription.text = "바닥에 떨어져 있다.";
                break;
            case Room2FieldChoice.RightOldPhotoPiece:
                choiceTitle.text = "흐릿한 사진 조각";
                choiceDescription.text = "열린 서랍 안에 있다.";
                break;
            case Room2FieldChoice.SinkPhotos:
                choiceTitle.text = "젖은 사진 네 장";
                choiceDescription.text = "물이 빠진 싱크대 안에 남았다.";
                break;
            case Room2FieldChoice.EnlargerObject:
                choiceTitle.text = "사진 확대기";
                choiceDescription.text = "확대기 아래 바닥을 비춰 볼 수 있다.";
                break;
            default:
                choiceTitle.text = string.Empty;
                choiceDescription.text = string.Empty;
                break;
        }
        inspectButtonLabel.text = "확인한다";
        acquireButtonLabel.text = choice == Room2FieldChoice.EnlargerObject ? "사용한다" : "획득한다";
    }

    private void CloseFieldModal()
    {
        pendingChoice = Room2FieldChoice.None;
        if (modalBlocker != null)
            modalBlocker.SetActive(false);
        if (choicePanel != null)
            choicePanel.SetActive(false);
    }

    private void ShowResult(Room2ActionResult result)
    {
        ShowMessage(result == Room2ActionResult.Success ? "확인했다." :
            result == Room2ActionResult.AlreadyComplete ? "이미 처리했다." :
            result == Room2ActionResult.MissingPrerequisite ? "아직 필요한 조건이 갖춰지지 않았다." :
            "맞지 않는다.");
    }

    private void ShowMessage(string value)
    {
        if (message != null)
            message.text = value ?? string.Empty;
    }

    private void AppendKeypad(string value)
    {
        if (keypadInput != null && keypadInput.text.Length < 4)
            keypadInput.text += value;
    }

    private void ClearKeypad()
    {
        if (keypadInput != null)
            keypadInput.text = string.Empty;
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

    private Sprite GetBackground(Room2ViewSurface surface)
    {
        if (library == null)
            return null;
        switch (surface)
        {
            case Room2ViewSurface.Overview:
                return library.overviewHookCollected;
            case Room2ViewSurface.ComputerArea:
                return library.computerAreaDrawerClosed;
            case Room2ViewSurface.ComputerCloseup:
                return library.computerCloseup;
            case Room2ViewSurface.SinkArea:
                return library.sinkEnlargerArea;
            case Room2ViewSurface.SinkCloseup:
                return library.sinkCloseupPlugged;
            case Room2ViewSurface.EnlargerCloseup:
                return library.sinkEnlargerAreaCloseup;
            case Room2ViewSurface.EnlargerReveal:
                if (controller != null && controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo))
                    return library.EnlargerResultFor(photo) != null ? library.EnlargerResultFor(photo) : library.EnlargedEmptyFloorBase;
                return library.EnlargedEmptyFloorBase;
            case Room2ViewSurface.DoorCloseup:
                return library.doorCloseup;
            case Room2ViewSurface.Keypad:
                return library.keypadCloseup;
            default:
                return null;
        }
    }

    private static string GetTitle(Room2ViewSurface surface)
    {
        switch (surface)
        {
            case Room2ViewSurface.Overview: return "2번 방 · 암실";
            case Room2ViewSurface.ComputerArea: return "컴퓨터 책상";
            case Room2ViewSurface.ComputerCloseup: return "컴퓨터";
            case Room2ViewSurface.SinkArea: return "싱크대와 확대기";
            case Room2ViewSurface.SinkCloseup: return "싱크대";
            case Room2ViewSurface.EnlargerCloseup: return "확대기";
            case Room2ViewSurface.EnlargerReveal: return "확대된 사진";
            case Room2ViewSurface.DoorCloseup: return "철문";
            case Room2ViewSurface.Keypad: return "키패드";
            default: return string.Empty;
        }
    }

    private static string GetDefaultHint(Room2ViewSurface surface)
    {
        switch (surface)
        {
            case Room2ViewSurface.Overview: return "방 안 물체를 눌러 가까이 살펴보자.";
            case Room2ViewSurface.ComputerArea: return "컴퓨터 화면과 서랍을 살펴보자.";
            case Room2ViewSurface.ComputerCloseup: return "컴퓨터에 연결할 물건이나 화면을 확인하자.";
            case Room2ViewSurface.SinkArea: return "싱크대와 확대기 중 살펴볼 곳을 누르자.";
            case Room2ViewSurface.SinkCloseup: return "마개와 물 아래를 확인하자.";
            case Room2ViewSurface.EnlargerCloseup: return "사진을 올릴 자리를 확인하자.";
            case Room2ViewSurface.EnlargerReveal: return "확대된 결과를 확인하자.";
            case Room2ViewSurface.DoorCloseup: return "문과 키패드를 살펴보자.";
            case Room2ViewSurface.Keypad: return "네 자리 숫자를 누르고 입력한다.";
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

    private static void SetAnchored(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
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
