using System;
using UnityEngine;
using UnityEngine.UI;

internal interface IRoom3EvidenceHost
{
    object PresentationOwner { get; }
    void Navigate(Room3ViewSurface surface);
    void ShowMessage(string value);
    void CloseFieldModal();
    void RefreshView();
    void RefreshHotspots();
}

internal sealed class Room3EvidenceFlow
{
    private const float ImageWidth = 1536f;
    private const float ImageHeight = 1024f;

    private readonly Room3GameController controller;
    private readonly InventoryManager inventory;
    private readonly FieldChoiceModal fieldChoiceModal;
    private readonly Room3ImageLibrary imageLibrary;
    private readonly IRoom3EvidenceHost host;

    private Text activityAlbumEarnedText;
    private Text activityAlbumCutoutText;
    private Text completedPhotoText;
    private Text gazeClueText;
    private Text interviewNoticeText;
    private Text mirrorEvidenceText;
    private Text faceMatchText;
    private bool isNoticePreviewOpen;
    private bool ownsInventoryPresentationOverrides;

    public Room3EvidenceFlow(
        Room3GameController controller,
        InventoryManager inventory,
        FieldChoiceModal fieldChoiceModal,
        Room3ImageLibrary imageLibrary,
        IRoom3EvidenceHost host)
    {
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
        this.inventory = inventory;
        this.fieldChoiceModal = fieldChoiceModal ?? throw new ArgumentNullException(nameof(fieldChoiceModal));
        this.imageLibrary = imageLibrary;
        this.host = host ?? throw new ArgumentNullException(nameof(host));
    }

    public bool IsActivityAlbumIdentityVisible => activityAlbumEarnedText != null && activityAlbumEarnedText.gameObject.activeSelf;
    public bool IsActivityAlbumCutOutVisible => activityAlbumCutoutText != null && activityAlbumCutoutText.gameObject.activeSelf;
    public string ActivityAlbumEarnedText => IsActivityAlbumIdentityVisible ? activityAlbumEarnedText.text : string.Empty;
    public string ActivityAlbumCutOutText => IsActivityAlbumCutOutVisible ? activityAlbumCutoutText.text : string.Empty;
    public bool IsCompletedPhotoTextVisible => completedPhotoText != null && completedPhotoText.gameObject.activeSelf;
    public bool IsGazeClueVisible => gazeClueText != null && gazeClueText.gameObject.activeSelf;
    public string GazeClueText => IsGazeClueVisible ? gazeClueText.text : string.Empty;
    public bool IsInterviewNoticeDateTextVisible => interviewNoticeText != null && interviewNoticeText.gameObject.activeSelf && interviewNoticeText.text.Contains("실제 면담일: 2015-05-20");
    public string InterviewNoticeText => interviewNoticeText != null && interviewNoticeText.gameObject.activeSelf ? interviewNoticeText.text : string.Empty;
    public bool IsMirrorEvidenceTextVisible => mirrorEvidenceText != null && mirrorEvidenceText.gameObject.activeSelf;
    public string MirrorEvidenceText => IsMirrorEvidenceTextVisible ? mirrorEvidenceText.text : string.Empty;
    public bool IsFaceMatchTextVisible => faceMatchText != null && faceMatchText.gameObject.activeSelf;
    public string FaceMatchText => IsFaceMatchTextVisible ? faceMatchText.text : string.Empty;

