using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class Room2KeypadPanel
{
    private readonly Func<string, Room2ActionResult> submitCode;
    private readonly Func<bool> canProcessAction;
    private readonly Action<string> showMessage;
    private readonly Action refreshRoom;
    private readonly GameObject root;
    private readonly GameObject panel;
    private readonly InputField input;
    private readonly Text status;
    private bool dismissed;

    public Room2KeypadPanel(
        RectTransform parent,
        Font font,
        Func<string, Room2ActionResult> submitCode,
        Func<bool> canProcessAction,
        Action<string> showMessage,
        Action refreshRoom)
    {
        if (parent == null) throw new ArgumentNullException(nameof(parent));
        if (font == null) throw new ArgumentNullException(nameof(font));
        this.submitCode = submitCode ?? throw new ArgumentNullException(nameof(submitCode));
        this.canProcessAction = canProcessAction ?? throw new ArgumentNullException(nameof(canProcessAction));
        this.showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
        this.refreshRoom = refreshRoom ?? throw new ArgumentNullException(nameof(refreshRoom));

        root = new GameObject("KeypadEntry", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        Stretch(root.GetComponent<RectTransform>(), 0f);

        CreateDismissRegion("DismissTop", 0f, 0f, 1402f, 290f);
        CreateDismissRegion("DismissBottom", 0f, 755f, 1402f, 367f);
        CreateDismissRegion("DismissLeft", 0f, 290f, 870f, 465f);
        CreateDismissRegion("DismissRight", 1230f, 290f, 172f, 465f);

        panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        SetPixelRect(panel.GetComponent<RectTransform>(), 870f, 290f, 360f, 465f);
        panel.GetComponent<Image>().color = new Color(.018f, .014f, .012f, .9f);

        status = CreateText(panel.transform as RectTransform, "Status", string.Empty, 22, font);
        SetAnchored(status.rectTransform, new Vector2(.5f, .9f), new Vector2(300f, 42f));

        GameObject inputObject = new GameObject("CodeInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        inputObject.transform.SetParent(panel.transform, false);
        SetAnchored(inputObject.GetComponent<RectTransform>(), new Vector2(.5f, .78f), new Vector2(250f, 52f));
        inputObject.GetComponent<Image>().color = Color.black;
        input = inputObject.GetComponent<InputField>();
        input.characterLimit = 4;
        input.contentType = InputField.ContentType.IntegerNumber;
        Text inputText = CreateText(inputObject.GetComponent<RectTransform>(), "Text", string.Empty, 27, font);
        Stretch(inputText.rectTransform, 6f);
        input.textComponent = inputText;

        int digit = 1;
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
            {
                string value = digit.ToString();
                CreateButton("Digit" + value, value, new Vector2(-86f + column * 86f, 52f - row * 62f),
                    () => Append(value), font);
                digit++;
            }

        CreateButton("Clear", "CLR", new Vector2(-86f, -145f), Clear, font);
        CreateButton("Digit0", "0", new Vector2(0f, -145f), () => Append("0"), font);
        CreateButton("Submit", "입력", new Vector2(86f, -145f), () => SubmitInput(), font);
        root.SetActive(false);
    }

    public string InputText => input != null ? input.text : string.Empty;
    public bool IsVisible => root != null && root.activeSelf;

    public void Refresh(bool visible, bool unlocked)
    {
        root.SetActive(visible && !dismissed && !unlocked);
        status.text = unlocked ? "잠금이 풀렸다" : "네 자리 숫자를 입력한다";
    }

    public void Open()
    {
        dismissed = false;
        Clear();
    }

    public void SetInput(string code)
    {
        input.text = code ?? string.Empty;
    }

    public Room2ActionResult Submit(string code)
    {
        Room2ActionResult result = submitCode(code ?? string.Empty);
        showMessage(result == Room2ActionResult.Success ? "잠금이 풀렸다." :
            result == Room2ActionResult.AlreadyComplete ? "이미 처리했다." :
            result == Room2ActionResult.MissingPrerequisite ? "아직 필요한 조건이 갖춰지지 않았다." :
            "맞지 않는다.");
        refreshRoom();
        return result;
    }

    public Room2ActionResult SubmitInput()
    {
        Room2ActionResult result = Submit(InputText);
        if (result == Room2ActionResult.Success)
            Dismiss(false);
        else
            Clear();
        return result;
    }

    private void Append(string value)
    {
        if (input.text.Length < 4)
            input.text += value;
    }

    public void ClearInput()
    {
        Clear();
    }

    public void Dismiss()
    {
        Dismiss(true);
    }

    private void Dismiss(bool clearMessage)
    {
        dismissed = true;
        Clear();
        if (clearMessage)
            showMessage(string.Empty);
        refreshRoom();
    }

    private void Clear()
    {
        input.text = string.Empty;
    }

    private void CreateDismissRegion(string name, float x, float y, float width, float height)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(root.transform, false);
        SetPixelRect(go.GetComponent<RectTransform>(), x, y, width, height);
        Image image = go.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, .01f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => { if (canProcessAction()) Dismiss(); });
    }

    private void CreateButton(string name, string label, Vector2 position, Action action, Font font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(panel.transform, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(82f, 52f);
        Image image = go.GetComponent<Image>();
        image.color = new Color(.14f, .11f, .09f, .96f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => { if (canProcessAction()) action(); });
        Text text = CreateText(rect, "Label", label, 21, font);
        Stretch(text.rectTransform, 4f);
    }

    private static Text CreateText(RectTransform parent, string name, string value, int size, Font font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static void SetPixelRect(RectTransform rect, float x, float y, float width, float height)
    {
        const float imageWidth = 1402f;
        const float imageHeight = 1122f;
        rect.anchorMin = new Vector2(x / imageWidth, 1f - (y + height) / imageHeight);
        rect.anchorMax = new Vector2((x + width) / imageWidth, 1f - y / imageHeight);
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

    private static void Stretch(RectTransform rect, float margin)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = new Vector2(margin, margin);
        rect.offsetMax = new Vector2(-margin, -margin);
    }
}
