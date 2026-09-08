using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class Room2PresentationLayers
{
    private readonly Room2GameController controller;
    private readonly Room2ImageLibrary library;
    private readonly GameObject hookObjectLayer;
    private readonly Text hookPlaceholderLabel;
    private readonly RawImage drawerOpenLayer;
    private readonly Image rightPhotoLayer;
    private readonly Text computerMemoText;
    private readonly GameObject drainedSinkPatch;
    private readonly GameObject sinkPhotosPatch;
    private readonly GameObject keypadUnlockedPatch;
    private readonly GameObject enlargerLoadedPlaceholderPatch;
    private readonly GameObject revealedMappingPatch;
    private readonly Text revealedMappingLabel;
    private bool drawerVisualOpen;

    public Room2PresentationLayers(
        RectTransform imageFrame,
        Font font,
        Room2GameController controller,
        Room2ImageLibrary library)
    {
        if (imageFrame == null) throw new ArgumentNullException(nameof(imageFrame));
        if (font == null) throw new ArgumentNullException(nameof(font));
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
        this.library = library;

        hookObjectLayer = CreateHookObjectLayer(imageFrame, font, out hookPlaceholderLabel);

        drawerOpenLayer = CreateRawImage(imageFrame, "DrawerOpenLayer");
        SetPixelRect(drawerOpenLayer.rectTransform, 922f, 665f, 480f, 320f);
        drawerOpenLayer.texture = library != null && library.computerAreaDrawerOpen != null
            ? library.computerAreaDrawerOpen.texture
            : null;
        drawerOpenLayer.uvRect = new Rect(750f / 1140f, 1f - 800f / 911f, 390f / 1140f, 260f / 911f);
        drawerOpenLayer.gameObject.SetActive(false);

        rightPhotoLayer = CreateImage(imageFrame, "RightPhotoLayer", Color.white);
        SetPixelRect(rightPhotoLayer.rectTransform, 1000f, 700f, 220f, 180f);
        rightPhotoLayer.preserveAspect = true;
        rightPhotoLayer.useSpriteMesh = true;
        rightPhotoLayer.sprite = library != null ? library.rightOldPhotoFragmentDrawerLayer : null;
        rightPhotoLayer.gameObject.SetActive(false);

        computerMemoText = CreateText(imageFrame, "ComputerMemoText",
            "① X가 죽었을 때 Y와 W 중 정확히 한 명만 살아 있었다.\n" +
            "② X와 Z는 연달아 죽지 않았다.\n" +
            "③ Y와 Z는 연달아 죽지 않았다.\n" +
            "④ W가 죽었을 때 X와 Y는 모두 살아 있었다.", font);
        SetPixelRect(computerMemoText.rectTransform, 270f, 150f, 610f, 350f);
        computerMemoText.fontSize = 26;
        computerMemoText.alignment = TextAnchor.MiddleLeft;
        computerMemoText.color = new Color(.92f, .95f, 1f, 1f);
        computerMemoText.lineSpacing = 1.2f;
        computerMemoText.gameObject.SetActive(false);
        drainedSinkPatch = CreatePatch(imageFrame, "DrainedSinkPatch", 325f, 730f, 360f, 82f, "물이 빠진 싱크대", font);
        sinkPhotosPatch = CreatePatch(imageFrame, "SinkPhotosPatch", 350f, 700f, 270f, 70f, "젖은 사진 네 장", font);
        keypadUnlockedPatch = CreatePatch(imageFrame, "KeypadUnlockedPatch", 760f, 382f, 190f, 52f, "해제됨", font);
        enlargerLoadedPlaceholderPatch = CreatePatch(imageFrame, "EnlargerLoadedPlaceholderPatch", 420f, 420f, 560f, 150f, "확대기에 사진을 올렸다\n아직 확대하지 않았다", font);
        revealedMappingPatch = CreatePatch(imageFrame, "RevealedMappingPatch", 515f, 470f, 370f, 120f, string.Empty, font);
        revealedMappingLabel = revealedMappingPatch.GetComponentInChildren<Text>();
    }

    public string ActiveMappingLabel { get; private set; }
    public bool IsHookLayerVisible => hookObjectLayer.activeSelf;
    public bool IsHookPlaceholderVisible => hookObjectLayer.activeSelf && library != null && library.oldMetalHook == null;
    public Sprite HookLayerSprite => hookObjectLayer.GetComponent<Image>().sprite;
    public bool IsDrawerLayerVisible => drawerVisualOpen && library != null && library.computerAreaDrawerOpen != null;
    public bool IsRightPhotoLayerVisible => rightPhotoLayer.gameObject.activeSelf;
    public Sprite RightPhotoLayerSprite => rightPhotoLayer.sprite;
    public bool IsComputerMemoLayerVisible => computerMemoText.gameObject.activeSelf;
    public string ComputerMemoText => computerMemoText.text;
    public bool IsSinkDrainedLayerVisible => drainedSinkPatch.activeSelf;
    public bool IsRevealedMappingLayerVisible => revealedMappingPatch.activeSelf;
    public bool IsEnlargerLoadedPlaceholderVisible => enlargerLoadedPlaceholderPatch.activeSelf;

    public void Refresh(Room2ViewSurface surface)
    {
        RefreshActiveMapping();
        RefreshHook(surface);
        drawerVisualOpen = surface == Room2ViewSurface.ComputerArea && controller.IsDrawerOpen;
        // The opened artwork is now the full background, not a mismatched rectangular patch.
        drawerOpenLayer.gameObject.SetActive(false);
        rightPhotoLayer.gameObject.SetActive(surface == Room2ViewSurface.ComputerArea && controller.IsDrawerOpen &&
            !controller.Rules.HasRightOldPhotoPiece && rightPhotoLayer.sprite != null);
        computerMemoText.gameObject.SetActive(surface == Room2ViewSurface.ComputerCloseup && controller.Rules.IsMemoAvailable);
        drainedSinkPatch.SetActive(surface == Room2ViewSurface.SinkCloseup && controller.Rules.IsSinkDrained &&
            (library == null || library.sinkCloseupDrained == null));
        sinkPhotosPatch.SetActive(surface == Room2ViewSurface.SinkCloseup && controller.Rules.IsSinkDrained &&
            !controller.Rules.AreSinkPhotosCollected &&
            (library == null || (library.sinkCloseupDrainedWithPhotos == null && library.sinkWetPhotosLayer == null)));
        keypadUnlockedPatch.SetActive(surface == Room2ViewSurface.DoorCloseup && controller.Rules.IsExitUnlocked);
        bool hasLoadedPhoto = controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto loadedPhoto);
        enlargerLoadedPlaceholderPatch.SetActive(surface == Room2ViewSurface.EnlargerReveal &&
            controller.EnlargerWorkspace.CanEnlarge &&
            (!hasLoadedPhoto || library == null || library.EnlargerLoadedPresentation(loadedPhoto) == null));
        bool hasPhotoSpecificResult = hasLoadedPhoto && library != null && library.EnlargerResultFor(loadedPhoto) != null;
        revealedMappingPatch.SetActive(surface == Room2ViewSurface.EnlargerReveal &&
            controller.EnlargerWorkspace.IsMagnified && !string.IsNullOrEmpty(ActiveMappingLabel) && !hasPhotoSpecificResult);
    }

    public void RefreshActiveMapping()
    {
        if (controller.EnlargerWorkspace.IsMagnified &&
            controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo) &&
            controller.Rules.TryGetPhotoReveal(photo, out Room2PhotoReveal reveal))
            ActiveMappingLabel = reveal.HiddenMark + "=" + reveal.VisibleNumber;
        else
            ActiveMappingLabel = string.Empty;
        revealedMappingLabel.text = ActiveMappingLabel;
    }

    private void RefreshHook(Room2ViewSurface surface)
    {
        bool visible = surface == Room2ViewSurface.Overview && !controller.Rules.HasHook;
        hookObjectLayer.SetActive(visible);
        Image layer = hookObjectLayer.GetComponent<Image>();
        Sprite hookSprite = library != null ? library.oldMetalHook : null;
        layer.sprite = hookSprite;
        layer.color = hookSprite != null ? Color.white : new Color(.09f, .075f, .055f, .88f);
        hookPlaceholderLabel.gameObject.SetActive(hookSprite == null);
    }

    private static GameObject CreateHookObjectLayer(RectTransform parent, Font font, out Text placeholderLabel)
    {
        Image layer = CreateImage(parent, "OldMetalHookObject", new Color(.09f, .075f, .055f, .88f));
        SetPixelRect(layer.rectTransform, 760f, 925f, 320f, 115f);
        placeholderLabel = CreateText(layer.rectTransform, "Label", "낡은 금속 고리", font);
        Stretch(placeholderLabel.rectTransform, 4f);
        layer.gameObject.SetActive(false);
        return layer.gameObject;
    }

    private static GameObject CreatePatch(RectTransform parent, string name, float x, float y, float width, float height, string label, Font font)
    {
        Image patch = CreateImage(parent, name, new Color(.03f, .02f, .018f, .72f));
        SetPixelRect(patch.rectTransform, x, y, width, height);
        Text text = CreateText(patch.rectTransform, "Label", label, font);
        Stretch(text.rectTransform, 4f);
        patch.gameObject.SetActive(false);
        return patch.gameObject;
    }

    private static Image CreateImage(RectTransform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static RawImage CreateRawImage(RectTransform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(parent, false);
        RawImage image = go.GetComponent<RawImage>();
        image.color = Color.white;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateText(RectTransform parent, string name, string value, Font font)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = 22;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(.95f, .78f, .42f, 1f);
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
