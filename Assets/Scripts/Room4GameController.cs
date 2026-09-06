using UnityEngine;
using UnityEngine.SceneManagement;

public class Room4GameController : MonoBehaviour
{
    public static Room4GameController Instance { get; private set; }

    public const float SessionDurationSeconds = 60f * 60f;

    public bool DrawerOpened { get; private set; }
    public bool DrawerUnlocked { get; private set; }
    private bool roomTransitionStarted;
    public bool FilmCollected { get; private set; }
    public bool FilmPlacedOnMap { get; private set; }
    public bool FilmOverlayVisible { get; private set; }

    public void ToggleMapFilm()
    {
        if (!FilmPlacedOnMap || !roomUI.IsMapView || TimeExpired || RoomCleared || RemainingSeconds <= 0f) return;
        FilmOverlayVisible = !FilmOverlayVisible;
        roomUI.RefreshCurrentView();
    }
    public bool DoorUnlocked { get; private set; }
    public bool RoomCleared { get; private set; }
    public bool TimeExpired { get; private set; }

    public float RemainingSeconds => countdownTimer != null
        ? countdownTimer.RemainingSeconds
        : RoomCountdownTimer.SharedRemainingSeconds;
    public float RemainingRatio => countdownTimer != null ? countdownTimer.RemainingRatio : 1f;