    public void CreateOverlays(RectTransform imageFrame, Font font)
    {
        activityAlbumEarnedText = CreateText(imageFrame, "ActivityAlbumEarnedText", string.Empty, 30, TextAnchor.MiddleCenter,
            new Color(.96f, .88f, .58f, 1f), font);
        SetPixelRect(activityAlbumEarnedText.rectTransform, 260f, 240f, 1016f, 92f);
        activityAlbumEarnedText.gameObject.SetActive(false);

        activityAlbumCutoutText = CreateText(imageFrame, "ActivityAlbumCutoutText", string.Empty, 25, TextAnchor.MiddleCenter,
            new Color(.97f, .94f, .86f, 1f), font);
        SetPixelRect(activityAlbumCutoutText.rectTransform, 430f, 505f, 676f, 112f);
        activityAlbumCutoutText.gameObject.SetActive(false);

        completedPhotoText = CreateText(imageFrame, "CompletedPhotoText", string.Empty, 25, TextAnchor.MiddleCenter,
            new Color(.92f, .96f, 1f, 1f), font);
        SetPixelRect(completedPhotoText.rectTransform, 360f, 482f, 816f, 118f);
        completedPhotoText.gameObject.SetActive(false);

        gazeClueText = CreateText(imageFrame, "GazeClueText", string.Empty, 32, TextAnchor.MiddleCenter,
            new Color(.68f, 1f, .78f, 1f), font);
        SetPixelRect(gazeClueText.rectTransform, 270f, 630f, 996f, 96f);
        gazeClueText.gameObject.SetActive(false);

        interviewNoticeText = CreateText(imageFrame, "InterviewNoticeText", string.Empty, 31, TextAnchor.MiddleCenter,
            new Color(.96f, .92f, .82f, 1f), font);
        SetPixelRect(interviewNoticeText.rectTransform, 308f, 250f, 920f, 390f);
        interviewNoticeText.gameObject.SetActive(false);

        mirrorEvidenceText = CreateText(imageFrame, "MirrorEvidenceText", string.Empty, 27, TextAnchor.MiddleCenter,
            new Color(.92f, .96f, 1f, 1f), font);
        SetPixelRect(mirrorEvidenceText.rectTransform, 320f, 690f, 896f, 86f);
        mirrorEvidenceText.gameObject.SetActive(false);

        faceMatchText = CreateText(imageFrame, "FaceMatchText", string.Empty, 27, TextAnchor.MiddleCenter,
            new Color(.72f, 1f, .76f, 1f), font);
        SetPixelRect(faceMatchText.rectTransform, 300f, 775f, 936f, 68f);
        faceMatchText.gameObject.SetActive(false);
    }

    public void InstallInventoryPresentationPolicy()
    {
        if (inventory == null)
            return;

        inventory.SetPresentationOverride(host.PresentationOwner, InventoryItemType.StudentInterviewNotice,
            new InventoryItemPresentation(
                "학생 면담 통지서",
                "이 방에서 확인한 면담 날짜 단서 문서다.",
                "작성일: 2015-05-17\n실제 면담일: 2015-05-20",
                InventoryCardAction.Read));
        inventory.SetPresentationOverride(host.PresentationOwner, InventoryItemType.PhotoFragment,
            new InventoryItemPresentation(
                "오래된 사진 조각 1",
                "오래된 단체사진의 왼쪽 조각이다.",
                "오른쪽 사진 조각과 조합할 수 있다.",
                InventoryCardAction.Combine));
        inventory.SetPresentationOverride(host.PresentationOwner, InventoryItemType.RightOldPhotoFragment,
            new InventoryItemPresentation(
                "오래된 사진 조각 2",
                "오래된 단체사진의 오른쪽 조각이다.",
                "왼쪽 사진 조각과 조합할 수 있다.",
                InventoryCardAction.Combine));
        ownsInventoryPresentationOverrides = true;
    }

    public void HandleInventoryItemUsed(InventoryItemType itemType)
    {
        if (itemType != InventoryItemType.StudentInterviewNotice || controller == null || !controller.HasStudentInterviewNotice)
            return;

        if (controller.InspectNotice() == Room3ActionResult.Success)
            host.Navigate(Room3ViewSurface.InterviewNotice);
    }

    public void ClearInventoryPresentationPolicy()
    {
        if (!ownsInventoryPresentationOverrides)
            return;

        if (inventory != null)
        {
            inventory.ClearPresentationOverride(host.PresentationOwner, InventoryItemType.StudentInterviewNotice);
            inventory.ClearPresentationOverride(host.PresentationOwner, InventoryItemType.PhotoFragment);
            inventory.ClearPresentationOverride(host.PresentationOwner, InventoryItemType.RightOldPhotoFragment);
        }
        ownsInventoryPresentationOverrides = false;
    }

