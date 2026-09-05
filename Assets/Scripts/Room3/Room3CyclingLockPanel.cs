using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal static class Room3CabinetLockPresentation
{
    public static string Format(char value) => value.ToString();
}

internal static class Room3DirectionLockPresentation
{
    public static string Format(Room3Direction direction)
    {
        switch (direction)
        {
            case Room3Direction.Up: return "↑";
            case Room3Direction.Right: return "→";
            case Room3Direction.Down: return "↓";
            case Room3Direction.Left: return "←";
            default: return string.Empty;
        }
    }
}

internal readonly struct Room3CyclingLockLayout
{
    public Room3CyclingLockLayout(Rect[] valueRects, Rect[] previousRects, Rect[] nextRects, Rect feedbackRect)
    {
        ValueRects = valueRects ?? throw new ArgumentNullException(nameof(valueRects));
        PreviousRects = previousRects ?? throw new ArgumentNullException(nameof(previousRects));
        NextRects = nextRects ?? throw new ArgumentNullException(nameof(nextRects));
        FeedbackRect = feedbackRect;
        if (ValueRects.Length != 5 || PreviousRects.Length != 5 || NextRects.Length != 5)
            throw new ArgumentException("Room3 lock layouts require five value, previous, and next rectangles.");
    }

    public Rect[] ValueRects { get; }
    public Rect[] PreviousRects { get; }
    public Rect[] NextRects { get; }
    public Rect FeedbackRect { get; }

    public static Room3CyclingLockLayout CabinetLetterLock()
    {
        return new Room3CyclingLockLayout(
            new[] { new Rect(580f, 562f, 64f, 166f), new Rect(657f, 562f, 64f, 166f), new Rect(733f, 562f, 64f, 166f), new Rect(809f, 562f, 64f, 166f), new Rect(883f, 562f, 64f, 166f) },
            new[] { new Rect(580f, 496f, 64f, 54f), new Rect(657f, 496f, 64f, 54f), new Rect(733f, 496f, 64f, 54f), new Rect(809f, 496f, 64f, 54f), new Rect(883f, 496f, 64f, 54f) },
            new[] { new Rect(580f, 740f, 64f, 54f), new Rect(657f, 740f, 64f, 54f), new Rect(733f, 740f, 64f, 54f), new Rect(809f, 740f, 64f, 54f), new Rect(883f, 740f, 64f, 54f) },
            new Rect(344f, 665f, 848f, 58f));
    }

    public static Room3CyclingLockLayout DirectionLock()
    {
        return new Room3CyclingLockLayout(
            new[] { new Rect(548f, 480f, 74f, 91f), new Rect(639f, 480f, 74f, 91f), new Rect(728f, 480f, 74f, 91f), new Rect(816f, 480f, 74f, 91f), new Rect(905f, 480f, 74f, 91f) },
            new[] { new Rect(548f, 407f, 74f, 54f), new Rect(639f, 407f, 74f, 54f), new Rect(728f, 407f, 74f, 54f), new Rect(816f, 407f, 74f, 54f), new Rect(905f, 407f, 74f, 54f) },
            new[] { new Rect(548f, 590f, 74f, 54f), new Rect(639f, 590f, 74f, 54f), new Rect(728f, 590f, 74f, 54f), new Rect(816f, 590f, 74f, 54f), new Rect(905f, 590f, 74f, 54f) },
            new Rect(344f, 665f, 848f, 58f));
    }
}

internal sealed class Room3CyclingLockPanel<TValue>
{
    private const int ControlCount = 5;
    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;

    private readonly Text[] valueLabels = new Text[ControlCount];
    private readonly Button[] previousButtons = new Button[ControlCount];
    private readonly Button[] nextButtons = new Button[ControlCount];
    private readonly Func<TValue, string> formatValue;
    private readonly Action<int, int> cycleRequested;
    private readonly string releaseFeedbackText;
    private readonly Text releaseFeedback;

    private bool releaseFeedbackVisible;
    private bool controlActive;

