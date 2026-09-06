using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Matches ROOM1's exit-confirmation presentation. Showing this never loads a scene.
public sealed class RoomExitOverlay : MonoBehaviour
{
    private GameObject panel;
    private RectTransform continueButton;
    private Action continueAction;
    private int shownFrame;
    public bool IsVisible => panel != null && panel.activeSelf;

    public void Initialize(int roomNumber, Action onContinue)
    {
        continueAction = onContinue;
        GameObject root = new GameObject("RoomExitCanvas", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80; // Shared countdown (90) and expiration (350) stay visible.
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1536f, 1024f);
        scaler.matchWidthOrHeight = .5f;
        root.AddComponent<GraphicRaycaster>();

        Image background = Image(root.transform, "RoomClearOverlay", new Color(.008f, .009f, .012f, .97f));
        panel = background.gameObject;
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.offsetMin = background.rectTransform.offsetMax = Vector2.zero;
        Font font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Noto Sans CJK KR", "Arial" }, 32);
        Label(background.transform, "ClearTitle", $"{roomNumber}번 방 탈출 성공", 58,
            new Color(.9f, .73f, .24f, 1f), new Vector2(.5f, .58f), new Vector2(900f, 120f), font);
        Label(background.transform, "ClearBody", "문이 열렸다.\n다음 방으로 이동할 수 있다.", 31,
            new Color(.9f, .88f, .82f, 1f), new Vector2(.5f, .46f), new Vector2(900f, 150f), font);
        Image button = Image(background.transform, "ContinueButton", new Color(.28f, .20f, .07f, .98f));
        continueButton = button.rectTransform;
        Place(continueButton, new Vector2(.5f, .30f), new Vector2(360f, 86f));
        Label(button.transform, "Label", $"{roomNumber + 1}번 방으로", 31, Color.white,
            new Vector2(.5f, .5f), new Vector2(344f, 70f), font);
        panel.SetActive(false);
    }

    public void Show()
    {
        if (IsVisible) return;
        InventoryManager.Instance?.CloseInventory();
        shownFrame = Time.frameCount;
        panel.SetActive(true);
    }

    public void Hide()
    {
        if (panel != null) panel.SetActive(false);
    }

    private void Update()
    {
        if (SceneEntryInputGuard.IsBlocked) return;
        if (!IsVisible || Time.frameCount <= shownFrame || Pointer.current == null ||
            RoomCountdownTimer.SharedRemainingSeconds <= 0f) return;
        if (InventoryManager.Instance != null &&
            (InventoryManager.Instance.ConsumedPointerDownThisFrame ||
             InventoryManager.Instance.IsPointerOverInventory(Pointer.current.position.ReadValue()))) return;
        if (Pointer.current.press.wasPressedThisFrame && RectTransformUtility.RectangleContainsScreenPoint(
            continueButton, Pointer.current.position.ReadValue()))
            continueAction?.Invoke();
    }

    private static Image Image(Transform parent, string name, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static void Label(Transform parent, string name, string value, int size, Color color,
        Vector2 anchor, Vector2 dimensions, Font font)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        Place(text.rectTransform, anchor, dimensions);
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = size;
    }
}