    public void Refresh(Room3ViewSurface currentSurface)
    {
        RefreshActivityAlbumOverlays(currentSurface);
        RefreshInterviewNoticeOverlay(currentSurface);
        RefreshMirrorOverlays(currentSurface);
    }

    public void OpenTissueModal()
    {
        fieldChoiceModal.Bind("각티슈", "커피 테이블 위에 각티슈가 놓여 있다.",
            "확인한다", () => { host.ShowMessage("거울을 닦는 데 쓸 수 있는 각티슈다."); host.CloseFieldModal(); },
            "획득한다", () => { Room3ControllerActionResult result = controller.AcquireTissue(); ShowTissueAcquireResult(result); host.CloseFieldModal(); host.RefreshView(); },
            "취소", host.CloseFieldModal);
        fieldChoiceModal.Open();
        host.RefreshHotspots();
    }

    public void OpenNoticeModalOrSurface()
    {
        if (controller != null && controller.Rules.IsNoticeAcquired)
        {
            OpenInterviewNoticeFromRoom();
            return;
        }

        fieldChoiceModal.Bind("서랍 속 종이", "열린 서랍 안에 접힌 학생 면담 통지서가 있다.",
            "확인하기", OpenNoticePreview,
            "획득하기", () => { Room3ControllerActionResult result = controller.AcquireNotice(); isNoticePreviewOpen = false; ShowNoticeAcquireResult(result); host.CloseFieldModal(); host.RefreshView(); },
            "취소", host.CloseFieldModal);
        fieldChoiceModal.Open();
        host.RefreshHotspots();
    }

    public void OpenInterviewNoticeFromRoom()
    {
        if (controller == null || controller.InspectNotice() != Room3ActionResult.Success)
        {
            host.ShowMessage("아직 통지서를 읽을 수 없다.");
            return;
        }
        isNoticePreviewOpen = false;
        host.Navigate(Room3ViewSurface.InterviewNotice);
    }

    private void OpenNoticePreview()
    {
        if (controller == null || !controller.Rules.IsDrawerOpen || controller.Rules.IsNoticeAcquired)
        {
            host.ShowMessage("지금은 통지서를 확인할 수 없다.");
            host.CloseFieldModal();
            return;
        }

        isNoticePreviewOpen = true;
        host.Navigate(Room3ViewSurface.InterviewNotice);
    }

    public void OpenActivityAlbumModal()
    {
        fieldChoiceModal.Bind("활동 앨범", "잠금이 풀린 장식장 안에 낡은 활동 앨범이 있다.",
            "확인한다", () => { host.ShowMessage("활동 기록 앨범이다. 더 조사하면 내용을 확인할 수 있을 것 같다."); host.CloseFieldModal(); },
            "조사한다", () => { Room3ActionResult result = controller.InspectAlbum(); ShowAlbumInspectResult(result); host.CloseFieldModal(); host.RefreshView(); },
            "취소", host.CloseFieldModal);
        fieldChoiceModal.Open();
        host.RefreshHotspots();
    }

    public void OpenCompletedPhotoModal()
    {
        fieldChoiceModal.Bind("완성된 단체 사진", "빈 자리에 맞춰진 단체 사진이다. 다섯 사람이 왼쪽에서 오른쪽 순서로 서 있다.",
            "확인한다", () => { host.ShowMessage("다섯 사람이 나란히 찍힌 오래된 활동 사진이다."); host.CloseFieldModal(); },
            "자세히 본다", () => { Room3ActionResult result = controller.InspectCompletedPhoto(); ShowCompletedPhotoInspectResult(result); host.CloseFieldModal(); host.RefreshView(); },
            "취소", host.CloseFieldModal);
        fieldChoiceModal.Open();
        host.RefreshHotspots();
    }

