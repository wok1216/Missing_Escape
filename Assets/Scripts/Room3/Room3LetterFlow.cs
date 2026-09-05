using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class Room3LetterFlow
{
    private readonly Room3GameController controller;
    private readonly Func<Room3ImageLibrary> getLibrary;
    private readonly FieldChoiceModal fieldChoiceModal;
    private readonly Action<string> showMessage;
    private readonly Action closeFieldModal;
    private readonly Action refreshView;
    private readonly Action refreshHotspots;
    private LetterLayer pictureFrameLayer;
    private LetterLayer sofaCushionLayer;
    private LetterLayer tvCabinetLayer;
    private LetterLayer magazineLayer;
    private LetterLayer letterLLayer;
    private LetterLayer letterBLayer;
    private LetterLayer letterULayer;
    private LetterLayer letterMLayer;

    public Room3LetterFlow(
        Room3GameController controller,
        Func<Room3ImageLibrary> getLibrary,
        FieldChoiceModal fieldChoiceModal,
        Action<string> showMessage,
        Action closeFieldModal,
        Action refreshView,
        Action refreshHotspots)
    {
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
        this.getLibrary = getLibrary ?? throw new ArgumentNullException(nameof(getLibrary));
        this.fieldChoiceModal = fieldChoiceModal ?? throw new ArgumentNullException(nameof(fieldChoiceModal));
        this.showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
        this.closeFieldModal = closeFieldModal ?? throw new ArgumentNullException(nameof(closeFieldModal));
        this.refreshView = refreshView ?? throw new ArgumentNullException(nameof(refreshView));
        this.refreshHotspots = refreshHotspots ?? throw new ArgumentNullException(nameof(refreshHotspots));
    }

    public void BindSourceLayers(
        Image pictureFrameImage, Text pictureFrameLabel,
        Image sofaCushionImage, Text sofaCushionLabel,
        Image tvCabinetImage, Text tvCabinetLabel,
        Image magazineImage, Text magazineLabel)
    {
        pictureFrameLayer = new LetterLayer(pictureFrameImage, pictureFrameLabel);
        sofaCushionLayer = new LetterLayer(sofaCushionImage, sofaCushionLabel);
        tvCabinetLayer = new LetterLayer(tvCabinetImage, tvCabinetLabel);
        magazineLayer = new LetterLayer(magazineImage, magazineLabel);
    }

    public void BindLetterLayers(
        Image letterLImage, Text letterLLabel,
        Image letterBImage, Text letterBLabel,
        Image letterUImage, Text letterULabel,
        Image letterMImage, Text letterMLabel)
    {
        letterLLayer = new LetterLayer(letterLImage, letterLLabel);
        letterBLayer = new LetterLayer(letterBImage, letterBLabel);
        letterULayer = new LetterLayer(letterUImage, letterULabel);
        letterMLayer = new LetterLayer(letterMImage, letterMLabel);
    }

    public void OpenSourceModal(Room3LetterSource source)
    {
        Room3BoardLetter letter = controller.Rules.GetLetterForSource(source);
        if (controller.Rules.IsSourceOpened(source))
        {
            fieldChoiceModal.BindTwoActions(GetSourceTitle(source), "이미 움직여 둔 곳이다.",
                "확인한다", () => { showMessage(GetInspectSourceMessage(source)); closeFieldModal(); },
                "취소", closeFieldModal);
        }
        else
        {
            fieldChoiceModal.Bind(GetSourceTitle(source), "무언가 숨겨져 있을지도 모른다.",
                "확인한다", () => { showMessage(GetInspectSourceMessage(source)); closeFieldModal(); },
                GetSourceActionLabel(source), () => { Room3ActionResult result = controller.OpenLetterSource(source); ShowSourceActionResult(source, letter, result); closeFieldModal(); if (result == Room3ActionResult.Success) AnimateOpenedSource(source); refreshView(); },
                "취소", closeFieldModal);
        }
        fieldChoiceModal.Open();
        refreshHotspots();
    }

    public void OpenLetterModal(Room3LetterSource source)
    {
        Room3BoardLetter letter = controller.Rules.GetLetterForSource(source);
        fieldChoiceModal.Bind("글자 " + letter, "작은 글자 조각이 드러나 있다.",
            "확인한다", () => { showMessage("글자 " + letter + " 조각이다."); closeFieldModal(); },
            "획득한다", () => { Room3ControllerActionResult result = controller.AcquireLetter(source); ShowAcquireResult(letter, result); closeFieldModal(); refreshView(); },
            "취소", closeFieldModal);
        fieldChoiceModal.Open();
        refreshHotspots();
    }

    public void RefreshLayers(Room3ViewSurface currentSurface)
    {
        Room3ImageLibrary library = getLibrary();
        bool frameOpened = controller.Rules.IsSourceOpened(Room3LetterSource.PictureFrame);
        bool cushionOpened = controller.Rules.IsSourceOpened(Room3LetterSource.SofaCushion);
        bool tvOpened = controller.Rules.IsSourceOpened(Room3LetterSource.TvCabinetCompartment);
        bool magazineOpened = controller.Rules.IsSourceOpened(Room3LetterSource.CoffeeTableMagazine);

        pictureFrameLayer.SetLabel(frameOpened ? "옮겨진 액자" : "액자");
        sofaCushionLayer.SetLabel(cushionOpened ? "치운 소파 쿠션" : "소파 쿠션");
        tvCabinetLayer.SetLabel("열린 TV장");
        magazineLayer.SetLabel(magazineOpened ? "옮겨진 잡지" : "잡지");

        pictureFrameLayer.Refresh(currentSurface == Room3ViewSurface.LeftWall, library != null ? library.pictureFrameLayer : null, new Color(.10f, .075f, .045f, .72f));
        pictureFrameLayer.SetStablePose(frameOpened ? -180f : 0f, frameOpened ? 20f : 0f, frameOpened ? -4f : 0f);
        sofaCushionLayer.Refresh(currentSurface == Room3ViewSurface.LeftWall, library != null ? library.blueCushionLayer : null, new Color(.045f, .08f, .16f, .72f));
        sofaCushionLayer.SetStablePose(cushionOpened ? -150f : 0f, cushionOpened ? 40f : 0f, cushionOpened ? -4f : 0f);
        tvCabinetLayer.Refresh(currentSurface == Room3ViewSurface.RightWall && tvOpened && (library == null || library.rightWallTvCabinetOpen == null), null, new Color(.10f, .075f, .045f, .72f));
        magazineLayer.Refresh(currentSurface == Room3ViewSurface.CoffeeTable, library != null ? library.magazineLayer : null, new Color(.10f, .075f, .045f, .72f));
        magazineLayer.SetStablePose(0f, magazineOpened ? -240f : 0f, magazineOpened ? -4f : 0f);
        letterLLayer.Refresh(currentSurface == Room3ViewSurface.LeftWall && IsCollectibleLetterVisible(Room3LetterSource.PictureFrame), library != null ? library.letterLLayer : null, new Color(.13f, .11f, .02f, .86f));
        letterBLayer.Refresh(currentSurface == Room3ViewSurface.RightWall && IsCollectibleLetterVisible(Room3LetterSource.TvCabinetCompartment), library != null ? library.letterBLayer : null, new Color(.13f, .11f, .02f, .86f));
        letterULayer.Refresh(currentSurface == Room3ViewSurface.LeftWall && IsCollectibleLetterVisible(Room3LetterSource.SofaCushion), library != null ? library.letterULayer : null, new Color(.13f, .11f, .02f, .86f));
        letterMLayer.Refresh(currentSurface == Room3ViewSurface.CoffeeTable && IsCollectibleLetterVisible(Room3LetterSource.CoffeeTableMagazine), library != null ? library.letterMLayer : null, new Color(.13f, .11f, .02f, .86f));
    }

    public bool IsSourceLayerVisible(Room3LetterSource source)
    {
        return LayerForSource(source).IsVisible;
    }

    public bool IsLetterLayerVisible(Room3BoardLetter letter)
    {
        return LayerForLetter(letter).IsVisible;
    }

    public Rect GetSourceLayerPixelRect(Room3LetterSource source)
    {
        return LayerForSource(source).PixelRect;
    }

    public Rect GetSourceLayerTargetPixelRect(Room3LetterSource source)
    {
        return LayerForSource(source).TargetPixelRect;
    }

    public Rect GetLetterLayerPixelRect(Room3BoardLetter letter)
    {
        return LayerForLetter(letter).PixelRect;
    }

    public float GetSourceLayerRotationZ(Room3LetterSource source)
    {
        return LayerForSource(source).RotationZ;
    }

    public float GetSourceLayerTargetRotationZ(Room3LetterSource source)
    {
        return LayerForSource(source).TargetRotationZ;
    }

    public void Update(float deltaTime)
    {
        pictureFrameLayer.Update(deltaTime);
        sofaCushionLayer.Update(deltaTime);
        magazineLayer.Update(deltaTime);
    }

    public Sprite GetBoardSprite()
    {
        Room3ImageLibrary library = getLibrary();
        if (library == null)
            return null;

        switch (controller.Rules.BoardNextLetterIndex)
        {
            case 0: return library.letterBoardA;
            case 1: return library.letterBoardAL;
            case 2: return library.letterBoardALB;
            case 3: return library.letterBoardALBU;
            default: return library.letterBoardALBUM;
        }
    }

    public string GetBoardProgressText()
    {
        if (controller.Rules.IsBoardComplete)
            return "ALBUM";
        string text = "A";
        if (controller.Rules.IsLetterFixed(Room3BoardLetter.L)) text += "L";
        if (controller.Rules.IsLetterFixed(Room3BoardLetter.B)) text += "B";
        if (controller.Rules.IsLetterFixed(Room3BoardLetter.U)) text += "U";
        if (controller.Rules.IsLetterFixed(Room3BoardLetter.M)) text += "M";
        return text;
    }

    public bool IsCollectibleLetterVisible(Room3LetterSource source)
    {
        Room3BoardLetter letter = controller.Rules.GetLetterForSource(source);
        return controller.Rules.IsLetterRevealed(letter) && !controller.Rules.WasLetterAcquired(letter) && !controller.Rules.IsLetterFixed(letter);
    }

    private void AnimateOpenedSource(Room3LetterSource source)
    {
        switch (source)
        {
            case Room3LetterSource.PictureFrame:
                pictureFrameLayer.AnimatePoseTo(-180f, 20f, -4f, .2f);
                break;
            case Room3LetterSource.SofaCushion:
                sofaCushionLayer.AnimatePoseTo(-150f, 40f, -4f, .2f);
                break;
            case Room3LetterSource.CoffeeTableMagazine:
                magazineLayer.AnimatePoseTo(0f, -240f, -4f, .2f);
                break;
        }
    }

    private void ShowSourceActionResult(Room3LetterSource source, Room3BoardLetter letter, Room3ActionResult result)
    {
        if (result == Room3ActionResult.Success)
            showMessage(GetSourceActionMessage(source) + " 글자 " + letter + "가 드러났다.");
        else if (result == Room3ActionResult.AlreadyComplete)
            showMessage("이미 확인한 곳이다.");
        else
            showMessage("지금은 처리할 수 없다.");
    }

    private void ShowAcquireResult(Room3BoardLetter letter, Room3ControllerActionResult result)
    {
        if (result == Room3ControllerActionResult.Success)
            showMessage("글자 " + letter + "를 획득했다.");
        else if (result == Room3ControllerActionResult.AlreadyComplete)
            showMessage("이미 챙긴 글자다.");
        else if (result == Room3ControllerActionResult.InventoryRejected)
            showMessage("지금은 인벤토리에 넣을 수 없다.");
        else
            showMessage("아직 획득할 수 없다.");
    }

    private LetterLayer LayerForSource(Room3LetterSource source)
    {
        switch (source)
        {
            case Room3LetterSource.PictureFrame: return pictureFrameLayer;
            case Room3LetterSource.TvCabinetCompartment: return tvCabinetLayer;
            case Room3LetterSource.SofaCushion: return sofaCushionLayer;
            case Room3LetterSource.CoffeeTableMagazine: return magazineLayer;
            default: return LetterLayer.Empty;
        }
    }

    private LetterLayer LayerForLetter(Room3BoardLetter letter)
    {
        switch (letter)
        {
            case Room3BoardLetter.L: return letterLLayer;
            case Room3BoardLetter.B: return letterBLayer;
            case Room3BoardLetter.U: return letterULayer;
            case Room3BoardLetter.M: return letterMLayer;
            default: return LetterLayer.Empty;
        }
    }

    private static string GetSourceTitle(Room3LetterSource source)
    {
        switch (source)
        {
            case Room3LetterSource.PictureFrame: return "액자";
            case Room3LetterSource.TvCabinetCompartment: return "TV장 칸";
            case Room3LetterSource.SofaCushion: return "소파 쿠션";
            case Room3LetterSource.CoffeeTableMagazine: return "잡지";
            default: return string.Empty;
        }
    }

    private static string GetSourceActionLabel(Room3LetterSource source)
    {
        return source == Room3LetterSource.TvCabinetCompartment ? "연다" : "움직인다";
    }

    private static string GetInspectSourceMessage(Room3LetterSource source)
    {
        return GetSourceTitle(source) + "을(를) 다시 살폈다.";
    }

    private static string GetSourceActionMessage(Room3LetterSource source)
    {
        switch (source)
        {
            case Room3LetterSource.PictureFrame: return "액자를 움직였다.";
            case Room3LetterSource.TvCabinetCompartment: return "TV장 칸을 열었다.";
            case Room3LetterSource.SofaCushion: return "소파 쿠션을 움직였다.";
            case Room3LetterSource.CoffeeTableMagazine: return "잡지를 움직였다.";
            default: return string.Empty;
        }
    }

    private sealed class LetterLayer
    {
        public static readonly LetterLayer Empty = new LetterLayer(null, null);
        private readonly Image image;
        private readonly Text placeholderLabel;
        private readonly RectTransform imageRect;
        private readonly RectTransform placeholderRect;

        public LetterLayer(Image image, Text placeholderLabel)
        {
            this.image = image;
            this.placeholderLabel = placeholderLabel;
            imageRect = image != null ? image.rectTransform : null;
            placeholderRect = placeholderLabel != null && placeholderLabel.transform.parent != null
                ? placeholderLabel.transform.parent.GetComponent<RectTransform>()
                : null;
            initialImageAnchorMin = imageRect != null ? imageRect.anchorMin : Vector2.zero;
            initialImageAnchorMax = imageRect != null ? imageRect.anchorMax : Vector2.zero;
            initialPlaceholderAnchorMin = placeholderRect != null ? placeholderRect.anchorMin : Vector2.zero;
            initialPlaceholderAnchorMax = placeholderRect != null ? placeholderRect.anchorMax : Vector2.zero;
        }

        public bool IsVisible => (image != null && image.gameObject.activeSelf) ||
            (placeholderLabel != null && placeholderLabel.transform.parent != null &&
             placeholderLabel.transform.parent.gameObject.activeSelf);

        public Rect PixelRect => RectFromTransform(imageRect != null ? imageRect : placeholderRect);

        public Rect TargetPixelRect => OffsetRect(RectFromAnchors(imageRect != null ? initialImageAnchorMin : initialPlaceholderAnchorMin,
            imageRect != null ? initialImageAnchorMax : initialPlaceholderAnchorMax), targetOffsetX, targetOffsetY);

        private readonly Vector2 initialImageAnchorMin;
        private readonly Vector2 initialImageAnchorMax;
        private readonly Vector2 initialPlaceholderAnchorMin;
        private readonly Vector2 initialPlaceholderAnchorMax;
        private float startOffsetX;
        private float startOffsetY;
        private float targetOffsetX;
        private float targetOffsetY;
        private float currentOffsetX;
        private float currentOffsetY;
        private float startAngle;
        private float targetAngle;
        private float elapsed;
        private float duration;
        private bool isAnimating;

        public float RotationZ => imageRect != null ? imageRect.localEulerAngles.z : 0f;

        public float TargetRotationZ => targetAngle;

        public void SetLabel(string value)
        {
            if (placeholderLabel != null)
                placeholderLabel.text = value;
        }

        public void Refresh(bool visible, Sprite sprite, Color placeholderColor)
        {
            if (image == null)
                return;

            image.sprite = sprite != null ? CropToLayerContent(sprite, image.name) : null;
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

        public void AnimateRotationTo(float targetAngle, float durationSeconds)
        {
            AnimatePoseTo(currentOffsetX, currentOffsetY, targetAngle, durationSeconds);
        }

        public void AnimatePoseTo(float offsetX, float offsetY, float targetAngle, float durationSeconds)
        {
            if (imageRect == null && placeholderRect == null)
                return;
            startOffsetX = currentOffsetX;
            startOffsetY = currentOffsetY;
            startAngle = RotationZ;
            targetOffsetX = offsetX;
            targetOffsetY = offsetY;
            this.targetAngle = targetAngle;
            duration = Mathf.Max(.001f, durationSeconds);
            elapsed = 0f;
            isAnimating = true;
        }

        public void SetStableRotation(float targetAngle)
        {
            SetStablePose(currentOffsetX, currentOffsetY, targetAngle);
        }

        public void SetStablePose(float offsetX, float offsetY, float targetAngle)
        {
            if (imageRect == null && placeholderRect == null)
                return;
            if (isAnimating && Mathf.Approximately(targetOffsetX, offsetX) && Mathf.Approximately(targetOffsetY, offsetY) &&
                Mathf.Approximately(this.targetAngle, targetAngle))
                return;
            targetOffsetX = offsetX;
            targetOffsetY = offsetY;
            this.targetAngle = targetAngle;
            isAnimating = false;
            ApplyPose(offsetX, offsetY, targetAngle);
        }

        public void Update(float deltaTime)
        {
            if (imageRect == null && placeholderRect == null)
                return;
            if (!isAnimating)
                return;
            elapsed += Mathf.Max(0f, deltaTime);
            float t = Mathf.Clamp01(elapsed / duration);
            ApplyPose(
                Mathf.Lerp(startOffsetX, targetOffsetX, t),
                Mathf.Lerp(startOffsetY, targetOffsetY, t),
                Mathf.LerpAngle(startAngle, targetAngle, t));
            if (t >= 1f)
                isAnimating = false;
        }

        private void ApplyPose(float offsetX, float offsetY, float angle)
        {
            currentOffsetX = offsetX;
            currentOffsetY = offsetY;
            Vector2 offsetMin = new Vector2(offsetX / 1536f, -offsetY / 1024f);
            Vector2 offsetMax = new Vector2(offsetX / 1536f, -offsetY / 1024f);
            if (imageRect != null)
            {
                imageRect.anchorMin = initialImageAnchorMin + offsetMin;
                imageRect.anchorMax = initialImageAnchorMax + offsetMax;
                imageRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
            if (placeholderRect != null)
            {
                placeholderRect.anchorMin = initialPlaceholderAnchorMin + offsetMin;
                placeholderRect.anchorMax = initialPlaceholderAnchorMax + offsetMax;
                placeholderRect.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private static Rect RectFromTransform(RectTransform rect)
        {
            if (rect == null)
                return Rect.zero;
            return RectFromAnchors(rect.anchorMin, rect.anchorMax);
        }

        private static Rect RectFromAnchors(Vector2 anchorMin, Vector2 anchorMax)
        {
            return new Rect(anchorMin.x * 1536f, (1f - anchorMax.y) * 1024f,
                (anchorMax.x - anchorMin.x) * 1536f, (anchorMax.y - anchorMin.y) * 1024f);
        }

        private static Rect OffsetRect(Rect rect, float offsetX, float offsetY)
        {
            return new Rect(rect.x + offsetX, rect.y + offsetY, rect.width, rect.height);
        }

        private static Sprite CropToLayerContent(Sprite sprite, string imageName)
        {
            if (imageName == "PictureFrameLayer" || imageName == "SofaCushionLayer" ||
                imageName == "MagazineLayer")
                return sprite;

            Rect topRect = CropRectFromTopLeft(imageName, sprite.textureRect);
            bool cropFitsTexture = topRect.xMin >= 0f && topRect.yMin >= 0f &&
                topRect.xMax <= sprite.texture.width && topRect.yMax <= sprite.texture.height;
            if (!cropFitsTexture)
                return sprite;

            Rect textureRect = new Rect(topRect.x, sprite.texture.height - topRect.y - topRect.height, topRect.width, topRect.height);
            return Sprite.Create(sprite.texture, textureRect, new Vector2(.5f, .5f), sprite.pixelsPerUnit);
        }

        private static Rect CropRectFromTopLeft(string imageName, Rect fallback)
        {
            switch (imageName)
            {
                case "LetterLLayer": return new Rect(800f, 195f, 410f, 498f);
                case "LetterBLayer": return new Rect(606f, 256f, 324f, 512f);
                case "LetterULayer": return new Rect(606f, 256f, 324f, 512f);
                case "LetterMLayer": return new Rect(574f, 256f, 388f, 512f);
                default: return fallback;
            }
        }
    }
}
