using UnityEngine;

[CreateAssetMenu(fileName = "Room4ImageLibrary", menuName = "Room 4/Image Library")]
public class Room4ImageLibrary : ScriptableObject
{
    [Header("방 화면")]
    public Sprite overview;
    public Sprite leftWall;
    public Sprite rightWall;
    public Sprite rightWallDrawerOpened;
    public Sprite door;

    [Header("오른쪽 벽 단서")]
    public Sprite newspaperOne;
    public Sprite newspaperTwo;
    public Sprite crosswordCloseup;
    public Sprite memoOne;
    public Sprite memoTwo;
    public Sprite drawerKeypad;
    public Sprite drawerWithFilm;
    public Sprite drawerEmpty;

    [Header("왼쪽 벽 지도")]
    public Sprite map;
    public Sprite mapWithFilm;

    [Header("출입문")]
    public Sprite doorKeypad;

    [Header("인벤토리 아이콘")]
    public Sprite filmItem;

    public bool IsReady =>
        overview != null &&
        leftWall != null &&
        rightWall != null &&
        rightWallDrawerOpened != null &&
        door != null &&
        newspaperOne != null &&
        newspaperTwo != null &&
        crosswordCloseup != null &&
        memoOne != null &&
        memoTwo != null &&
        drawerKeypad != null &&
        drawerWithFilm != null &&
        drawerEmpty != null &&
        map != null &&
        mapWithFilm != null &&
        doorKeypad != null &&
        filmItem != null;
}