    public void OpenActivityAlbumCutoutModal()
    {
        if (controller == null || !controller.Rules.IsCutOutDiscovered)
        {
            host.ShowMessage("앨범을 더 조사해야 빈 사진 자리를 확인할 수 있다.");
            return;
        }

        string description = "사진이 있어야 할 빈 자리가 드러나 있다.";
        if (controller.Rules.IsCombinedPhotoPlaced)
            description = "빈 자리에 이미 완성된 사진이 맞춰져 있다.";
        else if (controller.Rules.IsCombinedPhotoCreated || controller.HasCombinedOldPhoto)
            description = "완성한 오래된 사진을 이 빈 자리에 끌어 놓으면 될 것 같다.";
        else if (!controller.HasItem(InventoryItemType.PhotoFragment) || !controller.HasItem(InventoryItemType.RightOldPhotoFragment))
            description = "사진이 있어야 할 빈 자리다. 맞는 오래된 사진 조각 두 장이 모두 필요하다.";

        fieldChoiceModal.BindTwoActions("앨범의 빈 사진 자리", description,
            "확인한다", () => { ShowAlbumCutoutInspectMessage(); host.CloseFieldModal(); },
            "취소", host.CloseFieldModal);
        fieldChoiceModal.Open();
        host.RefreshHotspots();
    }

    public void OpenMirrorModal()
    {
        bool cleaned = controller != null && controller.Rules.IsMirrorCleaned;
        fieldChoiceModal.Bind("거울", cleaned ? "닦인 거울 표면에 얼굴이 비친다." : "먼지와 얼룩이 끼어 얼굴을 알아보기 어렵다.",
            "확인한다", () => { host.ShowMessage(cleaned ? "닦인 거울이다. 더 자세히 보면 얼굴과 목을 확인할 수 있다." : "먼지 때문에 얼굴을 알아볼 수 없다."); host.CloseFieldModal(); },
            "자세히 본다", () => { Room3ActionResult result = cleaned ? controller.InspectMirrorEvidence() : Room3ActionResult.MissingPrerequisite; ShowMirrorEvidenceInspectResult(result); host.CloseFieldModal(); host.RefreshView(); },
            "취소", host.CloseFieldModal);
        fieldChoiceModal.Open();
        host.RefreshHotspots();
    }

    private void RefreshActivityAlbumOverlays(Room3ViewSurface currentSurface)
    {
        bool albumVisible = currentSurface == Room3ViewSurface.ActivityAlbum && controller != null && controller.Rules.IsAlbumInspected;
        bool placed = albumVisible && controller.Rules.IsCombinedPhotoPlaced;
        SetOverlay(activityAlbumEarnedText, albumVisible, "2014 축제 준비위원회\n행사일 2014.09.21");
        SetOverlay(activityAlbumCutoutText, albumVisible && !placed, "사진이 있어야 할 자리가 비어 있다. 누군가 오려낸 흔적이다.");
        SetOverlay(completedPhotoText, placed, "빈 자리에 오래된 사진이 맞춰졌다. 다섯 사람이 왼쪽에서 오른쪽 순서로 서 있다.");
        SetOverlay(gazeClueText, false, string.Empty);
        RefreshFaceMatchOverlay(currentSurface);
    }

    private void RefreshInterviewNoticeOverlay(Room3ViewSurface currentSurface)
    {
        bool visible = currentSurface == Room3ViewSurface.InterviewNotice && controller != null &&
            (controller.Rules.IsNoticeAcquired || isNoticePreviewOpen) &&
            (imageLibrary == null || imageLibrary.studentInterviewNotice == null);
        SetOverlay(interviewNoticeText, visible, "학생 면담 통지서\n작성일: 2015-05-17\n실제 면담일: 2015-05-20");
    }

    private void RefreshMirrorOverlays(Room3ViewSurface currentSurface)
    {
        bool evidenceVisible = currentSurface == Room3ViewSurface.Mirror && controller != null && controller.Rules.IsMirrorEvidenceInspected;
        SetOverlay(mirrorEvidenceText, evidenceVisible, "닦인 거울 속 얼굴이 또렷하다. 목에는 눌린 듯한 자국이 선명하다.");
        RefreshFaceMatchOverlay(currentSurface);
    }

    private void RefreshFaceMatchOverlay(Room3ViewSurface currentSurface)
    {
        bool visible = controller != null && controller.Rules.IsFaceMatchEstablished &&
            (currentSurface == Room3ViewSurface.Mirror || currentSurface == Room3ViewSurface.ActivityAlbum);
        SetOverlay(faceMatchText, visible, "거울 속 얼굴은 완성된 단체 사진의 다섯 번째 인물과 같다.");
    }

