public enum InventoryCardAction
{
    Inspect,
    Read,
    Use,
    Combine
}

public readonly struct InventoryItemPresentation
{
    public InventoryItemPresentation(
        string displayName,
        string shortDescription,
        string detailDescription,
        InventoryCardAction action)
    {
        DisplayName = displayName;
        ShortDescription = shortDescription;
        DetailDescription = detailDescription;
        Action = action;
    }

    public string DisplayName { get; }
    public string ShortDescription { get; }
    public string DetailDescription { get; }
    public InventoryCardAction Action { get; }
}

public static class InventoryItemPresentationCatalog
{
    public static InventoryItemPresentation Get(InventoryItemType type)
    {
        switch (type)
        {
            case InventoryItemType.TornNewspaper:
                return new InventoryItemPresentation(
                    "찢어진 신문",
                    "반쪽만 남은 낡은 신문이다.",
                    "기사가 중간에서 끊겨 있다. 다른 신문 조각과 이어 붙일 수 있을 것 같다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.TornPiece:
                return new InventoryItemPresentation(
                    "신문 조각",
                    "찢어진 신문의 나머지 조각이다.",
                    "종이의 찢어진 가장자리가 반쪽짜리 신문과 맞을 듯하다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.WholeNewspaper:
                return new InventoryItemPresentation(
                    "완성된 신문",
                    "이어 붙여 내용을 읽을 수 있는 신문이다.",
                    "이어 붙인 기사에는 이 방과 관련된 실종 사건의 단서가 담겨 있다.",
                    InventoryCardAction.Read);
            case InventoryItemType.Phone:
                return new InventoryItemPresentation(
                    "휴대전화",
                    "잠금 화면이 켜지는 휴대전화다.",
                    "비밀번호로 잠겨 있다. 단서를 찾으면 휴대전화 화면을 직접 사용할 수 있다.",
                    InventoryCardAction.Use);
            case InventoryItemType.USB:
                return new InventoryItemPresentation(
                    "USB",
                    "컴퓨터에 연결할 수 있을 듯한 저장 장치다.",
                    "작은 USB 저장 장치다. 컴퓨터가 있는 곳에서 사용할 수 있을지 모른다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.Newspaper:
                return new InventoryItemPresentation(
                    "신문",
                    "실종 사건을 다룬 신문이다.",
                    "기사에는 사라진 사람들에 관한 정보가 적혀 있다. 다시 펼쳐 읽을 수 있다.",
                    InventoryCardAction.Read);
            case InventoryItemType.PhotoFragment:
                return new InventoryItemPresentation(
                    "오래된 사진 조각 1",
                    "오래된 단체사진의 왼쪽 조각이다.",
                    "오래된 단체사진의 왼쪽 조각이다. 오른쪽 조각을 찾을 때까지 가지고 가자.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.OldMetalHook:
                return new InventoryItemPresentation(
                    "낡은 금속 갈고리",
                    "무언가 걸어 당길 수 있는 낡은 갈고리다.",
                    "끝이 구부러진 낡은 금속 갈고리다. 손이 닿지 않는 곳에 쓸 수 있을 것 같다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.SinkPhoto1:
                return CreateSinkPhoto(1);
            case InventoryItemType.SinkPhoto2:
                return CreateSinkPhoto(2);
            case InventoryItemType.SinkPhoto3:
                return CreateSinkPhoto(3);
            case InventoryItemType.SinkPhoto4:
                return CreateSinkPhoto(4);
            case InventoryItemType.RightOldPhotoFragment:
                return new InventoryItemPresentation(
                    "오래된 사진 조각 2",
                    "흐릿한 오래된 단체사진의 오른쪽 조각이다.",
                    "한 사람이 찍힌 흐릿한 오래된 단체사진의 오른쪽 조각이다. 왼쪽 조각과는 별도로 보관해야 한다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.Room3LetterL:
                return CreateRoom3Letter("L");
            case InventoryItemType.Room3LetterB:
                return CreateRoom3Letter("B");
            case InventoryItemType.Room3LetterU:
                return CreateRoom3Letter("U");
            case InventoryItemType.Room3LetterM:
                return CreateRoom3Letter("M");
            case InventoryItemType.CombinedOldPhoto:
                return new InventoryItemPresentation(
                    "완성된 오래된 사진",
                    "두 조각을 맞춘 오래된 단체사진이다.",
                    "찢어진 왼쪽과 오른쪽 조각이 맞물려 하나의 오래된 사진이 되었다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.CleanTissue:
                return new InventoryItemPresentation(
                    "각티슈",
                    "아직 쓰지 않은 각티슈다.",
                    "거울의 먼지나 얼룩을 닦아낼 수 있을 것 같은 각티슈다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.StudentInterviewNotice:
                return new InventoryItemPresentation(
                    "학생 면담 통지서",
                    "작성일과 실제 면담일이 적힌 학생 면담 안내문이다.",
                    "작성일은 2015-05-17이고, 실제 면담일은 2015-05-20로 적혀 있다.",
                    InventoryCardAction.Read);
            case InventoryItemType.Film:
                return new InventoryItemPresentation(
                    "투명 필름",
                    "지도 위에 겹칠 수 있을 듯한 투명 필름이다.",
                    "불완전한 숫자 표시가 그려진 투명 필름이다. 맞는 표면에 올리면 숨은 단서가 드러날 것 같다.",
                    InventoryCardAction.Use);
            case InventoryItemType.InterviewRecord:
                return new InventoryItemPresentation(
                    "면담 기록",
                    "5번 방에서 발견한 학생 면담 기록이다.",
                    "학생들의 면담 내용과 사물함 단서를 대조할 수 있는 기록이다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.BetrayalNote:
                return new InventoryItemPresentation(
                    "구겨진 쪽지",
                    "도윤의 사물함에서 발견한 쪽지다.",
                    "민준에게 죄를 뒤집어씌우려 한 정황이 적혀 있다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.StudentId:
                return new InventoryItemPresentation(
                    "김민준 학생증",
                    "민준의 사물함에서 발견한 학생증이다.",
                    "사진과 이름을 다른 단서와 대조할 수 있다.",
                    InventoryCardAction.Inspect);
            default:
                string fallbackName = type.ToString();
                return new InventoryItemPresentation(
                    fallbackName,
                    $"{fallbackName} 아이템이다.",
                    $"{fallbackName}에 대한 자세한 정보는 아직 없다.",
                    InventoryCardAction.Inspect);
        }
    }

    private static InventoryItemPresentation CreateSinkPhoto(int number)
    {
        return new InventoryItemPresentation(
            "사진 " + number,
            "암실 확대기로 확인할 수 있는 젖은 사진이다.",
            "싱크대에서 건진 " + number + "번 사진이다. 확대기로 비춰 보면 단서를 확인할 수 있을 것 같다.",
            InventoryCardAction.Inspect);
    }

    private static InventoryItemPresentation CreateRoom3Letter(string letter)
    {
        return new InventoryItemPresentation(
            "알파벳 조각 " + letter,
            "벽의 글자판에 끼울 수 있는 글자 조각이다.",
            "글자 '" + letter + "'가 적힌 작은 조각이다. 정해진 순서에 맞춰 글자판에 놓아야 한다.",
            InventoryCardAction.Inspect);
    }
}
