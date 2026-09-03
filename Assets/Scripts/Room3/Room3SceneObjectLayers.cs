using System;
using UnityEngine;
using UnityEngine.UI;

internal interface IRoom3SceneObjectLayerState
{
    Room3ViewSurface CurrentSurface { get; }
    Room3Rules Rules { get; }
    Room3ImageLibrary Library { get; }
}

internal sealed class Room3SceneObjectLayers
{
    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;

    private readonly IRoom3SceneObjectLayerState state;
    private readonly SceneObjectLayer tissueField;
    private readonly SceneObjectLayer noticeField;
    private readonly SceneObjectLayer mirrorState;

    public Room3SceneObjectLayers(RectTransform parent, Font font, IRoom3SceneObjectLayerState state)
    {
        if (parent == null)
            throw new ArgumentNullException(nameof(parent));
        if (font == null)
            throw new ArgumentNullException(nameof(font));

        this.state = state ?? throw new ArgumentNullException(nameof(state));
        tissueField = SceneObjectLayer.Create(parent, "TissueFieldLayer", 900f, 470f, 160f, 105f, "깨끗한 휴지", font);
        noticeField = SceneObjectLayer.Create(parent, "NoticeFieldLayer", 260f, 430f, 380f, 230f, "접힌 학생 안내문", font);
        mirrorState = SceneObjectLayer.Create(parent, "MirrorStateLayer", 468f, 132f, 600f, 560f, "먼지가 낀 거울", font);
    }

    public bool IsTissueFieldVisible => tissueField.IsVisible;
    public bool IsTissueUsingUnsuitableRawSprite => tissueField.HasSprite(state.Library != null ? state.Library.tissueRawWhiteBackgroundReference : null);
    public bool IsMirrorDirtyPlaceholderVisible => state.CurrentSurface == Room3ViewSurface.Mirror && mirrorState.IsPlaceholderVisible && Rules != null && !Rules.IsMirrorCleaned;
    public bool IsMirrorCleanedPlaceholderVisible => state.CurrentSurface == Room3ViewSurface.Mirror && mirrorState.IsPlaceholderVisible && Rules != null && Rules.IsMirrorCleaned;

    private Room3Rules Rules => state.Rules;

    public void Refresh()
    {
        Room3Rules rules = Rules;
        Room3ImageLibrary library = state.Library;
        if (rules == null)
        {
            tissueField.Refresh(false, null, Color.clear);
            noticeField.Refresh(false, null, Color.clear);
            mirrorState.Refresh(false, null, Color.clear);
            return;
        }

        tissueField.Refresh(
            state.CurrentSurface == Room3ViewSurface.CoffeeTable && !rules.IsTissueAcquired,
            null,
            new Color(.94f, .90f, .76f, .82f));

        noticeField.Refresh(
            state.CurrentSurface == Room3ViewSurface.RightWall && rules.IsDrawerUnlocked && !rules.IsNoticeAcquired,
            null,
            new Color(.18f, .15f, .10f, .82f));

        bool mirrorCleaned = rules.IsMirrorCleaned;
        bool hasCleanMirrorArt = mirrorCleaned && library != null && library.cleanMirror != null;
        mirrorState.SetLabel(mirrorCleaned ? "닦인 거울" : "먼지가 낀 거울");
        mirrorState.Refresh(
            state.CurrentSurface == Room3ViewSurface.Mirror && !hasCleanMirrorArt,
            null,
            mirrorCleaned ? new Color(.10f, .14f, .16f, .78f) : new Color(.08f, .07f, .055f, .82f));
    }

    private readonly struct SceneObjectLayer
    {
        private readonly Image image;
        private readonly Text placeholderLabel;

        private SceneObjectLayer(Image image, Text placeholderLabel)
        {
            this.image = image;
            this.placeholderLabel = placeholderLabel;
        }

        public bool IsVisible => (image != null && image.gameObject.activeSelf) || IsPlaceholderVisible;

        public bool IsPlaceholderVisible => placeholderLabel != null && placeholderLabel.transform.parent != null &&
            placeholderLabel.transform.parent.gameObject.activeSelf;

        public static SceneObjectLayer Create(RectTransform parent, string name, float x, float y, float width, float height, string label, Font font)
        {
            Image image = CreateImage(parent, name, Color.white, false);
            Stretch(image.rectTransform);
            image.gameObject.SetActive(false);

            Image placeholder = CreateImage(parent, name + "Placeholder", new Color(.11f, .075f, .035f, .72f), false);
            SetPixelRect(placeholder.rectTransform, x, y, width, height);
            Text placeholderLabel = CreateText(placeholder.rectTransform, "Label", label, 21, TextAnchor.MiddleCenter,
                new Color(.98f, .86f, .46f, 1f), font);
            Stretch(placeholderLabel.rectTransform, 4f);
            placeholder.gameObject.SetActive(false);
            return new SceneObjectLayer(image, placeholderLabel);
        }

        public void SetLabel(string value)
        {
            if (placeholderLabel != null)
                placeholderLabel.text = value;
        }

        public bool HasSprite(Sprite sprite)
        {
            return image != null && sprite != null && ReferenceEquals(image.sprite, sprite);
        }

        public void Refresh(bool visible, Sprite sprite, Color placeholderColor)
        {
            if (image == null)
                return;

            image.sprite = sprite;
            image.color = Color.white;
            image.gameObject.SetActive(visible && sprite != null);
            if (placeholderLabel != null && placeholderLabel.transform.parent != null)
            {
                Image placeholder = placeholderLabel.transform.parent.GetComponent<Image>();
                if (placeholder != null)
                    placeholder.color = placeholderColor;
                placeholderLabel.transform.parent.gameObject.SetActive(visible && sprite == null);
            }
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
}