    private InventoryManager inventory;
    private Room4ImageLibrary library;
    private Room4PuzzleSettings settings;
    private Room4ImageNavigationUI roomUI;
    private RoomCountdownTimer countdownTimer;

#if UNITY_EDITOR
    private string testDrawerPassword;
    private string testDoorPassword;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneEntry()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name == "Room4")
            AutoCreateInRoom4();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateInRoom4()
    {
        if (SceneManager.GetActiveScene().name != "Room4")
            return;

        EnsureCameraExists();

        if (FindFirstObjectByType<Room4GameController>() == null)
            new GameObject("Room4GameController").AddComponent<Room4GameController>();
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
        library = Resources.Load<Room4ImageLibrary>("Room4ImageLibrary");
        settings = Resources.Load<Room4PuzzleSettings>("Room4PuzzleSettings");

        if (library == null || !library.IsReady)
        {
            Debug.LogError("4번 방 이미지 연결이 완성되지 않았습니다. Tools > Room 4 > Create or Update Scene을 실행하세요.", this);
            return;
        }

        if (settings == null)
        {
            Debug.LogError("Room4PuzzleSettings를 불러오지 못했습니다. Tools > Room 4 > Create or Update Scene을 실행하세요.", this);
            return;
        }

        roomUI = gameObject.AddComponent<Room4ImageNavigationUI>();
        roomUI.Initialize(this, inventory, library, settings);

        inventory.ItemDragReleased += HandleItemDragReleased;
        countdownTimer = gameObject.AddComponent<RoomCountdownTimer>();
        countdownTimer.Initialize(SessionDurationSeconds, ExpireTime, RestartRoom);
        Debug.Log("4번 방 시작: 전체 방에서 공유하는 1시간 타이머를 이어서 사용합니다.", this);
    }

    private void OnDestroy()
    {
        if (inventory != null)
            inventory.ItemDragReleased -= HandleItemDragReleased;

        if (Instance == this)
            Instance = null;
    }

    public bool SubmitDrawerPassword(string enteredPassword)
    {
        string correctPassword = GetDrawerPassword();
        if (!IsDigitPassword(correctPassword, 4))
        {
            roomUI.ShowMessage("서랍 비밀번호가 아직 설정되지 않았습니다. Room4PuzzleSettings에 숫자 네 자리를 입력하세요.");
            return false;
        }

        if (enteredPassword != correctPassword)
        {
            roomUI.ShowMessage("서랍 비밀번호가 틀렸다. 신문의 낱말퀴즈와 메모를 다시 확인하자.");
            return false;
        }

        DrawerUnlocked = true;
        DrawerOpened = true;
        roomUI.ShowMessage("잠금이 풀렸다.");
        Debug.Log("4번 방 진행: 서랍 잠금 해제", this);
        return true;
    }

    public void ToggleDrawer()
    {
        if (!DrawerUnlocked || FilmCollected || TimeExpired) return;
        DrawerOpened = !DrawerOpened;
        roomUI.RefreshCurrentView();
    }

    public void CollectFilm()
    {
        if (!DrawerOpened)
        {
            roomUI.ShowMessage("서랍이 잠겨 있다.");
            return;
        }

        if (!FilmCollected)
        {
            if (!inventory.HasItem(InventoryItemType.Film) &&
                !inventory.AddItem(InventoryItemType.Film, library.filmItem))
            {
                roomUI.ShowMessage("인벤토리에 빈칸이 없다.");
                return;
            }
            FilmCollected = true;
            Debug.Log("4번 방 아이템 획득: 투명 필름", this);
        }

        roomUI.RefreshCurrentView();
        roomUI.ShowMessage("투명 필름을 획득했다.");
    }

    public bool TryPlaceFilmOnMap()
    {
        if (TimeExpired || RoomCleared || RemainingSeconds <= 0f) return false;
        if (FilmPlacedOnMap)
        {
            return true;
        }

        if (!FilmCollected || !inventory.HasItem(InventoryItemType.Film))
        {
            roomUI.ShowMessage("지도 위에 올려볼 얇고 투명한 물건이 필요하다.");
            return false;
        }

        if (!roomUI.IsMapView)
        {
            roomUI.ShowMessage("필름을 사용할 곳이 아니다. 왼쪽 벽의 지도를 확대해 보자.");
            return false;
        }

        FilmPlacedOnMap = true;
        FilmOverlayVisible = true;
        inventory.RemoveItem(InventoryItemType.Film);
        roomUI.RefreshCurrentView();
        roomUI.ClearMessage();
        Debug.Log($"4번 방 단서 확인: 지도 필름 {settings.firstMapClue}, {settings.secondMapClue}", this);
        return true;
    }

    public bool SubmitDoorPassword(string enteredPassword)
    {
        string correctPassword = GetDoorPassword();
        if (!IsDigitPassword(correctPassword, 4))
        {
            roomUI.ShowMessage("출입문 비밀번호가 아직 설정되지 않았습니다. Room4PuzzleSettings에 숫자 네 자리를 입력하세요.");
            return false;
        }

        if (enteredPassword != correctPassword)
        {
            roomUI.ShowMessage("출입문 비밀번호가 틀렸다. 지도와 필름에서 얻은 글자를 다시 대조하자.");
            return false;
        }

        DoorUnlocked = true;
        return true;
    }

    public void TryExitRoom()
    {
        if (!DoorUnlocked || RoomCleared || TimeExpired || RemainingSeconds <= 0f) return;
        RoomCleared = true;
        inventory.CloseInventory();
        roomUI.ShowRoomClear();
    }

    public void MoveToNextRoom()
    {
        if (!RoomCleared || roomTransitionStarted || RoomCountdownTimer.SharedRemainingSeconds <= 0f)
            return;

        if (Application.CanStreamedLevelBeLoaded("Room5"))
        {
            roomTransitionStarted = true;
            inventory.CloseInventory();
            SceneManager.LoadScene("Room5");
            return;
        }

        roomUI.HideRoomClear();
        roomUI.ShowMessage("Room5 Scene을 찾지 못했습니다. Build Settings에서 Room5를 활성화하세요.");
    }

    public void RestartRoom()
    {
        if (inventory != null)
        {
            inventory.RemoveItem(InventoryItemType.Film);
            inventory.CloseInventory();
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void ExpireTime()
    {
        if (TimeExpired)
            return;

        TimeExpired = true;
        inventory?.CloseInventory();
        Debug.LogWarning("4번 방 실패: 전체 제한 시간 종료", this);
    }

    private void HandleItemDragReleased(InventoryItemType type, Vector2 screenPosition)
    {
        if (type == InventoryItemType.Film && roomUI != null &&
            roomUI.IsFilmDropTarget(screenPosition))
            TryPlaceFilmOnMap();
    }

    private string GetDrawerPassword()
    {
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(testDrawerPassword))
            return testDrawerPassword;
#endif
        return settings != null ? settings.drawerPassword : string.Empty;
    }

    private string GetDoorPassword()
    {
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(testDoorPassword))
            return testDoorPassword;
#endif
        return settings != null ? settings.doorPassword : string.Empty;
    }

    private static bool IsDigitPassword(string value, int requiredLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length != requiredLength)
            return false;

        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]))
                return false;
        }

        return true;
    }

#if UNITY_EDITOR
    public void ConfigurePasswordsForSmokeTest(string drawerPassword, string doorPassword)
    {
        testDrawerPassword = drawerPassword;
        testDoorPassword = doorPassword;
    }
#endif
}
