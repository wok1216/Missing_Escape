using UnityEngine;
using UnityEngine.SceneManagement;

public partial class Room1GameController : MonoBehaviour
{
    public static Room1GameController Instance { get; private set; }

    public bool NewspaperRead { get; private set; }
    public bool LeftDrawerOpen { get; private set; }
    public bool RightDrawerOpen { get; private set; }
    public bool DrawerOpened => RightDrawerOpen;
    public bool LeftDrawerCompleted { get; private set; }
    public bool RightDrawerCompleted { get; private set; }
    public bool PhoneUnlocked { get; private set; }
    public bool DoorUnlocked { get; private set; }
    public bool RoomCleared { get; private set; }
    public bool PhoneCollected => inventory != null && inventory.HasItem(InventoryItemType.Phone);
    public bool UsbCollected => inventory != null && inventory.HasItem(InventoryItemType.USB);
    public bool NewspaperCollected => inventory != null && inventory.HasItem(InventoryItemType.Newspaper);
    public bool PhotoFragmentCollected => inventory != null && inventory.HasItem(InventoryItemType.PhotoFragment);

    public const string NextRoomSceneName = "Room2";

    private const string PhonePassword = "5711";
    private const string DoorPassword = "736";
    private const float RoomDurationSeconds = 60f * 60f;

