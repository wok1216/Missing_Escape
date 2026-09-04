using System;

internal interface IRoom3HotspotMapHost
{
    Room3Rules Rules { get; }
    void Navigate(Room3ViewSurface surface);
    void ShowMessage(string value);
    void InspectLetterSource(Room3LetterSource source);
    bool IsCollectibleLetterVisible(Room3LetterSource source);
    void InspectCollectibleLetter(Room3LetterSource source);
    void OpenNoticeModalOrSurface();
    void OpenInterviewNoticeFromRoom();
    void OpenTissueModal();
    void OpenActivityAlbumModal();
    void OpenCompletedPhotoModal();
    void OpenActivityAlbumCutoutModal();
    void OpenMirrorModal();
    void OpenExitDoorUse();
}

internal sealed class Room3HotspotMap
{
    private readonly Room3NavigationSurface navigationSurface;
    private readonly IRoom3HotspotMapHost host;

    public Room3HotspotMap(Room3NavigationSurface navigationSurface, IRoom3HotspotMapHost host)
    {
        this.navigationSurface = navigationSurface ?? throw new ArgumentNullException(nameof(navigationSurface));
        this.host = host ?? throw new ArgumentNullException(nameof(host));
    }

    public void RegisterAll()
    {
        Register(Room3ViewSurface.Overview, "GoLeftWall", 55f, 145f, 375f, 730f, "왼쪽 벽을 본다", () => host.Navigate(Room3ViewSurface.LeftWall));
        Register(Room3ViewSurface.Overview, "GoCenterWall", 485f, 95f, 560f, 720f, "가운데 벽과 장식장을 본다", () => host.Navigate(Room3ViewSurface.CenterWall));
        Register(Room3ViewSurface.Overview, "GoRightWall", 1085f, 145f, 395f, 730f, "오른쪽 벽을 본다", () => host.Navigate(Room3ViewSurface.RightWall));
        Register(Room3ViewSurface.Overview, "GoCoffeeTable", 505f, 650f, 520f, 300f, "커피 테이블을 본다", () => host.Navigate(Room3ViewSurface.CoffeeTable));

        Register(Room3ViewSurface.CenterWall, "GoMirror", 920f, 270f, 320f, 370f, "먼지가 낀 거울을 자세히 본다", () => host.Navigate(Room3ViewSurface.Mirror));
        Register(Room3ViewSurface.CenterWall, "GoDirectionLock", 798f, 797f, 62f, 62f, "서랍 자물쇠를 살핀다", () => host.Navigate(Room3ViewSurface.DirectionLock), () => Rules != null && !Rules.IsDirectionLockRetired);
        Register(Room3ViewSurface.LeftWall, "PictureFrameSource", 585f, 85f, 366f, 297f, "액자를 살핀다", () => host.InspectLetterSource(Room3LetterSource.PictureFrame), () => IsSourceClosed(Room3LetterSource.PictureFrame));
        Register(Room3ViewSurface.LeftWall, "SofaCushionSource", 882f, 530f, 244f, 223f, "소파 쿠션을 살핀다", () => host.InspectLetterSource(Room3LetterSource.SofaCushion), () => IsSourceClosed(Room3LetterSource.SofaCushion));
        Register(Room3ViewSurface.RightWall, "TvCabinetSource", 410f, 648f, 225f, 230f, "TV장 칸을 살핀다", () => host.InspectLetterSource(Room3LetterSource.TvCabinetCompartment), () => IsSourceClosed(Room3LetterSource.TvCabinetCompartment));
        Register(Room3ViewSurface.CenterWall, "DirectionNoticeHotspot", 626f, 797f, 253f, 124f, "열린 서랍 안의 종이를 살핀다", host.OpenNoticeModalOrSurface, () => Rules != null && Rules.IsDrawerUnlocked && !Rules.IsNoticeAcquired);
        Register(Room3ViewSurface.CenterWall, "InterviewNoticeReinspect", 626f, 797f, 253f, 124f, "획득한 통지서를 다시 읽는다", host.OpenInterviewNoticeFromRoom, () => Rules != null && Rules.IsDrawerUnlocked && Rules.IsNoticeAcquired);
        Register(Room3ViewSurface.DirectionLock, "DirectionNoticeCloseup", 530f, 230f, 500f, 470f, "열린 서랍 안의 통지서를 살핀다", host.OpenNoticeModalOrSurface, () => Rules != null && Rules.IsDrawerUnlocked && !Rules.IsNoticeAcquired);
        Register(Room3ViewSurface.DirectionLock, "InterviewNoticeCloseupReinspect", 530f, 230f, 500f, 470f, "획득한 통지서를 다시 읽는다", host.OpenInterviewNoticeFromRoom, () => Rules != null && Rules.IsDrawerUnlocked && Rules.IsNoticeAcquired);
        Register(Room3ViewSurface.RightWall, "GoCalendar", 385f, 265f, 192f, 118f, "벽의 달력 장치를 자세히 본다", () => host.Navigate(Room3ViewSurface.Calendar));
        Register(Room3ViewSurface.RightWall, "UseExitDoor", 748f, 242f, 306f, 612f, "출구 문을 사용한다", host.OpenExitDoorUse);
        Register(Room3ViewSurface.CoffeeTable, "MagazineSource", 1115f, 555f, 298f, 345f, "잡지를 살핀다", () => host.InspectLetterSource(Room3LetterSource.CoffeeTableMagazine), () => IsSourceClosed(Room3LetterSource.CoffeeTableMagazine));
        Register(Room3ViewSurface.CoffeeTable, "TissueHotspot", 230f, 285f, 190f, 290f, "테이블 위 각티슈를 살핀다", host.OpenTissueModal, () => Rules != null && !Rules.IsTissueAcquired);
        Register(Room3ViewSurface.LeftWall, "LetterLHotspot", 780f, 175f, 150f, 165f, "드러난 L 글자를 살핀다", () => host.InspectCollectibleLetter(Room3LetterSource.PictureFrame), () => host.IsCollectibleLetterVisible(Room3LetterSource.PictureFrame));
        Register(Room3ViewSurface.RightWall, "LetterBHotspot", 440f, 705f, 152f, 145f, "드러난 B 글자를 살핀다", () => host.InspectCollectibleLetter(Room3LetterSource.TvCabinetCompartment), () => host.IsCollectibleLetterVisible(Room3LetterSource.TvCabinetCompartment));
        Register(Room3ViewSurface.LeftWall, "LetterUHotspot", 955f, 590f, 152f, 155f, "드러난 U 글자를 살핀다", () => host.InspectCollectibleLetter(Room3LetterSource.SofaCushion), () => host.IsCollectibleLetterVisible(Room3LetterSource.SofaCushion));
        Register(Room3ViewSurface.CoffeeTable, "LetterMHotspot", 1188f, 630f, 152f, 144f, "드러난 M 글자를 살핀다", () => host.InspectCollectibleLetter(Room3LetterSource.CoffeeTableMagazine), () => host.IsCollectibleLetterVisible(Room3LetterSource.CoffeeTableMagazine));

        Register(Room3ViewSurface.CoffeeTable, "LetterBoardDropTarget", 436f, 256f, 664f, 512f, "글자 아이템을 순서대로 끌어 놓는다", () => host.ShowMessage("A는 고정되어 있다. 빈칸은 순서대로 채워야 한다."));
        Register(Room3ViewSurface.CenterWall, "GoCabinetLock", 350f, 505f, 92f, 82f, "장식장 자물쇠를 살핀다", () => host.Navigate(Room3ViewSurface.CabinetLock), () => Rules != null && !Rules.IsCabinetLockRetired);
        Register(Room3ViewSurface.CenterWall, "GoActivityAlbum", 130f, 275f, 470f, 390f, "열린 장식장 속 활동 앨범을 본다", () => host.Navigate(Room3ViewSurface.ActivityAlbum), () => Rules != null && Rules.IsCabinetUnlocked);
        Register(Room3ViewSurface.ActivityAlbum, "ActivityAlbumInvestigation", 338f, 212f, 860f, 520f, "활동 앨범의 내용을 자세히 살핀다", host.OpenActivityAlbumModal, () => Rules != null && Rules.IsCabinetUnlocked);
        Register(Room3ViewSurface.ActivityAlbum, "ActivityAlbumCutoutDropTarget", 430f, 505f, 676f, 112f, "완성한 오래된 사진을 빈 자리에 끼운다", host.OpenActivityAlbumCutoutModal, () => Rules != null && Rules.IsCutOutDiscovered && !Rules.IsCombinedPhotoPlaced);
        Register(Room3ViewSurface.ActivityAlbum, "CompletedPhotoHotspot", 360f, 482f, 816f, 118f, "끼워 넣은 단체 사진을 자세히 본다", host.OpenCompletedPhotoModal, () => Rules != null && Rules.IsCombinedPhotoPlaced);
        Register(Room3ViewSurface.Mirror, "MirrorCleaningDropTarget", 468f, 132f, 600f, 560f, "각티슈로 거울을 닦는다", () => host.ShowMessage("먼지와 얼룩 때문에 얼굴을 알아보기 어렵다."), () => Rules != null && !Rules.IsMirrorCleaned);
        Register(Room3ViewSurface.Mirror, "MirrorEvidenceHotspot", 468f, 132f, 600f, 560f, "거울 표면을 자세히 확인한다", host.OpenMirrorModal);

    }

    private Room3Rules Rules => host.Rules;

    private bool IsSourceClosed(Room3LetterSource source)
    {
        return Rules != null && !Rules.IsSourceOpened(source);
    }

    private void Register(Room3ViewSurface surface, string id, float x, float y, float width, float height, string hint, Action action, Func<bool> enabled = null)
    {
        navigationSurface.Register(surface, id, x, y, width, height, hint, action, enabled);
    }
}
