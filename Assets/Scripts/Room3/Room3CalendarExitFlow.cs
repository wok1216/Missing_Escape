using System;
using UnityEngine;
using UnityEngine.UI;

internal interface IRoom3CalendarExitHost
{
    Room3GameController Controller { get; }
    Room3ImageLibrary Library { get; }
    Room3ViewSurface CurrentSurface { get; }
    void ShowMessage(string value);
    void RefreshView();
    void BeginCalendarReleaseFeedback();
}

internal sealed class Room3CalendarExitFlow
{
    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;
    private readonly IRoom3CalendarExitHost host;
    private readonly Image deviceLayer;
    private readonly Text devicePlaceholder;
    private readonly Text valueText;
    private readonly SevenSegmentDigit[] digitDisplays = new SevenSegmentDigit[8];
    private readonly Button[] digitPreviousButtons = new Button[8];
    private readonly Button[] digitNextButtons = new Button[8];
    private readonly int[] digits = new int[8];
    private bool hasLocalDigitInput;
    private readonly Image exitPanel;
    private readonly Text exitPlaceholder;
    private readonly Text formulaText;
    private readonly Button exitUseButton;
    private readonly Text completionText;
    private bool completionObserved;

    public Room3CalendarExitFlow(RectTransform imageFrame, Font font, IRoom3CalendarExitHost host)
    {
        if (imageFrame == null) throw new ArgumentNullException(nameof(imageFrame));
        if (font == null) throw new ArgumentNullException(nameof(font));
        this.host = host ?? throw new ArgumentNullException(nameof(host));

        deviceLayer = CreateImage(imageFrame, "CalendarDeviceLayer", Color.white, false);
        SetPixelRect(deviceLayer.rectTransform, 360f, 150f, 816f, 640f);
        devicePlaceholder = CreateText(imageFrame, "CalendarDevicePlaceholder", "달력 장치", 30, TextAnchor.MiddleCenter, new Color(.98f, .86f, .46f, 1f), font);
        SetPixelRect(devicePlaceholder.rectTransform, 390f, 180f, 756f, 92f);
        valueText = CreateText(imageFrame, "CalendarValue", string.Empty, 1, TextAnchor.MiddleCenter, Color.clear, font);
        SetPixelRect(valueText.rectTransform, 0f, 0f, 1f, 1f);

        float[] digitX = { 500f, 620f, 740f, 860f, 500f, 620f, 820f, 940f };
        float[] digitY = { 330f, 330f, 330f, 330f, 555f, 555f, 555f, 555f };
        for (int i = 0; i < digits.Length; i++)
        {
            int index = i;
            digitDisplays[i] = SevenSegmentDigit.Create(imageFrame, "CalendarDigitValue" + i, digitX[i], digitY[i], 110f, 160f);
            float previousY = i < 4 ? 292f : 524f;
            float nextY = i < 4 ? 492f : 720f;
            digitPreviousButtons[i] = CreateButton(imageFrame, font, "CalendarDigitPrev" + i, "▲", digitX[i] + 18f, previousY, 74f, 30f, () => AdjustDigit(index, 1));
            digitNextButtons[i] = CreateButton(imageFrame, font, "CalendarDigitNext" + i, "▼", digitX[i] + 18f, nextY, 74f, 30f, () => AdjustDigit(index, -1));
        }
        SyncDigits(CurrentCalendarValue);

        exitPanel = CreateImage(imageFrame, "ExitDoorPresentation", new Color(.02f, .02f, .025f, .84f), false);
        SetPixelRect(exitPanel.rectTransform, 438f, 118f, 660f, 640f);
        exitPlaceholder = CreateText(exitPanel.rectTransform, "Label", string.Empty, 34, TextAnchor.MiddleCenter, new Color(.98f, .86f, .46f, 1f), font);
        Stretch(exitPlaceholder.rectTransform, 8f);
        formulaText = CreateText(imageFrame, "ExitFormula", string.Empty, 32, TextAnchor.MiddleCenter, Color.white, font);
        SetPixelRect(formulaText.rectTransform, 398f, 770f, 740f, 62f);
        exitUseButton = CreateButton(imageFrame, font, "ExitUseButton", "문을 사용한다", 620f, 846f, 296f, 68f, UseExit);
        completionText = CreateText(imageFrame, "ExitCompletion", string.Empty, 28, TextAnchor.MiddleCenter, new Color(.75f, 1f, .78f, 1f), font);
        SetPixelRect(completionText.rectTransform, 372f, 925f, 792f, 58f);
        Refresh();
    }