    private void ShowTissueAcquireResult(Room3ControllerActionResult result)
    {
        if (result == Room3ControllerActionResult.Success)
            host.ShowMessage("각티슈를 획득했다.");
        else if (result == Room3ControllerActionResult.AlreadyComplete)
            host.ShowMessage("이미 챙긴 각티슈다.");
        else if (result == Room3ControllerActionResult.InventoryRejected)
            host.ShowMessage("지금은 인벤토리에 넣을 수 없다.");
        else
            host.ShowMessage("아직 획득할 수 없다.");
    }

    private void ShowNoticeAcquireResult(Room3ControllerActionResult result)
    {
        if (result == Room3ControllerActionResult.Success)
            host.ShowMessage("학생 면담 통지서를 획득했다.");
        else if (result == Room3ControllerActionResult.AlreadyComplete)
            host.ShowMessage("이미 챙긴 통지서다.");
        else if (result == Room3ControllerActionResult.InventoryRejected)
            host.ShowMessage("지금은 인벤토리에 넣을 수 없다.");
        else
            host.ShowMessage("아직 획득할 수 없다.");
    }

    private void ShowAlbumInspectResult(Room3ActionResult result)
    {
        if (result == Room3ActionResult.Success)
            host.ShowMessage("활동 앨범에서 빈 사진 자리를 확인했다.");
        else if (result == Room3ActionResult.MissingPrerequisite)
            host.ShowMessage("장식장이 아직 잠겨 있어 앨범을 볼 수 없다.");
        else
            host.ShowMessage("지금은 앨범을 조사할 수 없다.");
    }

    private void ShowAlbumCutoutInspectMessage()
    {
        if (controller == null)
            host.ShowMessage("지금은 빈 사진 자리를 확인할 수 없다.");
        else if (controller.Rules.IsCombinedPhotoPlaced)
            host.ShowMessage("이미 완성된 사진이 끼워져 있다.");
        else if (controller.Rules.IsCombinedPhotoCreated || controller.HasCombinedOldPhoto)
            host.ShowMessage("완성한 오래된 사진을 빈 자리에 끌어 놓자.");
        else if (!controller.HasItem(InventoryItemType.PhotoFragment) || !controller.HasItem(InventoryItemType.RightOldPhotoFragment))
            host.ShowMessage("맞는 오래된 사진 조각 두 장이 모두 필요하다.");
        else
            host.ShowMessage("두 사진 조각을 이 자리에서 조합할 수 있을 것 같다.");
    }

    private void ShowCompletedPhotoInspectResult(Room3ActionResult result)
    {
        if (result == Room3ActionResult.Success)
            host.ShowMessage(controller != null && controller.Rules.IsFaceMatchEstablished
                ? "사진 속 인물들의 시선을 자세히 확인했다. 거울 속 얼굴과 사진 속 다섯 번째 인물이 일치한다."
                : "사진 속 인물들의 시선을 자세히 확인했다.");
        else if (result == Room3ActionResult.MissingPrerequisite)
            host.ShowMessage("아직 완성된 사진이 없다.");
        else
            host.ShowMessage("지금은 사진을 자세히 볼 수 없다.");
    }

    private void ShowMirrorEvidenceInspectResult(Room3ActionResult result)
    {
        if (result == Room3ActionResult.Success)
            host.ShowMessage(controller != null && controller.Rules.IsFaceMatchEstablished
                ? "거울 속 얼굴과 목의 눌린 자국을 확인했다. 완성된 단체 사진의 다섯 번째 인물과 같은 얼굴이다."
                : "거울 속 얼굴과 목의 눌린 듯한 자국을 확인했다.");
        else if (result == Room3ActionResult.MissingPrerequisite)
            host.ShowMessage("거울이 너무 더러워 얼굴이나 목의 흔적은 알아볼 수 없다.");
        else
            host.ShowMessage("지금은 거울을 자세히 볼 수 없다.");
    }

    private static void SetOverlay(Text text, bool visible, string value)
    {
        if (text == null)
            return;
        text.gameObject.SetActive(visible);
        text.text = visible ? value : string.Empty;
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
}
