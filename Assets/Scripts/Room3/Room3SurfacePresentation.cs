using System;
using UnityEngine;
using UnityEngine.UI;

internal interface IRoom3LetterBoardSpriteProvider
{
    Sprite GetBoardSprite();
}

internal sealed class Room3SurfacePresentation
{
    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;

    private readonly Func<Room3ImageLibrary> libraryProvider;
    private readonly Room3GameController controller;
    private readonly IRoom3LetterBoardSpriteProvider boardSpriteProvider;
    private readonly Image background;
    private readonly Image placeholderPanel;
    private readonly Text placeholderPanelLabel;
    private readonly Text title;
    private readonly Text hintText;

    public Room3SurfacePresentation(
        RectTransform imageFrame,
        Font font,
        Room3GameController controller,
        Func<Room3ImageLibrary> libraryProvider,
        IRoom3LetterBoardSpriteProvider boardSpriteProvider)
    {
        if (imageFrame == null)
            throw new ArgumentNullException(nameof(imageFrame));
        if (font == null)
            throw new ArgumentNullException(nameof(font));

        this.controller = controller;
        this.libraryProvider = libraryProvider ?? throw new ArgumentNullException(nameof(libraryProvider));
        this.boardSpriteProvider = boardSpriteProvider;

        background = CreateImage(imageFrame, "RoomImage", new Color(.028f, .025f, .032f, 1f), false);
        Stretch(background.rectTransform);

        placeholderPanel = CreateImage(imageFrame, "NullArtPlaceholder", new Color(.015f, .014f, .019f, .74f), false);
        SetPixelRect(placeholderPanel.rectTransform, 398f, 330f, 740f, 260f);
        placeholderPanelLabel = CreateText(placeholderPanel.rectTransform, "Label", "임시 배경 placeholder", 34,
            TextAnchor.MiddleCenter, new Color(.94f, .78f, .42f, 1f), font);
        Stretch(placeholderPanelLabel.rectTransform, 8f);

        title = CreateText(imageFrame, "ScreenTitle", string.Empty, 31, TextAnchor.MiddleCenter,
            new Color(.94f, .9f, .78f, 1f), font);
        SetPixelRect(title.rectTransform, 460f, 22f, 616f, 62f);
        title.gameObject.SetActive(false);
        hintText = CreateText(imageFrame, "ContextHint", string.Empty, 23, TextAnchor.MiddleCenter,
            new Color(.86f, .82f, .72f, 1f), font);
        SetPixelRect(hintText.rectTransform, 250f, 930f, 1036f, 46f);
    }

    public Text HintText => hintText;
    public Sprite CurrentBackgroundSprite => background != null ? background.sprite : null;
    public bool IsPlaceholderVisible => placeholderPanel != null && placeholderPanel.gameObject.activeSelf;

    public void Refresh(Room3ViewSurface surface)
    {
        Sprite sprite = SelectBackground(surface);
        background.sprite = sprite;
        background.color = sprite != null ? Color.white : new Color(.028f, .025f, .032f, 1f);
        background.preserveAspect = sprite != null;

        if (placeholderPanel != null)
            placeholderPanel.gameObject.SetActive(sprite == null);
        if (placeholderPanelLabel != null)
            placeholderPanelLabel.text = surface == Room3ViewSurface.LetterBoard ? "중앙 글자판 임시 placeholder" : "임시 배경 placeholder";
        if (title != null)
            title.text = GetTitle(surface);
        if (hintText != null)
        {
            hintText.text = string.Empty;
            hintText.gameObject.SetActive(false);
        }
    }

    public string GetDefaultHint(Room3ViewSurface surface)
    {
        return string.Empty;
    }

    public bool IsCenterWallUsingUnlockedCabinetArt(Room3ViewSurface surface)
    {
        return false;
    }

    public bool IsActivityAlbumUsingPhotoPlacedArt(Room3ViewSurface surface)
    {
        Room3ImageLibrary library = Library;
        return surface == Room3ViewSurface.ActivityAlbum && controller != null && controller.Rules.IsCombinedPhotoPlaced &&
            library != null && library.activityAlbumPhotoPlaced != null && CurrentBackgroundSprite == library.activityAlbumPhotoPlaced;
    }

    public bool IsRightWallUsingDrawerOpenArt(Room3ViewSurface surface)
    {
        return false;
    }

    private string GetContextHint(Room3ViewSurface surface)
    {
        return string.Empty;
    }

    private Sprite SelectBackground(Room3ViewSurface surface)
    {
        Room3ImageLibrary library = Library;
        if (surface == Room3ViewSurface.CabinetLock && library != null)
            return library.cabinetLetterLockBlank;
        if (surface == Room3ViewSurface.DirectionLock && library != null)
        {
            if (controller != null && controller.Rules.IsDrawerOpen)
            {
                Sprite drawerCloseup = library.DrawerCloseupFor(controller.Rules.IsNoticeAcquired);
                if (drawerCloseup != null)
                    return drawerCloseup;
            }
            return library.directionLockBlank;
        }
        if (surface == Room3ViewSurface.InterviewNotice && library != null)
            return library.studentInterviewNotice;
        if (surface == Room3ViewSurface.Mirror && controller != null && controller.Rules.IsMirrorCleaned && library != null)
            return library.cleanMirror;
        if (surface == Room3ViewSurface.ActivityAlbum && library != null)
            return controller != null && controller.Rules.IsCombinedPhotoPlaced ? library.activityAlbumPhotoPlaced : library.activityAlbumEmpty;
        if (surface == Room3ViewSurface.LeftWall && library != null && library.leftWallWithoutInteractables != null)
            return library.leftWallWithoutInteractables;
        if (surface == Room3ViewSurface.RightWall && controller != null && library != null &&
            controller.Rules.IsSourceOpened(Room3LetterSource.TvCabinetCompartment) && library.rightWallTvCabinetOpen != null)
            return library.rightWallTvCabinetOpen;
        if (surface == Room3ViewSurface.LetterBoard)
            return boardSpriteProvider != null ? boardSpriteProvider.GetBoardSprite() : null;
        if (surface == Room3ViewSurface.Calendar && library != null)
            return library.calendarBlank;
        return library != null ? library.BaseSurfaceFor(surface) : null;
    }

    private Room3ImageLibrary Library => libraryProvider();

    private static string GetTitle(Room3ViewSurface surface)
    {
        switch (surface)
        {
            case Room3ViewSurface.Overview: return "3번 방 · 학생회실";
            case Room3ViewSurface.LeftWall: return "왼쪽 벽";
            case Room3ViewSurface.CenterWall: return "가운데 벽";
            case Room3ViewSurface.RightWall: return "오른쪽 벽";
            case Room3ViewSurface.CoffeeTable: return "커피 테이블";
            case Room3ViewSurface.LetterBoard: return "중앙 글자판";
            case Room3ViewSurface.CabinetLock: return "장식장 자물쇠";
            case Room3ViewSurface.ActivityAlbum: return "활동 앨범";
            case Room3ViewSurface.DirectionLock: return "서랍 방향 자물쇠";
            case Room3ViewSurface.InterviewNotice: return "학생 면담 통지서";
            case Room3ViewSurface.Mirror: return "거울";
            case Room3ViewSurface.Calendar: return "달력";
            case Room3ViewSurface.ExitDoor: return "출구 문";
            default: return string.Empty;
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
