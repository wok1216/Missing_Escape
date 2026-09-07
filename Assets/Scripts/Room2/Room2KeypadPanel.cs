using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class Room2KeypadPanel
{
    private readonly Func<string, Room2ActionResult> submitCode;
    private readonly Action<string> showMessage;
    private readonly Action refreshRoom;
    private readonly Action unlocked;
    private readonly GameObject root;
    private readonly GameObject panel;
    private readonly InputField input;
    private readonly Text status;
    private bool dismissed;
    private bool unlockedState;

    public Room2KeypadPanel(
        RectTransform parent,
        Font font,
        Func<string, Room2ActionResult> submitCode,
        Action<string> showMessage,
        Action refreshRoom,
        Action unlocked)
    {
        if (parent == null) throw new ArgumentNullException(nameof(parent));
        if (font == null) throw new ArgumentNullException(nameof(font));
        this.submitCode = submitCode ?? throw new ArgumentNullException(nameof(submitCode));
        this.showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
        this.refreshRoom = refreshRoom ?? throw new ArgumentNullException(nameof(refreshRoom));
        this.unlocked = unlocked ?? throw new ArgumentNullException(nameof(unlocked));

        root = new GameObject("KeypadEntry", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        root.transform.SetParent(parent, false);
        Stretch(root.GetComponent<RectTransform>(), 0f);
        Canvas keypadCanvas = root.GetComponent<Canvas>();
        keypadCanvas.overrideSorting = true;
        keypadCanvas.sortingOrder = 110;

        CreateDismissRegion("DismissLeft", 0f, 0f, 344f, 1122f);
        CreateDismissRegion("DismissRight", 1058f, 0f, 344f, 1122f);

        panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform, false);
        Stretch(panel.GetComponent<RectTransform>(), 0f);

        status = CreateText(panel.transform as RectTransform, "Status", string.Empty, 20, font);
        SetPixelRect(status.rectTransform, 501f, 210f, 400f, 48f);

        GameObject inputObject = new GameObject("CodeInput", typeof(RectTransform), typeof(Image), typeof(InputField));
        inputObject.transform.SetParent(panel.transform, false);
        // Original 343x534 art is aspect-fitted into 1402x1122. Its display interior
        // (104,54)-(231,90) maps here; use the artwork's red glass, not a larger red overlay.
        SetPixelRect(inputObject.GetComponent<RectTransform>(), 559.2f, 113.5f, 266.8f, 75.6f);
        inputObject.GetComponent<Image>().color = Color.clear;
        input = inputObject.GetComponent<InputField>();
        input.characterLimit = 4;
        input.contentType = InputField.ContentType.IntegerNumber;
        Text inputText = CreateText(inputObject.GetComponent<RectTransform>(), "Text", string.Empty, 32, font);
        Stretch(inputText.rectTransform, 8f);
        input.textComponent = inputText;
        Text placeholder = CreateText(inputObject.GetComponent<RectTransform>(), "Placeholder", "----", 32, font);
        placeholder.color = new Color(1f, .65f, .55f, .72f);
        Stretch(placeholder.rectTransform, 8f);
        input.placeholder = placeholder;

        float[] columns = { 447f, 621f, 797f };
        float[] rows = { 333f, 499f, 665f };
        int digit = 1;
        for (int row = 0; row < rows.Length; row++)
            for (int column = 0; column < columns.Length; column++)
            {
                string value = digit.ToString();
                CreateButton("Hotspot_Keypad_Digit" + value, columns[column], rows[row], 145f, 138f, () => Append(value));
                digit++;
            }

        CreateButton("Hotspot_Keypad_Clear", 447f, 835f, 145f, 144f, Clear);
        CreateButton("Hotspot_Keypad_Digit0", 621f, 835f, 145f, 144f, () => Append("0"));
        CreateButton("Hotspot_Keypad_Submit", 797f, 835f, 145f, 144f, () => SubmitInput());
        root.SetActive(false);
    }

    public string InputText => input != null ? input.text : string.Empty;
    public bool IsVisible => root != null && root.activeSelf;

    public void Refresh(bool visible, bool unlocked)
    {
        unlockedState = unlocked;
        root.SetActive(visible && !dismissed);
        status.text = unlocked ? "잠금이 풀렸다" : "네 자리 숫자를 입력한다";
        input.interactable = !unlocked;
        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
            button.interactable = !unlocked;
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
        if (result == Room2ActionResult.Success)
            unlocked();
        refreshRoom();
        return result;
    }

    public Room2ActionResult SubmitInput()
    {
        Room2ActionResult result = Submit(InputText);
        if (result != Room2ActionResult.Success)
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
        if (unlockedState)
            return;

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
        button.onClick.AddListener(Dismiss);
    }

    private void CreateButton(string name, float x, float y, float width, float height, Action action)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(panel.transform, false);
        SetPixelRect(go.GetComponent<RectTransform>(), x, y, width, height);
        Image image = go.GetComponent<Image>();
        image.color = new Color(.45f, .12f, .05f, .01f);
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action());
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

    private static void Stretch(RectTransform rect, float margin)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = new Vector2(margin, margin);
        rect.offsetMax = new Vector2(-margin, -margin);
    }
}