    public Room3CalendarValue CurrentCalendarValue => host.Controller != null ? host.Controller.Rules.CalendarValue : Room3Rules.InitialCalendarValue;
    public string RenderedCalendarValue => valueText != null ? valueText.text : string.Empty;
    public string ExitFormulaText => formulaText != null ? formulaText.text : string.Empty;
    public bool IsCalendarDevicePlaceholderVisible => devicePlaceholder != null && devicePlaceholder.gameObject.activeSelf;
    public bool AreDigitsSevenSegment => Array.TrueForAll(digitDisplays, display => display != null && display.SegmentCount == 7);
    public bool IsExitPlaceholderVisible => exitPlaceholder != null && exitPlaceholder.gameObject.activeSelf;
    public Sprite ExitPresentationSprite => exitPanel != null ? exitPanel.sprite : null;
    public bool WasCompletionObserved => completionObserved;
    public Button GetCalendarPreviousButton(int digitIndex) => GetCalendarButton(digitPreviousButtons, digitIndex);
    public Button GetCalendarNextButton(int digitIndex) => GetCalendarButton(digitNextButtons, digitIndex);
    public Button GetExitUseButton() => exitUseButton;
    public void UseExitDoor() => UseExit();

    public void Refresh()
    {
        formulaText.text = "yyyy + mm + dd";
        bool onCalendar = host.CurrentSurface == Room3ViewSurface.Calendar;
        bool onExit = host.CurrentSurface == Room3ViewSurface.ExitDoor;
        SetCalendarActive(onCalendar);
        SetExitActive(onExit);
        if (onCalendar) RefreshCalendar();
        if (onExit) RefreshExit();
    }

    private void RefreshCalendar()
    {
        Room3ImageLibrary library = host.Library;
        bool hasBlankCalendarArt = library != null && library.calendarBlank != null;
        deviceLayer.sprite = null;
        deviceLayer.color = Color.clear;
        devicePlaceholder.gameObject.SetActive(!hasBlankCalendarArt);
        if (!hasLocalDigitInput)
            SyncDigits(CurrentCalendarValue);
        RenderDigits();
    }

    private void RefreshExit()
    {
        Room3GameController controller = host.Controller;
        bool open = controller != null && controller.Rules.IsExitOpen;
        Sprite openSprite = open && host.Library != null ? host.Library.openExit : null;
        exitPanel.sprite = openSprite;
        exitPanel.color = openSprite != null ? Color.white : new Color(.02f, .02f, .025f, .84f);
        exitPlaceholder.gameObject.SetActive(openSprite == null);
        exitPlaceholder.text = open ? "열린 출구" : "닫힌 출구";
        completionText.text = string.Empty;
        if (controller != null && controller.Rules.IsExitUsed)
            completionObserved = true;
    }

    private void AdjustDigit(int index, int delta)
    {
        if ((RoomCountdownTimer.HasSharedSession && RoomCountdownTimer.SharedRemainingSeconds <= 0f) ||
            index < 0 || index >= digits.Length)
            return;

        int original = digits[index];
        for (int attempt = 0; attempt < 10; attempt++)
        {
            digits[index] = Wrap(digits[index] + delta, 0, 9);
            if (TryBuildCalendarValue(out Room3CalendarValue value))
            {
                hasLocalDigitInput = true;
                RenderDigits();
                SetCalendar(value);
                return;
            }
        }

        digits[index] = original;
        RenderDigits();
        host.ShowMessage("선택할 수 있는 날짜 범위가 아니다.");
    }

    private void SyncDigits(Room3CalendarValue value)
    {
        string compact = value.Year.ToString("0000") + value.Month.ToString("00") + value.Day.ToString("00");
        for (int i = 0; i < digits.Length; i++)
            digits[i] = compact[i] - '0';
        RenderDigits();
    }

    private void RenderDigits()
    {
        for (int i = 0; i < digits.Length; i++)
            digitDisplays[i].SetValue(digits[i]);
        valueText.text = $"{digits[0]}{digits[1]}{digits[2]}{digits[3]} / {digits[4]}{digits[5]} / {digits[6]}{digits[7]}";
    }

    private bool TryBuildCalendarValue(out Room3CalendarValue value)
    {
        int year = digits[0] * 1000 + digits[1] * 100 + digits[2] * 10 + digits[3];
        int month = digits[4] * 10 + digits[5];
        int day = digits[6] * 10 + digits[7];
        value = new Room3CalendarValue(year, month, day);
        if (!Room3Rules.IsCalendarInRange(value))
        {
            value = default(Room3CalendarValue);
            return false;
        }
        return true;
    }

    private void SetCalendar(Room3CalendarValue value)
    {
        bool wasExitOpen = host.Controller != null && host.Controller.Rules.IsExitOpen;
        Room3ActionResult result = host.Controller != null ? host.Controller.SetCalendar(value) : Room3ActionResult.MissingPrerequisite;
        if (result == Room3ActionResult.Success && !wasExitOpen && host.Controller.Rules.IsExitOpen)
        {
            host.ShowMessage("풀렸다");
            host.BeginCalendarReleaseFeedback();
        }
        else if (result == Room3ActionResult.Success)
        {
            host.ShowMessage("날짜를 맞춰 보았다.");
        }
        host.RefreshView();
    }