    public Room3CyclingLockPanel(
        RectTransform parent,
        Font font,
        string controlNamePrefix,
        string releaseFeedbackName,
        string releaseFeedbackText,
        Room3CyclingLockLayout layout,
        Func<TValue, string> formatValue,
        Action<int, int> cycleRequested)
    {
        if (parent == null)
            throw new ArgumentNullException(nameof(parent));
        if (font == null)
            throw new ArgumentNullException(nameof(font));

        this.formatValue = formatValue ?? throw new ArgumentNullException(nameof(formatValue));
        this.cycleRequested = cycleRequested ?? throw new ArgumentNullException(nameof(cycleRequested));
        this.releaseFeedbackText = releaseFeedbackText ?? string.Empty;

        for (int i = 0; i < ControlCount; i++)
        {
            int index = i;
            previousButtons[i] = CreateSmallButton(parent, controlNamePrefix + "Prev" + i, layout.PreviousRects[i], "▲", font);
            previousButtons[i].onClick.AddListener(() => this.cycleRequested(index, -1));

            Text value = CreateText(parent, controlNamePrefix + "Value" + i, string.Empty, 54, TextAnchor.MiddleCenter,
                new Color(.98f, .93f, .75f, 1f), font);
            SetPixelRect(value.rectTransform, layout.ValueRects[i]);
            value.gameObject.SetActive(false);
            valueLabels[i] = value;

            nextButtons[i] = CreateSmallButton(parent, controlNamePrefix + "Next" + i, layout.NextRects[i], "▼", font);
            nextButtons[i].onClick.AddListener(() => this.cycleRequested(index, 1));
        }

        releaseFeedback = CreateText(parent, releaseFeedbackName, string.Empty, 27, TextAnchor.MiddleCenter,
            new Color(.68f, 1f, .68f, 1f), font);
        SetPixelRect(releaseFeedback.rectTransform, layout.FeedbackRect);
        releaseFeedback.gameObject.SetActive(false);
    }

    public bool IsReleaseFeedbackVisible => releaseFeedbackVisible;

    public void ShowReleaseFeedback()
    {
        releaseFeedbackVisible = true;
    }

    public void HideReleaseFeedback()
    {
        releaseFeedbackVisible = false;
    }

    public void Refresh(bool visible, bool active, IReadOnlyList<TValue> values)
    {
        controlActive = visible && active;
        for (int i = 0; i < ControlCount; i++)
        {
            if (valueLabels[i] != null)
            {
                valueLabels[i].gameObject.SetActive(visible);
                valueLabels[i].text = values != null && i < values.Count ? formatValue(values[i]) : string.Empty;
            }

            RefreshButton(previousButtons[i], visible, controlActive);
            RefreshButton(nextButtons[i], visible, controlActive);
        }

        if (releaseFeedback != null)
        {
            bool showFeedback = visible && releaseFeedbackVisible;
            releaseFeedback.gameObject.SetActive(showFeedback);
            releaseFeedback.text = showFeedback ? releaseFeedbackText : string.Empty;
        }
    }

    public Button GetPreviousButton(int positionIndex) => IsValidPosition(positionIndex) ? previousButtons[positionIndex] : null;

    public Button GetNextButton(int positionIndex) => IsValidPosition(positionIndex) ? nextButtons[positionIndex] : null;

    public string GetRenderedValue(int positionIndex) =>
        IsValidPosition(positionIndex) && valueLabels[positionIndex] != null ? valueLabels[positionIndex].text : string.Empty;

    public bool IsPositionControlActive(int positionIndex)
    {
        Button previous = GetPreviousButton(positionIndex);
        Button next = GetNextButton(positionIndex);
        return controlActive && previous != null && next != null && previous.interactable && next.interactable;
    }

    private static void RefreshButton(Button button, bool visible, bool active)
    {
        if (button == null)
            return;

        button.gameObject.SetActive(visible);
        button.interactable = active;
    }

    private static Button CreateSmallButton(RectTransform parent, string name, Rect rect, string label, Font font)
    {
        Image image = CreateImage(parent, name, new Color(.045f, .04f, .035f, .92f), true);
        SetPixelRect(image.rectTransform, rect);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Text text = CreateText(image.rectTransform, "Label", label, 26, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(text.rectTransform, 4f);
        image.gameObject.SetActive(false);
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

    private static void SetPixelRect(RectTransform rect, Rect pixelRect)
    {
        SetPixelRect(rect, pixelRect.x, pixelRect.y, pixelRect.width, pixelRect.height);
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

    private static bool IsValidPosition(int positionIndex) => positionIndex >= 0 && positionIndex < ControlCount;
}
