using UnityEngine;
using UnityEngine.SceneManagement;

public partial class Room5GameController : MonoBehaviour
{
    public static Room5GameController Instance { get; private set; }

    public const float RoomDurationSeconds = 60f * 60f;
    private const string DoyunPassword = "3142";
    private const int MinjunDeskNumber = 3;

    public bool BlackboardOpened { get; private set; }
    public bool InterviewRecordCollected { get; private set; }
    public bool DoyunLockerOpened { get; private set; }
    public bool DoyunLockerUnlocked { get; private set; }
    public bool HasOpenedDoyunLocker { get; private set; }
    public bool CanMoveDesks => HasOpenedDoyunLocker && !MinjunLockerUnlocked && !TimeExpired && !EndingStarted;
    public bool MinjunLockerOpened { get; private set; }

    public void OpenDoyunLocker()
    {
        if (!DoyunLockerUnlocked || TimeExpired || EndingStarted) return;
        DoyunLockerOpened = true;
        HasOpenedDoyunLocker = true;
        roomUI.RefreshCurrentView();
    }

    public void CloseDoyunLocker()
    {
        if (TimeExpired || EndingStarted) return;
        DoyunLockerOpened = false;
        roomUI.RefreshCurrentView();
    }

    public void CloseMinjunLocker()
    {
        if (TimeExpired || EndingStarted) return;
        MinjunLockerOpened = false;
        roomUI.RefreshCurrentView();
    }
    public bool BetrayalNoteCollected { get; private set; }
    public bool MinjunLockerUnlocked { get; private set; }
    public bool StudentIdInspected { get; private set; }
    public bool HasMovedDesk(int number) => number >= 1 && number <= 5 && movedDesks[number];
    public bool EndingStarted { get; private set; }
    public bool TimeExpired { get; private set; }
    public float RemainingSeconds => countdownTimer != null
        ? countdownTimer.RemainingSeconds
        : RoomDurationSeconds;
    public float RemainingRatio => countdownTimer != null ? countdownTimer.RemainingRatio : 1f;
    public int LastMovedDesk { get; private set; }

