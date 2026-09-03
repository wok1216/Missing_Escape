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
            hintText.text = GetContextHint(surface);
    }

    public string GetDefaultHint(Room3ViewSurface surface)
    {
        switch (surface)
        {
            case Room3ViewSurface.Overview: return "살펴볼 곳을 고르자.";
            case Room3ViewSurface.LeftWall: return "액자와 소파가 놓인 벽이다.";
            case Room3ViewSurface.CenterWall: return "글자판과 잠긴 장식장이 보인다.";
            case Room3ViewSurface.RightWall: return "TV장과 서랍, 달력이 보인다.";
            case Room3ViewSurface.CoffeeTable: return "잡지와 작은 물건들이 놓여 있다.";
            case Room3ViewSurface.LetterBoard: return "고정된 A 뒤의 빈칸을 알맞은 순서로 채우자.";
            case Room3ViewSurface.CabinetLock: return "다섯 칸을 각각 앞뒤 버튼으로 돌릴 수 있다.";
            case Room3ViewSurface.ActivityAlbum: return "장식장 안에서 꺼낸 낡은 활동 앨범이다.";
            case Room3ViewSurface.DirectionLock: return "다섯 칸을 각각 앞뒤 버튼으로 돌릴 수 있다.";
            case Room3ViewSurface.InterviewNotice: return "작성일과 실제 면담일이 구분되어 적혀 있다.";
            case Room3ViewSurface.Mirror:
                return controller != null && controller.Rules.IsMirrorCleaned
                    ? "닦인 거울 표면을 자세히 확인할 수 있다."
                    : "거울은 먼지와 얼룩에 가려져 있다.";
            case Room3ViewSurface.Calendar: return "연/월/일을 각각 조정할 수 있다.";
            case Room3ViewSurface.ExitDoor: return "문에는 날짜를 이용한 공식만 적혀 있다.";
            default: return string.Empty;
        }
    }

    public bool IsCenterWallUsingUnlockedCabinetArt(Room3ViewSurface surface)
    {
        Room3ImageLibrary library = Library;
        return surface == Room3ViewSurface.CenterWall && controller != null && controller.Rules.IsCabinetUnlocked &&
            library != null && library.cabinetOpen != null && CurrentBackgroundSprite == library.cabinetOpen;
    }

    public bool IsActivityAlbumUsingPhotoPlacedArt(Room3ViewSurface surface)
    {
        Room3ImageLibrary library = Library;
        return surface == Room3ViewSurface.ActivityAlbum && controller != null && controller.Rules.IsCombinedPhotoPlaced &&
            library != null && library.activityAlbumPhotoPlaced != null && CurrentBackgroundSprite == library.activityAlbumPhotoPlaced;
    }

    public bool IsRightWallUsingDrawerOpenArt(Room3ViewSurface surface)
    {
        Room3ImageLibrary library = Library;
        return surface == Room3ViewSurface.RightWall && controller != null && controller.Rules.IsDrawerUnlocked &&
            library != null && library.drawerOpen != null && CurrentBackgroundSprite == library.drawerOpen;
    }

    private string GetContextHint(Room3ViewSurface surface)
    {
        return surface == Room3ViewSurface.ActivityAlbum && controller != null && controller.Rules.IsAlbumInspected
            ? "확인한 활동 기록과 빈 사진 자리를 다시 살펴볼 수 있다."
            : GetDefaultHint(surface);
    }

    private Sprite SelectBackground(Room3ViewSurface surface)
    {
        Room3ImageLibrary library = Library;
        if (surface == Room3ViewSurface.CenterWall && controller != null && controller.Rules.IsCabinetUnlocked && library != null)
            return library.cabinetOpen;
        if (surface == Room3ViewSurface.CabinetLock && library != null)
            return library.cabinetLetterLockBlank;
        if (surface == Room3ViewSurface.DirectionLock && library != null)
            return library.directionLockBlank;
        if (surface == Room3ViewSurface.InterviewNotice && library != null)
            return library.studentInterviewNotice;
        if (surface == Room3ViewSurface.Mirror && controller != null && controller.Rules.IsMirrorCleaned && library != null)
            return library.cleanMirror;
        if (surface == Room3ViewSurface.ActivityAlbum && library != null)
            return controller != null && controller.Rules.IsCombinedPhotoPlaced ? library.activityAlbumPhotoPlaced : library.activityAlbumEmpty;
        if (surface == Room3ViewSurface.LeftWall && library != null && library.leftWallWithoutInteractables != null)
            return library.leftWallWithoutInteractables;
        if (surface == Room3ViewSurface.RightWall && controller != null && library != null &&
            controller.Rules.IsDrawerUnlocked && library.drawerOpen != null)
            return library.drawerOpen;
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
