public enum InventoryCardAction
{
    Inspect,
    Read,
    Use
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
                    "사진 조각",
                    "다음 방까지 보관해야 할 오래된 사진 조각이다.",
                    "오래된 단체사진의 왼쪽 조각이다. 나머지 조각을 찾을 때까지 가지고 가자.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.OldMetalHook:
                return new InventoryItemPresentation(
                    "낡은 금속 갈고리",
                    "무언가 걸어 당길 수 있는 낡은 갈고리다.",
                    "끝이 구부러진 낡은 금속 갈고리다. 손이 닿지 않는 곳에 쓸 수 있을 것 같다.",
                    InventoryCardAction.Inspect);
            case InventoryItemType.SinkPhotoX:
                return CreateSinkPhoto("X");
            case InventoryItemType.SinkPhotoY:
                return CreateSinkPhoto("Y");
            case InventoryItemType.SinkPhotoZ:
                return CreateSinkPhoto("Z");
            case InventoryItemType.SinkPhotoW:
                return CreateSinkPhoto("W");
            case InventoryItemType.RightOldPhotoFragment:
                return new InventoryItemPresentation(
                    "사진 조각 (오른쪽)",
                    "흐릿한 오래된 사진의 오른쪽 조각이다.",
                    "한 사람이 찍힌 흐릿한 오래된 사진 조각이다. 왼쪽 조각과는 별도로 보관해야 한다.",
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

    private static InventoryItemPresentation CreateSinkPhoto(string label)
    {
        return new InventoryItemPresentation(
            "싱크대 사진 " + label,
            "암실 확대기로 확인할 수 있는 젖은 사진이다.",
            "싱크대에서 건진 사진 " + label + "이다. 확대기로 비춰 보면 단서를 읽을 수 있을 것 같다.",
            InventoryCardAction.Inspect);
    }
}