    private readonly bool[] movedDesks = new bool[6];
    private InventoryManager inventory;
    private Room5ImageLibrary library;
    private Room5ImageNavigationUI roomUI;
    private RoomCountdownTimer countdownTimer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneEntry()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name == "Room5")
            AutoCreateInRoom5();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateInRoom5()
    {
        if (SceneManager.GetActiveScene().name != "Room5")
            return;

        EnsureCameraExists();

        if (FindFirstObjectByType<Room5GameController>() != null)
            return;

        new GameObject("Room5GameController").AddComponent<Room5GameController>();
    }

    private static void EnsureCameraExists()
    {
        if (Camera.main != null || FindFirstObjectByType<Camera>() != null)
            return;

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);

        Camera roomCamera = cameraObject.AddComponent<Camera>();
        roomCamera.clearFlags = CameraClearFlags.SolidColor;
        roomCamera.backgroundColor = Color.black;
        roomCamera.orthographic = true;
        cameraObject.AddComponent<AudioListener>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        inventory = InventoryManager.GetOrCreate();
        library = Resources.Load<Room5ImageLibrary>("Room5ImageLibrary");

        if (library == null || !library.IsReady)
        {
            Debug.LogError("5번 방 이미지 라이브러리를 불러오지 못했습니다. Tools > Room 5 > Create or Update Scene을 실행하세요.", this);
            return;
        }

        roomUI = gameObject.AddComponent<Room5ImageNavigationUI>();
        roomUI.Initialize(this, inventory, library);
        countdownTimer = gameObject.AddComponent<RoomCountdownTimer>();
        countdownTimer.Initialize(RoomDurationSeconds, ExpireTime, RestartRoom);
        Debug.Log("5번 방 시작: 전체 방에서 공유하는 제한 시간은 1시간입니다.", this);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void OpenBlackboard()
    {
        if (BlackboardOpened)
        {
            roomUI.ShowMessage("열린 칠판 뒤에 숨겨져 있던 글씨가 보인다.");
            return;
        }

        BlackboardOpened = true;
        roomUI.RefreshCurrentView();
        roomUI.ShowMessage("칠판이 옆으로 열렸다. 뒤쪽에 누군가 남긴 글씨가 있다.");
        Debug.Log("5번 방 단서 확인: 숨겨진 칠판 글씨", this);
    }

    public void CollectInterviewRecord()
    {
        if (TimeExpired || EndingStarted || InterviewRecordCollected) return;

        if (!AddInventoryItem(InventoryItemType.InterviewRecord, library.interviewRecordItem)) return;
        InterviewRecordCollected = true;
        roomUI.RefreshCurrentView();
        roomUI.ShowMessage("면담 기록을 인벤토리에 넣었다.");
        Debug.Log("5번 방 아이템 획득: 면담 기록", this);
    }

    public bool MatchesDoyunPassword(string value) => value == DoyunPassword;

    public bool SubmitDoyunPassword(string enteredPassword)
    {
        if (TimeExpired || EndingStarted) return false;
        if (!MatchesDoyunPassword(enteredPassword))
        {
            roomUI.ShowMessage("비밀번호가 틀렸다. 네 자리 단서를 다시 확인하자.");
            return false;
        }

        DoyunLockerUnlocked = true;
        roomUI.RefreshCurrentView();
        roomUI.ShowMessage("3142. 도윤의 사물함이 열렸다.");
        Debug.Log("5번 방 진행: 도윤 사물함 3142 해제", this);
        return true;
    }

    public void CollectBetrayalNote()
    {
        if (TimeExpired || EndingStarted) return;
        if (!DoyunLockerOpened)
        {
            roomUI.ShowMessage("도윤의 사물함이 잠겨 있다.");
            return;
        }

        if (!BetrayalNoteCollected)
        {
            if (!AddInventoryItem(InventoryItemType.BetrayalNote, library.betrayalNoteItem)) return;
            BetrayalNoteCollected = true;
            roomUI.RefreshCurrentView();
            roomUI.ShowDeskInstruction();
            Debug.Log("5번 방 아이템 획득: 배신 쪽지", this);
        }

        roomUI.ShowMessage("구겨진 쪽지를 획득했다.");
    }

    public bool MoveDesk(int deskNumber)
    {
        if (deskNumber < 1 || deskNumber > 5 || !HasOpenedDoyunLocker || TimeExpired || EndingStarted)
            return false;

        if (MinjunLockerUnlocked)
            return deskNumber == MinjunDeskNumber;

        if (movedDesks[deskNumber])
        {
            roomUI.ShowMessage("이미 움직여 본 책상이다.");
            return deskNumber == MinjunDeskNumber;
        }

        movedDesks[deskNumber] = true;
        LastMovedDesk = deskNumber;
        roomUI.RefreshCurrentView();

        if (deskNumber == MinjunDeskNumber)
        {
            MinjunLockerUnlocked = true;
            roomUI.ShowMessage("민준의 책상 아래 장치가 움직였다. 민준의 캐비넷이 열렸습니다.");
            Debug.Log("5번 방 진행: 민준 책상 확인, 민준 캐비넷 잠금 해제", this);
            return true;
        }

        DeductSeconds(60f);
        roomUI.ShowMessage("민준의 책상을 움직이시오. 다른 사람 책상을 움직이면 시간이 1분 차감됩니다.");
        Debug.LogWarning($"5번 방 오답: {deskNumber}번 책상, 1분 차감", this);
        return false;
    }

    public void OpenMinjunLocker()
    {
        if (!MinjunLockerUnlocked)
        {
            roomUI.ShowMessage("민준의 캐비넷은 잠겨 있다. 민준의 책상을 찾아 움직여야 한다.");
            return;
        }

        if (TimeExpired || EndingStarted) return;
        MinjunLockerOpened = true;
        roomUI.RefreshCurrentView();
    }

    public void InspectStudentId()
    {
        if (!MinjunLockerOpened || TimeExpired || EndingStarted) return;
        StudentIdInspected = true;
        roomUI.ShowStudentId();
    }

    public void BeginEnding()
    {
        if (!StudentIdInspected || EndingStarted || TimeExpired || RemainingSeconds <= 0f)
            return;

        EndingStarted = true;
        countdownTimer?.StopTimer();
        inventory.CloseInventory();
        roomUI.ShowEnding();
        Debug.Log("5번 방 클리어: 경찰 전환 및 플래시백 엔딩 시작", this);
    }

    public void DeductSeconds(float seconds)
    {
        if (TimeExpired || EndingStarted)
            return;

        countdownTimer?.DeductSeconds(seconds);
    }

    public void RestartRoom()
    {
        if (EndingStarted)
            RoomCountdownTimer.ResetSharedSession(RoomDurationSeconds);

        if (inventory != null)
        {
            inventory.RemoveItem(InventoryItemType.InterviewRecord);
            inventory.RemoveItem(InventoryItemType.BetrayalNote);
            inventory.RemoveItem(InventoryItemType.StudentId);
            inventory.CloseInventory();
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ExpireTime()
    {
        if (TimeExpired)
            return;

        TimeExpired = true;
        inventory.CloseInventory();
        Debug.LogWarning("5번 방 실패: 제한 시간 종료", this);
    }

    private bool AddInventoryItem(InventoryItemType type, Sprite sprite)
    {
        if (inventory.HasItem(type) || inventory.AddItem(type, sprite)) return true;
        roomUI.ShowMessage("인벤토리에 빈칸이 없다.");
        return false;
    }

}