    private void UseExit()
    {
        if (RoomCountdownTimer.HasSharedSession && RoomCountdownTimer.SharedRemainingSeconds <= 0f) return;
        if (host.Controller == null || !host.Controller.Rules.IsExitOpen || !host.Controller.HasRequiredCarryover)
        {
            host.ShowMessage("아직 확인하지 않은 게 있는 것 같다.");
            host.RefreshView();
            return;
        }

        Room3ActionResult result = host.Controller.UseExit();
        if (result == Room3ActionResult.Success || result == Room3ActionResult.AlreadyComplete)
        {
            completionObserved = true;
            host.ShowMessage("문이 열렸다.");
        }
        host.RefreshView();
    }

    private static int Wrap(int value, int min, int max)
    {
        if (value < min) return max;
        if (value > max) return min;
        return value;
    }

    private static Button GetCalendarButton(Button[] buttons, int digitIndex)
    {
        if (digitIndex < 0 || digitIndex >= buttons.Length)
            throw new ArgumentOutOfRangeException(nameof(digitIndex));
        return buttons[digitIndex];
    }

    private void SetCalendarActive(bool active)
    {
        deviceLayer.gameObject.SetActive(false);
        devicePlaceholder.gameObject.SetActive(active && (host.Library == null || host.Library.calendarBlank == null));
        valueText.gameObject.SetActive(false);
        for (int i = 0; i < digits.Length; i++)
        {
            digitDisplays[i].SetActive(active);
            digitPreviousButtons[i].gameObject.SetActive(active);
            digitNextButtons[i].gameObject.SetActive(active);
            bool adjustable = active && (host.Controller == null || !host.Controller.Rules.IsExitOpen);
            digitPreviousButtons[i].interactable = adjustable;
            digitNextButtons[i].interactable = adjustable;
        }
    }

    private void SetExitActive(bool active)
    {
        exitPanel.gameObject.SetActive(active);
        exitPlaceholder.gameObject.SetActive(active && exitPanel.sprite == null);
        formulaText.gameObject.SetActive(active);
        exitUseButton.gameObject.SetActive(active);
        completionText.gameObject.SetActive(active);
    }

    private sealed class SevenSegmentDigit
    {
        private static readonly int[] Masks = { 0x3f, 0x06, 0x5b, 0x4f, 0x66, 0x6d, 0x7d, 0x07, 0x7f, 0x6f };
        private static readonly Color Lit = new Color(1f, .2f, .08f, 1f);
        private static readonly Color Unlit = new Color(.16f, .035f, .02f, .38f);
        private readonly GameObject root;
        private readonly Image[] segments;

        private SevenSegmentDigit(GameObject root, Image[] segments)
        {
            this.root = root;
            this.segments = segments;
        }

        public int SegmentCount => segments.Length;

        public static SevenSegmentDigit Create(RectTransform parent, string name, float x, float y, float width, float height)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            SetPixelRect(root.GetComponent<RectTransform>(), x, y, width, height);
            Image[] segments = new Image[7];
            segments[0] = CreateSegment(root.transform, "A", .18f, .86f, .82f, .96f);
            segments[1] = CreateSegment(root.transform, "B", .80f, .52f, .92f, .86f);
            segments[2] = CreateSegment(root.transform, "C", .80f, .14f, .92f, .48f);
            segments[3] = CreateSegment(root.transform, "D", .18f, .04f, .82f, .14f);
            segments[4] = CreateSegment(root.transform, "E", .08f, .14f, .20f, .48f);
            segments[5] = CreateSegment(root.transform, "F", .08f, .52f, .20f, .86f);
            segments[6] = CreateSegment(root.transform, "G", .18f, .45f, .82f, .55f);
            return new SevenSegmentDigit(root, segments);
        }

        public void SetValue(int value)
        {
            int mask = value >= 0 && value < Masks.Length ? Masks[value] : 0;
            for (int i = 0; i < segments.Length; i++)
                segments[i].color = (mask & (1 << i)) != 0 ? Lit : Unlit;
        }

        public void SetActive(bool active)
        {
            root.SetActive(active);
        }

        private static Image CreateSegment(Transform parent, string name, float minX, float minY, float maxX, float maxY)
        {
            GameObject go = new GameObject("Segment" + name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image image = go.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = Unlit;
            return image;
        }
    }

    private static Button CreateButton(RectTransform parent, Font font, string name, string label, float x, float y, float width, float height, Action action)
    {
        Image image = CreateImage(parent, name, new Color(.02f, .02f, .025f, .82f), true);
        SetPixelRect(image.rectTransform, x, y, width, height);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action());
        Text text = CreateText(image.rectTransform, "Label", label, 24, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(text.rectTransform, 4f);
        return button;
    }

    private static Image CreateImage(RectTransform parent, string name, Color color, bool raycastTarget)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return image;
    }

    private static Text CreateText(RectTransform parent, string name, string value, int size, TextAnchor alignment, Color color, Font font)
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
}
