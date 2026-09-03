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
}

internal sealed class Room3CalendarExitFlow
{
    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;
    private readonly IRoom3CalendarExitHost host;
    private readonly Image deviceLayer;
    private readonly Text devicePlaceholder;
    private readonly Text valueText;
    private readonly Button yearPrevious;
    private readonly Button yearNext;
    private readonly Button monthPrevious;
    private readonly Button monthNext;
    private readonly Button dayPrevious;
    private readonly Button dayNext;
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
        valueText = CreateText(imageFrame, "CalendarValue", string.Empty, 54, TextAnchor.MiddleCenter, Color.white, font);
        SetPixelRect(valueText.rectTransform, 435f, 342f, 666f, 84f);
        yearPrevious = CreateButton(imageFrame, font, "CalendarYearPrev", "◀", 362f, 462f, 96f, 70f, () => AdjustYear(-1));
        yearNext = CreateButton(imageFrame, font, "CalendarYearNext", "▶", 552f, 462f, 96f, 70f, () => AdjustYear(1));
        monthPrevious = CreateButton(imageFrame, font, "CalendarMonthPrev", "◀", 662f, 462f, 96f, 70f, () => AdjustMonth(-1));
        monthNext = CreateButton(imageFrame, font, "CalendarMonthNext", "▶", 852f, 462f, 96f, 70f, () => AdjustMonth(1));
        dayPrevious = CreateButton(imageFrame, font, "CalendarDayPrev", "◀", 962f, 462f, 96f, 70f, () => AdjustDay(-1));
        dayNext = CreateButton(imageFrame, font, "CalendarDayNext", "▶", 1152f, 462f, 96f, 70f, () => AdjustDay(1));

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
    public bool IsExitPlaceholderVisible => exitPlaceholder != null && exitPlaceholder.gameObject.activeSelf;
    public Sprite ExitPresentationSprite => exitPanel != null ? exitPanel.sprite : null;
    public bool WasCompletionObserved => completionObserved;
    public Button GetCalendarPreviousButton(int fieldIndex) => GetCalendarButton(fieldIndex, yearPrevious, monthPrevious, dayPrevious);
    public Button GetCalendarNextButton(int fieldIndex) => GetCalendarButton(fieldIndex, yearNext, monthNext, dayNext);
    public Button GetExitUseButton() => exitUseButton;
    public void UseExitDoor() => UseExit();

    public void Refresh()
    {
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
        Sprite layer = library != null ? library.calendarDeviceLayer : null;
        deviceLayer.sprite = layer;
        deviceLayer.color = layer != null ? Color.white : new Color(.11f, .075f, .035f, .72f);
        devicePlaceholder.gameObject.SetActive(layer == null);
        valueText.text = CurrentCalendarValue.ToString().Replace("/", " / ");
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
        formulaText.text = "yyyy + mm + dd";
        completionText.text = controller != null && controller.Rules.IsExitUsed ? "ROOM3 완료. ROOM4 전환 지점입니다." : string.Empty;
        if (controller != null && controller.Rules.IsExitUsed)
            completionObserved = true;
    }

    private void AdjustYear(int delta)
    {
        Room3CalendarValue value = CurrentCalendarValue;
        SetCalendar(new Room3CalendarValue(Wrap(value.Year + delta, 2018, 2020), value.Month, value.Day));
    }

    private void AdjustMonth(int delta)
    {
        Room3CalendarValue value = CurrentCalendarValue;
        SetCalendar(new Room3CalendarValue(value.Year, Wrap(value.Month + delta, 1, 12), value.Day));
    }

    private void AdjustDay(int delta)
    {
        Room3CalendarValue value = CurrentCalendarValue;
        SetCalendar(new Room3CalendarValue(value.Year, value.Month, Wrap(value.Day + delta, 1, 31)));
    }

    private void SetCalendar(Room3CalendarValue value)
    {
        bool wasExitOpen = host.Controller != null && host.Controller.Rules.IsExitOpen;
        Room3ActionResult result = host.Controller != null ? host.Controller.SetCalendar(value) : Room3ActionResult.MissingPrerequisite;
        if (result == Room3ActionResult.Success && !wasExitOpen && host.Controller.Rules.IsExitOpen)
            host.ShowMessage("어딘가에서 문이 열리는 소리가 났다.");
        else if (result == Room3ActionResult.Success)
            host.ShowMessage("날짜를 맞춰 보았다.");
        host.RefreshView();
    }

    private void UseExit()
    {
        if (host.Controller == null || !host.Controller.Rules.IsExitOpen)
        {
            host.ShowMessage("아직 문은 열리지 않는다.");
            host.RefreshView();
            return;
        }

        Room3ActionResult result = host.Controller.UseExit();
        if (result == Room3ActionResult.Success || result == Room3ActionResult.AlreadyComplete)
        {
            completionObserved = true;
            host.ShowMessage(result == Room3ActionResult.Success ? "ROOM3 완료. ROOM4 전환 지점입니다." : "이미 ROOM3를 완료했다. ROOM4 전환 지점입니다.");
        }
        host.RefreshView();
    }

    private static int Wrap(int value, int min, int max)
    {
        if (value < min) return max;
        if (value > max) return min;
        return value;
    }

    private static Button GetCalendarButton(int fieldIndex, Button year, Button month, Button day)
    {
        switch (fieldIndex)
        {
            case 0: return year;
            case 1: return month;
            case 2: return day;
            default: throw new ArgumentOutOfRangeException(nameof(fieldIndex));
        }
    }

    private void SetCalendarActive(bool active)
    {
        deviceLayer.gameObject.SetActive(active);
        devicePlaceholder.gameObject.SetActive(active && deviceLayer.sprite == null);
        valueText.gameObject.SetActive(active);
        yearPrevious.gameObject.SetActive(active);
        yearNext.gameObject.SetActive(active);
        monthPrevious.gameObject.SetActive(active);
        monthNext.gameObject.SetActive(active);
        dayPrevious.gameObject.SetActive(active);
        dayNext.gameObject.SetActive(active);
    }

    private void SetExitActive(bool active)
    {
        exitPanel.gameObject.SetActive(active);
        exitPlaceholder.gameObject.SetActive(active && exitPanel.sprite == null);
        formulaText.gameObject.SetActive(active);
        exitUseButton.gameObject.SetActive(active);
        completionText.gameObject.SetActive(active);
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
