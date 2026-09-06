using UnityEngine;

[CreateAssetMenu(fileName = "Room5ImageLibrary", menuName = "Room 5/Image Library")]
public class Room5ImageLibrary : ScriptableObject
{
    [Header("교실 화면")]
    public Sprite overview;
    public Sprite overviewWithoutPaper;
    public Sprite rightWall;
    public Sprite rightWallOpened;
    public Sprite desks;
    public Sprite desksWithoutPaper;
    public Sprite[] movedDesks = new Sprite[5];

    [Header("도윤 사물함")]
    public Sprite lockers;
    public Sprite doyunLocker;
    public Sprite doyunLock;
    public Sprite doyunLockWrong;
    public Sprite doyunLockerWithNote;
    public Sprite noteDetail;

    [Header("민준 사물함")]
    public Sprite minjunLocker;
    public Sprite minjunLockerWithStudentId;
    public Sprite studentIdDetail;

    [Header("면담 기록")]
    public Sprite interviewRecordDetail;
    public Sprite interviewRecordField;

    [Header("인벤토리 아이콘")]
    public Sprite interviewRecordItem;
    public Sprite betrayalNoteItem;
    public Sprite studentIdItem;

    [Header("1시간 공유 타이머")]
    public Sprite timerGauge;
    public Sprite[] walkingFrames;

    public bool IsReady =>
        overview != null &&
        overviewWithoutPaper != null &&
        rightWall != null &&
        rightWallOpened != null &&
        desks != null &&
        desksWithoutPaper != null &&
        movedDesks != null &&
        movedDesks.Length == 5 &&
        System.Array.TrueForAll(movedDesks, sprite => sprite != null) &&
        lockers != null &&
        doyunLocker != null &&
        doyunLock != null &&
        doyunLockerWithNote != null &&
        noteDetail != null &&
        minjunLocker != null &&
        minjunLockerWithStudentId != null &&
        studentIdDetail != null &&
        interviewRecordDetail != null &&
        timerGauge != null &&
        walkingFrames != null &&
        walkingFrames.Length > 0;
}