    private InventoryManager inventory;
    private IRoom1View roomUI;
    private Room1ImageLibrary imageLibrary;
    private RoomCountdownTimer countdownTimer;
    private bool roomTransitionStarted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneEntry()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "HorrorRoom") AutoCreateInHorrorRoom();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateInHorrorRoom()
    {
        if (SceneManager.GetActiveScene().name != "HorrorRoom")
            return;

        if (FindFirstObjectByType<Room1GameController>() != null)
            return;

        GameObject controllerObject = new GameObject("Room1GameController");
        controllerObject.AddComponent<Room1GameController>();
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
        inventory.ItemCombined += HandleItemCombined;
        inventory.ItemActivated += HandleItemActivated;

        HideOriginalWorldItem("Torn_newspaper");
        HideOriginalWorldItem("Torn_piece");

        imageLibrary = Resources.Load<Room1ImageLibrary>("Room1ImageLibrary");
        if (imageLibrary != null && imageLibrary.IsReady)
        {
            Room1ImageNavigationUI imageUI = gameObject.AddComponent<Room1ImageNavigationUI>();
            roomUI = imageUI;
            imageUI.Initialize(this, inventory, imageLibrary);
            Debug.Log("1번 방 이미지 화면 전환 UI를 불러왔습니다.", this);
        }
        else
        {
            Sprite tornNewspaperSprite = FindSceneSprite("Torn_newspaper");
            Sprite tornPieceSprite = FindSceneSprite("Torn_piece");
            Room1PrototypeUI prototypeUI = gameObject.AddComponent<Room1PrototypeUI>();
            roomUI = prototypeUI;
            prototypeUI.Initialize(this, inventory, tornNewspaperSprite, tornPieceSprite);
            Debug.LogWarning("1번 방 이미지 라이브러리가 없어 기존 도형 프로토타입을 표시합니다.", this);
        }

        countdownTimer = gameObject.AddComponent<RoomCountdownTimer>();
        countdownTimer.Initialize(RoomDurationSeconds, HandleTimeExpired, RestartRoom);

        Debug.Log("1번 방 시작: 신문과 휴대전화 단서를 확인하고 USB를 챙겨 출구를 해결하세요.", this);
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.ItemCombined -= HandleItemCombined;
            inventory.ItemActivated -= HandleItemActivated;
        }

        if (Instance == this)
            Instance = null;
    }

    public void CollectNewspaperItem(InventoryItemType type, Sprite sprite)
    {
        if (inventory.HasItem(type))
        {
            roomUI.ShowMessage("이미 챙긴 물건이다.");
            return;
        }

        if (!inventory.AddItem(type, sprite))
            return;

        string itemName = type == InventoryItemType.TornNewspaper ? "찢어진 신문" : "신문 조각";
        roomUI.HideCollectible(type);
        roomUI.ShowMessage($"{itemName}을(를) 인벤토리에 넣었다.");
    }

    public void InspectCorpse()
    {
        ShowMessage("비닐 위의 시신. 신문에 실린 마지막 실종자와 인상착의가 닮았다.");
    }

    public void InspectTools()
    {
        ShowMessage("핏자국이 남은 도구들이다. 이곳이 단순한 감금 장소는 아닌 듯하다.");
    }

    public void InspectDesk()
    {
        ShowMessage(DrawerOpened
            ? "열린 서랍 안에서 휴대전화가 보인다."
            : "낡은 책상이다. 가운데 서랍이 잠겨 있다.");
    }

    public void OpenDrawer()
    {
        if (DrawerOpened)
        {
            ShowMessage("서랍은 이미 열려 있다.");
            return;
        }

        RightDrawerOpen = true;
        roomUI.SetDrawerOpened(true);
        ShowMessage("서랍을 열었다. 안에 USB가 있다.");
        Debug.Log("1번 방 진행: 서랍 열림", this);
    }

    public void ToggleLeftDrawer()
    {
        LeftDrawerOpen = !LeftDrawerOpen;
        roomUI.SetDrawerOpened(RightDrawerOpen);
    }

    public void ToggleRightDrawer()
    {
        RightDrawerOpen = !RightDrawerOpen;
        roomUI.SetDrawerOpened(RightDrawerOpen);
    }

    public void OpenPhone()
    {
        UsePhone();
    }

    public void UsePhone()
    {
        roomUI.ShowPhone(PhoneUnlocked);
    }

    public void CollectUsb()
    {
        if (RightDrawerCompleted) return;
        CollectRoomItem(InventoryItemType.USB, imageLibrary != null ? imageLibrary.usbItem : null, "USB");
        if (UsbCollected)
        {
            RightDrawerCompleted = true;
            RightDrawerOpen = true;
            roomUI.SetDrawerOpened(true);
        }
    }

    public void CollectPhotoFragment()
    {
        if (LeftDrawerCompleted) return;
        CollectRoomItem(InventoryItemType.PhotoFragment,
            imageLibrary != null ? imageLibrary.photoFragmentItem : null, "오래된 사진 조각");
        if (PhotoFragmentCollected)
        {
            LeftDrawerCompleted = true;
            LeftDrawerOpen = true;
            roomUI.SetDrawerOpened(RightDrawerOpen);
        }
    }

    public bool SubmitPhonePassword(string enteredPassword)
    {
        if (enteredPassword != PhonePassword)
        {
            ShowMessage("비밀번호가 틀렸다. 잠금화면의 힌트대로 To Do List를 다시 살펴보자.");
            return false;
        }

        if (!PhoneUnlocked)
        {
            PhoneUnlocked = true;
            Debug.Log("1번 방 진행: 휴대전화 암호 5711 해제", this);
        }

        roomUI.ShowPhoneHome();
        return true;
    }

    public void UnlockDoorFromPhone()
    {
        if (!PhoneUnlocked)
        {
            ShowMessage("먼저 휴대전화의 잠금을 풀어야 한다.");
            return;
        }

        if (DoorUnlocked)
        {
            ShowMessage("문은 이미 열려 있다.");
            return;
        }

        DoorUnlocked = true;
        roomUI.SetDoorUnlocked(true);
        ShowMessage("휴대전화에서 ‘찰칵’ 소리가 났다. 출입문 잠금이 해제됐다.");
        Debug.Log("1번 방 진행: 출입문 잠금 해제", this);
    }

    public bool SubmitDoorPassword(string enteredPassword)
    {
        if (enteredPassword != DoorPassword)
        {
            ShowMessage("문 비밀번호가 틀렸다. 휴대전화 갤러리의 격자 힌트를 다시 확인하자.");
            return false;
        }

        if (!DoorUnlocked)
        {
            DoorUnlocked = true;
            roomUI.SetDoorUnlocked(true);
            Debug.Log("1번 방 진행: 문 비밀번호 736 해제", this);
        }

        ShowMessage("전자 잠금장치에 초록불이 들어왔다. 이제 문을 열 수 있다.");
        return true;
    }

    public void TryExitRoom()
    {
        if (RoomCountdownTimer.HasSharedSession && RoomCountdownTimer.SharedRemainingSeconds <= 0f) return;
        if (!DoorUnlocked)
        {
            ShowMessage("문은 굳게 잠겨 있다. 전자 잠금장치가 반응하지 않는다.");
            return;
        }

        if (!UsbCollected || !PhotoFragmentCollected)
        {
            ShowMessage("아직 확인하지 않은 게 있는 것 같다.");
            return;
        }

        if (RoomCleared)
            return;

        RoomCleared = true;
        inventory?.CloseInventory();
        roomUI.ShowRoomClear();
        Debug.Log("1번 방 클리어!", this);
    }

    public void ContinueToRoom2()
    {
        if (!RoomCleared || roomTransitionStarted || RoomCountdownTimer.SharedRemainingSeconds <= 0f)
            return;

        roomTransitionStarted = true;
        inventory?.CloseInventory();
        SceneManager.LoadScene(NextRoomSceneName);
    }

    public void ReadNewspaper()
    {
        NewspaperRead = true;
        roomUI.ShowNewspaper();
        Debug.Log("1번 방 단서 확인: 실종자는 총 4명", this);
    }

    private void HandleItemCombined(InventoryItemType type)
    {
        if (type != InventoryItemType.WholeNewspaper)
            return;

        roomUI.ShowMessage("신문이 완성됐다. 완성된 신문 칸을 한 번 더 눌러 내용을 읽자.");
    }

    private void HandleItemActivated(InventoryItemType type)
    {
        if (type == InventoryItemType.Phone)
            roomUI.ShowPhone(PhoneUnlocked);
    }

    private void CollectRoomItem(InventoryItemType type, Sprite sprite, string itemName)
    {
        Room1FieldItemAcquisitionResult result = Room1FieldItemAcquisition.Acquire(inventory, type, sprite);
        if (result == Room1FieldItemAcquisitionResult.AlreadyOwned)
            return;
        if (result != Room1FieldItemAcquisitionResult.Acquired)
        {
            roomUI.ShowMessage("인벤토리에 빈칸이 없어 획득하지 못했다.");
            return;
        }

        roomUI.ShowMessage($"{itemName}을(를) 인벤토리에 넣었다.");
        Debug.Log($"1번 방 아이템 획득: {itemName}", this);
    }

    private void ShowMessage(string message)
    {
        roomUI.ShowMessage(message);
    }

    private void HandleTimeExpired()
    {
        roomUI.ShowMessage("전체 제한 시간 1시간이 모두 지났다. 게임을 다시 시작해야 한다.");
        Debug.LogWarning("게임 실패: 전체 제한 시간 종료", this);
    }

    private void RestartRoom()
    {
        if (inventory != null)
        {
            inventory.RemoveItem(InventoryItemType.TornNewspaper);
            inventory.RemoveItem(InventoryItemType.TornPiece);
            inventory.RemoveItem(InventoryItemType.WholeNewspaper);
            inventory.RemoveItem(InventoryItemType.Phone);
            inventory.RemoveItem(InventoryItemType.USB);
            inventory.RemoveItem(InventoryItemType.Newspaper);
            inventory.RemoveItem(InventoryItemType.PhotoFragment);
            inventory.CloseInventory();
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private static Sprite FindSceneSprite(string objectName)
    {
        SpriteRenderer[] renderers = Resources.FindObjectsOfTypeAll<SpriteRenderer>();

        foreach (SpriteRenderer renderer in renderers)
        {
            if (renderer.gameObject.scene.IsValid() && renderer.gameObject.name == objectName)
                return renderer.sprite;
        }

        return null;
    }

    private static void HideOriginalWorldItem(string objectName)
    {
        SpriteRenderer[] renderers = Resources.FindObjectsOfTypeAll<SpriteRenderer>();

        foreach (SpriteRenderer renderer in renderers)
        {
            if (!renderer.gameObject.scene.IsValid() || renderer.gameObject.name != objectName)
                continue;

            renderer.gameObject.SetActive(false);
        }
    }
}
