using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Room1PrototypeUI : MonoBehaviour, IRoom1View
{
    private sealed class Hotspot
    {
        public RectTransform rect;
        public Action action;
        public bool doubleClick;
        public float lastClickTime = -10f;
    }

    private readonly List<Hotspot> hotspots = new List<Hotspot>();

    private Room1GameController controller;
    private InventoryManager inventory;
    private Canvas roomCanvas;
    private Font uiFont;
    private Text messageText;
    private Coroutine messageRoutine;
    private GameObject activeModal;
    private GameObject newspaperModal;
    private GameObject phoneModal;
    private GameObject phoneLockContent;
    private GameObject phoneHomeContent;
    private GameObject clearModal;
    private GameObject tornNewspaperObject;
    private GameObject tornPieceObject;
    private GameObject phoneObject;
    private Image drawerImage;
    private Text drawerText;
    private Image doorImage;
    private Text doorText;
    private Text passwordText;
    private string enteredPassword = string.Empty;
    private bool initialized;

    private static readonly Color BackgroundColor = new Color(0.045f, 0.05f, 0.055f, 1f);
    private static readonly Color PanelColor = new Color(0.095f, 0.1f, 0.11f, 0.98f);
    private static readonly Color AccentColor = new Color(0.72f, 0.12f, 0.1f, 1f);
    private static readonly Color PaperColor = new Color(0.78f, 0.72f, 0.58f, 1f);
    private static readonly Color TextColor = new Color(0.93f, 0.91f, 0.86f, 1f);

    public void Initialize(
        Room1GameController roomController,
        InventoryManager inventoryManager,
        Sprite tornNewspaperSprite,
        Sprite tornPieceSprite)
    {
        controller = roomController;
        inventory = inventoryManager;
        uiFont = CreateRuntimeFont();

        CreateRoomCanvas();
        CreateRoomBackground();
        CreateRoomObjects(tornNewspaperSprite, tornPieceSprite);
        CreateMessageBar();
        CreateNewspaperModal();
        CreatePhoneModal();
        CreateClearModal();

        initialized = true;
        ShowMessage("낯선 밀실에서 눈을 떴다. 물건은 더블클릭해 챙길 수 있다.");
    }

    private void Update()
    {
        if (!initialized || Pointer.current == null || !Pointer.current.press.wasPressedThisFrame)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();

        if (inventory != null && (inventory.ConsumedPointerDownThisFrame ||
            inventory.IsPointerOverInventory(pointerPosition)))
            return;

        for (int i = hotspots.Count - 1; i >= 0; i--)
        {
            Hotspot hotspot = hotspots[i];

            if (hotspot.rect == null || !hotspot.rect.gameObject.activeInHierarchy)
                continue;

            if (activeModal != null && activeModal.activeSelf &&
                !hotspot.rect.transform.IsChildOf(activeModal.transform))
                continue;

            if (!RectTransformUtility.RectangleContainsScreenPoint(hotspot.rect, pointerPosition, roomCanvas.worldCamera))
                continue;

            if (!hotspot.doubleClick)
            {
                hotspot.action?.Invoke();
                return;
            }

            float currentTime = Time.unscaledTime;
            if (currentTime - hotspot.lastClickTime <= 0.4f)
            {
                hotspot.lastClickTime = -10f;
                hotspot.action?.Invoke();
            }
            else
            {
                hotspot.lastClickTime = currentTime;
                ShowMessage("한 번 더 빠르게 누르면 인벤토리에 넣는다.");
            }

            return;
        }
    }

    public void HideCollectible(InventoryItemType type)
    {
        if (type == InventoryItemType.TornNewspaper && tornNewspaperObject != null)
            tornNewspaperObject.SetActive(false);

        if (type == InventoryItemType.TornPiece && tornPieceObject != null)
            tornPieceObject.SetActive(false);
    }

    public void SetDrawerOpened(bool opened)
    {
        drawerImage.color = opened
            ? new Color(0.25f, 0.17f, 0.12f, 1f)
            : new Color(0.16f, 0.1f, 0.07f, 1f);
        drawerText.text = opened ? "열린 서랍" : "잠긴 서랍";
        phoneObject.SetActive(opened);
    }

    public void SetDoorUnlocked(bool unlocked)
    {
        doorImage.color = unlocked
            ? new Color(0.18f, 0.36f, 0.24f, 1f)
            : new Color(0.11f, 0.12f, 0.13f, 1f);
        doorText.text = unlocked ? "열린 문\n→" : "잠긴 문\n🔒";
    }

    public void ShowMessage(string message)
    {
        if (messageText == null)
            return;

        messageText.text = message;
        messageText.transform.parent.gameObject.SetActive(true);

        if (messageRoutine != null)
            StopCoroutine(messageRoutine);

        messageRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    public void ShowNewspaper()
    {
        OpenModal(newspaperModal);
    }

    public void ShowPhone(bool alreadyUnlocked)
    {
        enteredPassword = string.Empty;
        RefreshPasswordText();
        phoneLockContent.SetActive(!alreadyUnlocked);
        phoneHomeContent.SetActive(alreadyUnlocked);
        OpenModal(phoneModal);
    }

    public void ShowPhoneHome()
    {
        phoneLockContent.SetActive(false);
        phoneHomeContent.SetActive(true);
    }

    public void ShowRoomClear()
    {
        OpenModal(clearModal);
    }

    private void CreateRoomCanvas()
    {
        GameObject canvasObject = new GameObject("Room1Canvas");
        canvasObject.transform.SetParent(transform, false);

        roomCanvas = canvasObject.AddComponent<Canvas>();
        roomCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        roomCanvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void CreateRoomBackground()
    {
        RectTransform canvasRect = roomCanvas.GetComponent<RectTransform>();

        CreatePanel(canvasRect, "Background", Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f), BackgroundColor);

        Text title = CreateText(canvasRect, "RoomTitle", "1번 방 · 낯선 밀실", 44, TextAnchor.MiddleCenter, TextColor);
        SetRect(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -78f), new Vector2(900f, 80f));

        Text subtitle = CreateText(canvasRect, "RoomSubtitle", "연쇄살인범의 범행 현장처럼 보이는 밀실", 23,
            TextAnchor.MiddleCenter, new Color(0.62f, 0.6f, 0.57f, 1f));
        SetRect(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -135f), new Vector2(900f, 48f));

        Image wallLine = CreatePanel(canvasRect, "WallLine", new Vector2(0.5f, 0.54f),
            new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.5f), new Color(0.12f, 0.12f, 0.125f, 1f));
        wallLine.rectTransform.sizeDelta = new Vector2(1080f, 8f);
    }

    private void CreateRoomObjects(Sprite tornNewspaperSprite, Sprite tornPieceSprite)
    {
        RectTransform canvasRect = roomCanvas.GetComponent<RectTransform>();

        Image door = CreatePanel(canvasRect, "ExitDoor", new Vector2(0.84f, 0.63f),
            new Vector2(0.84f, 0.63f), new Vector2(0.5f, 0.5f), new Color(0.11f, 0.12f, 0.13f, 1f));
        door.rectTransform.sizeDelta = new Vector2(230f, 620f);
        doorImage = door;
        doorText = CreateText(door.rectTransform, "DoorLabel", "잠긴 문\n🔒", 34, TextAnchor.MiddleCenter, TextColor);
        Stretch(doorText.rectTransform, 12f);
        AddHotspot(door.rectTransform, controller.TryExitRoom);

        Image plastic = CreatePanel(canvasRect, "PlasticSheet", new Vector2(0.2f, 0.28f),
            new Vector2(0.2f, 0.28f), new Vector2(0.5f, 0.5f), new Color(0.7f, 0.72f, 0.7f, 0.18f));
        plastic.rectTransform.sizeDelta = new Vector2(320f, 670f);
        plastic.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);

        Image corpse = CreatePanel(canvasRect, "Corpse", new Vector2(0.2f, 0.29f),
            new Vector2(0.2f, 0.29f), new Vector2(0.5f, 0.5f), new Color(0.11f, 0.1f, 0.1f, 1f));
        corpse.rectTransform.sizeDelta = new Vector2(155f, 520f);
        corpse.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -14f);
        Text corpseText = CreateText(corpse.rectTransform, "CorpseLabel", "시신", 31, TextAnchor.MiddleCenter,
            new Color(0.65f, 0.58f, 0.55f, 1f));
        Stretch(corpseText.rectTransform, 8f);
        AddHotspot(corpse.rectTransform, controller.InspectCorpse);

        Image desk = CreatePanel(canvasRect, "Desk", new Vector2(0.53f, 0.36f),
            new Vector2(0.53f, 0.36f), new Vector2(0.5f, 0.5f), new Color(0.12f, 0.075f, 0.05f, 1f));
        desk.rectTransform.sizeDelta = new Vector2(500f, 410f);
        Text deskText = CreateText(desk.rectTransform, "DeskLabel", "낡은 책상", 28, TextAnchor.UpperCenter,
            new Color(0.66f, 0.55f, 0.44f, 1f));
        Stretch(deskText.rectTransform, 16f);
        AddHotspot(desk.rectTransform, controller.InspectDesk);

        drawerImage = CreatePanel(desk.rectTransform, "LockedDrawer", new Vector2(0.5f, 0.7f),
            new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.5f), new Color(0.16f, 0.1f, 0.07f, 1f));
        drawerImage.rectTransform.sizeDelta = new Vector2(420f, 108f);
        drawerText = CreateText(drawerImage.rectTransform, "DrawerLabel", "잠긴 서랍", 26, TextAnchor.MiddleCenter, TextColor);
        Stretch(drawerText.rectTransform, 8f);
        AddHotspot(drawerImage.rectTransform, controller.OpenDrawer);

        phoneObject = CreateLabeledObject(desk.rectTransform, "Phone", "휴대전화", new Vector2(0.5f, 0.34f),
            new Vector2(100f, 155f), new Color(0.04f, 0.045f, 0.05f, 1f), 21);
        AddHotspot(phoneObject.GetComponent<RectTransform>(), controller.OpenPhone);
        phoneObject.SetActive(false);

        GameObject tools = CreateLabeledObject(canvasRect, "MurderTools", "범행 도구", new Vector2(0.68f, 0.13f),
            new Vector2(250f, 100f), new Color(0.2f, 0.06f, 0.055f, 1f), 25);
        AddHotspot(tools.GetComponent<RectTransform>(), controller.InspectTools);

        tornNewspaperObject = CreateCollectible(canvasRect, "TornNewspaperItem", "찢어진\n신문",
            new Vector2(0.42f, 0.12f), new Vector2(180f, 135f), tornNewspaperSprite,
            InventoryItemType.TornNewspaper);

        tornPieceObject = CreateCollectible(canvasRect, "TornPieceItem", "신문\n조각",
            new Vector2(0.55f, 0.08f), new Vector2(105f, 90f), tornPieceSprite,
            InventoryItemType.TornPiece);

        Text itemHint = CreateText(canvasRect, "ItemHint", "바닥과 책상 아래를 잘 살펴보자", 21,
            TextAnchor.MiddleCenter, new Color(0.48f, 0.47f, 0.45f, 1f));
        SetRect(itemHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 35f), new Vector2(700f, 45f));
    }

    private GameObject CreateCollectible(
        RectTransform parent,
        string objectName,
        string fallbackLabel,
        Vector2 anchor,
        Vector2 size,
        Sprite sprite,
        InventoryItemType itemType)
    {
        GameObject itemObject = new GameObject(objectName);
        itemObject.transform.SetParent(parent, false);

        RectTransform rect = itemObject.AddComponent<RectTransform>();
        SetRect(rect, anchor, anchor, Vector2.zero, size);
        rect.localRotation = Quaternion.Euler(0f, 0f, itemType == InventoryItemType.TornPiece ? 16f : -9f);

        Image image = itemObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.color = sprite == null ? PaperColor : Color.white;
        image.raycastTarget = false;

        if (sprite == null)
        {
            Text label = CreateText(rect, "FallbackLabel", fallbackLabel, 22, TextAnchor.MiddleCenter,
                new Color(0.19f, 0.16f, 0.12f, 1f));
            Stretch(label.rectTransform, 6f);
        }

        AddHotspot(rect, () => controller.CollectNewspaperItem(itemType, sprite), true);
        return itemObject;
    }

    private void CreateMessageBar()
    {
        RectTransform canvasRect = roomCanvas.GetComponent<RectTransform>();
        Image bar = CreatePanel(canvasRect, "MessageBar", new Vector2(0.5f, 0.91f),
            new Vector2(0.5f, 0.91f), new Vector2(0.5f, 0.5f), new Color(0.02f, 0.02f, 0.025f, 0.94f));
        bar.rectTransform.sizeDelta = new Vector2(930f, 145f);

        messageText = CreateText(bar.rectTransform, "Message", string.Empty, 27, TextAnchor.MiddleCenter, TextColor);
        Stretch(messageText.rectTransform, 25f);
    }

    private void CreateNewspaperModal()
    {
        RectTransform canvasRect = roomCanvas.GetComponent<RectTransform>();
        newspaperModal = CreateModalBase(canvasRect, "NewspaperModal");

        RectTransform paper = CreatePanel(newspaperModal.GetComponent<RectTransform>(), "Paper",
            new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.5f),
            new Color(0.78f, 0.73f, 0.62f, 1f)).rectTransform;
        paper.sizeDelta = new Vector2(850f, 1120f);

        Text headline = CreateText(paper, "Headline", "한 달 사이 같은 고교 출신 4명 실종", 44,
            TextAnchor.MiddleCenter, new Color(0.13f, 0.115f, 0.09f, 1f));
        SetRect(headline.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -125f), new Vector2(730f, 160f));

        Text body = CreateText(paper, "Article",
            "최근 한 달 동안 같은 고등학교를 졸업한 네 사람이 잇따라 실종됐다.\n\n" +
            "마지막 실종자 김○○ 씨는 사흘 전 연락이 끊겼다. 경찰은 앞선 사건들과의 연관성을 조사 중이다.\n\n" +
            "바닥의 시신은 기사 속 마지막 실종자와 닮아 보인다.\n\n" +
            "<b>기억해야 할 단서: 사라진 사람은 총 4명.</b>",
            31, TextAnchor.UpperLeft, new Color(0.16f, 0.14f, 0.11f, 1f));
        SetRect(body.rectTransform, new Vector2(0.5f, 0.49f), new Vector2(0.5f, 0.49f),
            new Vector2(0f, 0f), new Vector2(710f, 690f));
        body.supportRichText = true;

        CreateModalButton(paper, "CloseNewspaper", "신문 접기", new Vector2(0.5f, 0.08f),
            new Vector2(280f, 82f), CloseModal);

        newspaperModal.SetActive(false);
    }

    private void CreatePhoneModal()
    {
        RectTransform canvasRect = roomCanvas.GetComponent<RectTransform>();
        phoneModal = CreateModalBase(canvasRect, "PhoneModal");

        RectTransform phoneFrame = CreatePanel(phoneModal.GetComponent<RectTransform>(), "PhoneFrame",
            new Vector2(0.5f, 0.51f), new Vector2(0.5f, 0.51f), new Vector2(0.5f, 0.5f),
            new Color(0.025f, 0.028f, 0.032f, 1f)).rectTransform;
        phoneFrame.sizeDelta = new Vector2(720f, 1390f);

        CreateModalButton(phoneFrame, "ClosePhone", "×", new Vector2(0.9f, 0.94f),
            new Vector2(82f, 82f), CloseModal, new Color(0.18f, 0.18f, 0.2f, 1f), 40);

        phoneLockContent = new GameObject("PhoneLockContent");
        phoneLockContent.transform.SetParent(phoneFrame, false);
        RectTransform lockRect = phoneLockContent.AddComponent<RectTransform>();
        Stretch(lockRect, 0f);

        Text lockTitle = CreateText(lockRect, "LockTitle", "휴대전화 잠금", 42, TextAnchor.MiddleCenter, TextColor);
        SetRect(lockTitle.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f),
            Vector2.zero, new Vector2(560f, 80f));

        Text hint = CreateText(lockRect, "PasswordHint", "힌트: 사라진 사람의 수", 29,
            TextAnchor.MiddleCenter, new Color(0.72f, 0.68f, 0.58f, 1f));
        SetRect(hint.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f),
            Vector2.zero, new Vector2(580f, 70f));

        passwordText = CreateText(lockRect, "PasswordDisplay", "_ _ _ _", 54,
            TextAnchor.MiddleCenter, Color.white);
        SetRect(passwordText.rectTransform, new Vector2(0.5f, 0.69f), new Vector2(0.5f, 0.69f),
            Vector2.zero, new Vector2(560f, 100f));

        int[,] keys =
        {
            { 1, 2, 3 },
            { 4, 5, 6 },
            { 7, 8, 9 }
        };

        for (int row = 0; row < 3; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                int number = keys[row, column];
                Vector2 anchor = new Vector2(0.29f + column * 0.21f, 0.55f - row * 0.12f);
                CreateModalButton(lockRect, $"Key{number}", number.ToString(), anchor,
                    new Vector2(125f, 125f), () => AddPasswordDigit(number),
                    new Color(0.13f, 0.14f, 0.16f, 1f), 36);
            }
        }

        CreateModalButton(lockRect, "DeleteKey", "지움", new Vector2(0.29f, 0.19f),
            new Vector2(125f, 125f), DeletePasswordDigit, new Color(0.2f, 0.11f, 0.1f, 1f), 26);
        CreateModalButton(lockRect, "Key0", "0", new Vector2(0.5f, 0.19f),
            new Vector2(125f, 125f), () => AddPasswordDigit(0), new Color(0.13f, 0.14f, 0.16f, 1f), 36);
        CreateModalButton(lockRect, "SubmitKey", "확인", new Vector2(0.71f, 0.19f),
            new Vector2(125f, 125f), SubmitPassword, AccentColor, 26);

        phoneHomeContent = new GameObject("PhoneHomeContent");
        phoneHomeContent.transform.SetParent(phoneFrame, false);
        RectTransform homeRect = phoneHomeContent.AddComponent<RectTransform>();
        Stretch(homeRect, 0f);

        Text homeTitle = CreateText(homeRect, "GalleryTitle", "사진 정보", 42, TextAnchor.MiddleCenter, TextColor);
        SetRect(homeTitle.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f),
            Vector2.zero, new Vector2(560f, 80f));

        RectTransform photo = CreatePanel(homeRect, "HousePhoto", new Vector2(0.5f, 0.61f),
            new Vector2(0.5f, 0.61f), new Vector2(0.5f, 0.5f), new Color(0.1f, 0.105f, 0.11f, 1f)).rectTransform;
        photo.sizeDelta = new Vector2(550f, 470f);
        Text photoLabel = CreateText(photo, "PhotoLabel", "낡은 저택의 사진\n\n창문과 출입문이\n지금 있는 장소와 똑같다.", 31,
            TextAnchor.MiddleCenter, new Color(0.72f, 0.72f, 0.7f, 1f));
        Stretch(photoLabel.rectTransform, 30f);

        Text location = CreateText(homeRect, "LocationMetadata", "촬영 위치: 현재 위치", 34,
            TextAnchor.MiddleCenter, new Color(0.88f, 0.58f, 0.23f, 1f));
        SetRect(location.rectTransform, new Vector2(0.5f, 0.39f), new Vector2(0.5f, 0.39f),
            Vector2.zero, new Vector2(600f, 80f));

        Text deduction = CreateText(homeRect, "Deduction",
            "이곳이 범행 장소였던 걸까?\n휴대전화에 출입문 제어 앱이 설치되어 있다.", 28,
            TextAnchor.MiddleCenter, TextColor);
        SetRect(deduction.rectTransform, new Vector2(0.5f, 0.28f), new Vector2(0.5f, 0.28f),
            Vector2.zero, new Vector2(600f, 140f));

        CreateModalButton(homeRect, "DoorAppButton", "문 열기 앱 실행", new Vector2(0.5f, 0.13f),
            new Vector2(440f, 105f), controller.UnlockDoorFromPhone, new Color(0.12f, 0.42f, 0.25f, 1f), 31);

        phoneHomeContent.SetActive(false);
        phoneModal.SetActive(false);
    }

    private void CreateClearModal()
    {
        RectTransform canvasRect = roomCanvas.GetComponent<RectTransform>();
        clearModal = CreateModalBase(canvasRect, "RoomClearModal", new Color(0.01f, 0.012f, 0.015f, 0.98f));

        Text title = CreateText(clearModal.GetComponent<RectTransform>(), "ClearTitle", "1번 방 탈출 성공", 58,
            TextAnchor.MiddleCenter, new Color(0.88f, 0.72f, 0.25f, 1f));
        SetRect(title.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f),
            Vector2.zero, new Vector2(850f, 130f));

        Text body = CreateText(clearModal.GetComponent<RectTransform>(), "ClearBody",
            "필요한 단서를 모두 챙기고 출입문을 열었다.\n문 너머의 암실로 이동할 수 있다.",
            33, TextAnchor.MiddleCenter, TextColor);
        SetRect(body.rectTransform, new Vector2(0.5f, 0.46f), new Vector2(0.5f, 0.46f),
            Vector2.zero, new Vector2(820f, 220f));

        CreateModalButton(clearModal.GetComponent<RectTransform>(), "ContinueToRoom2", "2번 방으로",
            new Vector2(0.5f, 0.28f), new Vector2(360f, 90f), controller.ContinueToRoom2);

        clearModal.SetActive(false);
    }

    private GameObject CreateModalBase(RectTransform parent, string objectName, Color? color = null)
    {
        Image overlay = CreatePanel(parent, objectName, Vector2.zero, Vector2.one,
            new Vector2(0.5f, 0.5f),
            color ?? new Color(0f, 0f, 0f, 0.82f));
        return overlay.gameObject;
    }

    private void CreateModalButton(
        RectTransform parent,
        string objectName,
        string label,
        Vector2 anchor,
        Vector2 size,
        Action action,
        Color? color = null,
        int fontSize = 28)
    {
        Image button = CreatePanel(parent, objectName, anchor, anchor, new Vector2(0.5f, 0.5f),
            color ?? new Color(0.18f, 0.18f, 0.2f, 1f));
        button.rectTransform.sizeDelta = size;

        Text text = CreateText(button.rectTransform, "Label", label, fontSize, TextAnchor.MiddleCenter, Color.white);
        Stretch(text.rectTransform, 8f);
        AddHotspot(button.rectTransform, action);
    }

    private GameObject CreateLabeledObject(
        RectTransform parent,
        string objectName,
        string label,
        Vector2 anchor,
        Vector2 size,
        Color color,
        int fontSize)
    {
        Image image = CreatePanel(parent, objectName, anchor, anchor, new Vector2(0.5f, 0.5f), color);
        image.rectTransform.sizeDelta = size;
        Text text = CreateText(image.rectTransform, "Label", label, fontSize, TextAnchor.MiddleCenter, TextColor);
        Stretch(text.rectTransform, 6f);
        return image.gameObject;
    }

    private void AddPasswordDigit(int digit)
    {
        if (enteredPassword.Length >= 4)
            return;

        enteredPassword += digit.ToString();
        RefreshPasswordText();
    }

    private void DeletePasswordDigit()
    {
        if (enteredPassword.Length == 0)
            return;

        enteredPassword = enteredPassword.Substring(0, enteredPassword.Length - 1);
        RefreshPasswordText();
    }

    private void SubmitPassword()
    {
        if (!controller.SubmitPhonePassword(enteredPassword))
        {
            enteredPassword = string.Empty;
            RefreshPasswordText();
        }
    }

    private void RefreshPasswordText()
    {
        if (passwordText == null)
            return;

        string display = string.Empty;
        for (int i = 0; i < 4; i++)
        {
            display += i < enteredPassword.Length ? "●" : "_";
            if (i < 3)
                display += "  ";
        }

        passwordText.text = display;
    }

    private void OpenModal(GameObject modal)
    {
        if (activeModal != null)
            activeModal.SetActive(false);

        activeModal = modal;
        activeModal.SetActive(true);
        activeModal.transform.SetAsLastSibling();
    }

    private void CloseModal()
    {
        if (activeModal != null)
            activeModal.SetActive(false);

        activeModal = null;
    }

    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(4f);

        if (messageText != null)
            messageText.transform.parent.gameObject.SetActive(false);

        messageRoutine = null;
    }

    private void AddHotspot(RectTransform rect, Action action, bool doubleClick = false)
    {
        hotspots.Add(new Hotspot
        {
            rect = rect,
            action = action,
            doubleClick = doubleClick
        });
    }

    private Image CreatePanel(
        RectTransform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Color color)
    {
        GameObject panelObject = new GameObject(objectName);
        panelObject.transform.SetParent(parent, false);

        RectTransform rect = panelObject.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        Image image = panelObject.AddComponent<Image>();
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

    private static void SetRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 position,
        Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, float margin)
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
