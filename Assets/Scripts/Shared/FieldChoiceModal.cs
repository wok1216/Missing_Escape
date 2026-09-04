using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class FieldChoiceModal
{
    private readonly GameObject rootObject;
    private readonly Image blockerImage;
    private readonly Text titleText;
    private readonly Text descriptionText;
    private readonly Button[] buttons = new Button[3];
    private readonly Text[] buttonLabels = new Text[3];
    private readonly Action[] actions = new Action[3];
    private readonly Vector2[] defaultButtonPositions = new Vector2[3];
    private readonly bool buttonsInvokeCallbacks;

    public FieldChoiceModal(RectTransform parent, Font font)
        : this(parent, font, "FieldModalBlocker", "FieldChoice", new[] { "Inspect", "Acquire", "Cancel" },
            new Vector2(690f, 250f), new Vector2(150f, 52f),
            new Vector2(.5f, .75f), new Vector2(610f, 56f), 29,
            new Vector2(.5f, .55f), new Vector2(610f, 58f), 23,
            new[] { new Vector2(-215f, -80f), new Vector2(0f, -80f), new Vector2(215f, -80f) })
    {
    }

    public FieldChoiceModal(
        RectTransform parent,
        Font font,
        string rootName,
        string panelName,
        string[] buttonNames,
        Vector2 panelSize,
        Vector2 buttonSize,
        Vector2 titleAnchor,
        Vector2 titleSize,
        int titleFontSize,
        Vector2 descriptionAnchor,
        Vector2 descriptionSize,
        int descriptionFontSize,
        Vector2[] buttonPositions,
        bool buttonsInvokeCallbacks = true)
    {
        if (parent == null)
            throw new ArgumentNullException(nameof(parent));
        if (buttonNames == null || buttonNames.Length != 3)
            throw new ArgumentException("Exactly three button names are required.", nameof(buttonNames));
        if (buttonPositions == null || buttonPositions.Length != 3)
            throw new ArgumentException("Exactly three button positions are required.", nameof(buttonPositions));

        this.buttonsInvokeCallbacks = buttonsInvokeCallbacks;
        rootObject = new GameObject(rootName, typeof(RectTransform), typeof(Image));
        rootObject.transform.SetParent(parent, false);
        Stretch(rootObject.GetComponent<RectTransform>());
        blockerImage = rootObject.GetComponent<Image>();
        blockerImage.color = new Color(0f, 0f, 0f, .45f);
        blockerImage.raycastTarget = true;

        GameObject panelObject = new GameObject(panelName, typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(rootObject.transform, false);
        RectTransform panel = panelObject.GetComponent<RectTransform>();
        SetAnchored(panel, new Vector2(.5f, .5f), panelSize);
        panelObject.GetComponent<Image>().color = new Color(.055f, .045f, .04f, .98f);

        titleText = CreateText(panel, "Title", string.Empty, titleFontSize,
            TextAnchor.MiddleCenter, new Color(.96f, .78f, .42f, 1f), font);
        SetAnchored(titleText.rectTransform, titleAnchor, titleSize);
        descriptionText = CreateText(panel, "Description", string.Empty, descriptionFontSize,
            TextAnchor.MiddleCenter, Color.white, font);
        SetAnchored(descriptionText.rectTransform, descriptionAnchor, descriptionSize);

        for (int i = 0; i < 3; i++)
        {
            defaultButtonPositions[i] = buttonPositions[i];
            buttons[i] = CreateButton(panel, buttonNames[i], buttonPositions[i], buttonSize, font);
            buttonLabels[i] = buttons[i].GetComponentInChildren<Text>();
        }

        rootObject.SetActive(false);
    }

    public bool IsOpen => rootObject != null && rootObject.activeSelf;
    public bool BlocksRaycasts => IsOpen && blockerImage != null && blockerImage.raycastTarget;
    public RectTransform RootTransform => rootObject.GetComponent<RectTransform>();
    public RectTransform ActionOneRect => buttons[0].GetComponent<RectTransform>();
    public RectTransform ActionTwoRect => buttons[1].GetComponent<RectTransform>();
    public RectTransform ActionThreeRect => buttons[2].GetComponent<RectTransform>();
    public string Title => titleText != null ? titleText.text : string.Empty;
    public string Description => descriptionText != null ? descriptionText.text : string.Empty;

    public void BindTwoActions(
        string title,
        string description,
        string firstLabel,
        Action firstAction,
        string secondLabel,
        Action secondAction)
    {
        titleText.text = title ?? string.Empty;
        descriptionText.text = description ?? string.Empty;
        SetButtonVisible(0, true, new Vector2(-110f, -80f));
        SetButtonVisible(1, true, new Vector2(110f, -80f));
        SetButtonVisible(2, false, defaultButtonPositions[2]);
        RebindButton(0, firstLabel, firstAction);
        RebindButton(1, secondLabel, secondAction);
        RebindButton(2, string.Empty, null);
    }

    public void Bind(
        string title,
        string description,
        string firstLabel,
        Action firstAction,
        string secondLabel,
        Action secondAction,
        string thirdLabel,
        Action thirdAction)
    {
        titleText.text = title ?? string.Empty;
        descriptionText.text = description ?? string.Empty;
        for (int i = 0; i < 3; i++)
            SetButtonVisible(i, true, defaultButtonPositions[i]);
        RebindButton(0, firstLabel, firstAction);
        RebindButton(1, secondLabel, secondAction);
        RebindButton(2, thirdLabel, thirdAction);
    }

    public void Open()
    {
        rootObject.SetActive(true);
        rootObject.transform.SetAsLastSibling();
    }

    public void Close()
    {
        rootObject.SetActive(false);
    }

    public string GetActionLabel(int index)
    {
        ValidateIndex(index);
        return buttonLabels[index] != null ? buttonLabels[index].text : string.Empty;
    }

    public void InvokeAction(int index)
    {
        ValidateIndex(index);
        if (!IsActionVisible(index))
            return;
        if (buttonsInvokeCallbacks)
            buttons[index].onClick.Invoke();
        else
            actions[index]?.Invoke();
    }

    public RectTransform GetActionRect(int index)
    {
        ValidateIndex(index);
        return buttons[index].GetComponent<RectTransform>();
    }

    public bool IsActionVisible(int index)
    {
        ValidateIndex(index);
        return IsOpen && buttons[index] != null && buttons[index].gameObject.activeSelf;
    }

    private void SetButtonVisible(int index, bool visible, Vector2 position)
    {
        RectTransform rect = buttons[index].GetComponent<RectTransform>();
        rect.anchoredPosition = position;
        buttons[index].gameObject.SetActive(visible);
    }

    private void RebindButton(int index, string label, Action action)
    {
        buttonLabels[index].text = label ?? string.Empty;
        actions[index] = action;
        buttons[index].onClick.RemoveAllListeners();
        if (buttonsInvokeCallbacks && action != null)
            buttons[index].onClick.AddListener(() => actions[index]?.Invoke());
    }

    private static Button CreateButton(RectTransform parent, string name, Vector2 position, Vector2 size, Font font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = new Color(.14f, .11f, .09f, .96f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        Text text = CreateText(rect, "Label", string.Empty, 21, TextAnchor.MiddleCenter, Color.white, font);
        Stretch(text.rectTransform, 4f);
        return button;
    }

    private static Text CreateText(RectTransform parent, string name, string value, int size, TextAnchor anchor, Color color, Font font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.text = value ?? string.Empty;
        text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = anchor;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static void SetAnchored(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }

    private static void ValidateIndex(int index)
    {
        if (index < 0 || index >= 3)
            throw new ArgumentOutOfRangeException(nameof(index), "Field choice modal has exactly three actions.");
    }
}
