using UnityEngine;

[CreateAssetMenu(fileName = "Room1ImageLibrary", menuName = "Room 1/Image Library")]
public class Room1ImageLibrary : ScriptableObject
{
    [Header("기본 화면")]
    public Sprite overview;
    [Tooltip("휴대폰을 습득한 뒤 표시할 전체 화면입니다.")]
    public Sprite overviewWithoutPhone;
    public Sprite desk;
    public Sprite rightWall;
    public Sprite door;

    [Header("책상 상세 화면")]
    public Sprite todoList;
    public Sprite newspaper;
    public Sprite dailySchedule;
    public Sprite drawer;
    public Sprite phone;

    [Header("ROOM 1 기획서 화면")]
    public Sprite phoneHome;
    public Sprite phoneMessages;
    public Sprite phoneGallery;
    public Sprite doorKeypad;
    public Sprite usbDrawer;
    [Tooltip("USB를 습득한 뒤 표시할 빈 서랍입니다. 이미지가 추가되기 전에는 기존 서랍 화면을 사용합니다.")]
    public Sprite emptyUsbDrawer;
    public Sprite usbDetail;
    public Sprite photoDrawer;
    public Sprite emptyPhotoDrawer;

    [Header("인벤토리 아이콘")]
    public Sprite phoneItem;
    public Sprite usbItem;
    public Sprite newspaperItem;
    public Sprite photoFragmentItem;

    [Header("돋보기 전용 숨은 단서 (선택 사항)")]
    [Tooltip("기본 이미지와 같은 크기와 구도의 투명 PNG를 연결하면 돋보기 안에서만 표시됩니다.")]
    public Sprite hiddenOverview;
    public Sprite hiddenDesk;
    public Sprite hiddenRightWall;
    public Sprite hiddenDoor;
    public Sprite hiddenTodoList;
    public Sprite hiddenNewspaper;
    public Sprite hiddenDailySchedule;
    public Sprite hiddenDrawer;
    public Sprite hiddenPhone;

    public bool IsReady =>
        overview != null &&
        overviewWithoutPhone != null &&
        desk != null &&
        rightWall != null &&
        door != null &&
        todoList != null &&
        newspaper != null &&
        dailySchedule != null &&
        drawer != null &&
        phone != null &&
        phoneHome != null &&
        phoneMessages != null &&
        phoneGallery != null &&
        doorKeypad != null &&
        usbDrawer != null &&
        usbDetail != null &&
        photoDrawer != null &&
        phoneItem != null &&
        usbItem != null &&
        newspaperItem != null;
}
