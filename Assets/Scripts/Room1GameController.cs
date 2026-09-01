using UnityEngine;
using UnityEngine.SceneManagement;

public class Room1GameController : MonoBehaviour
{
    public static Room1GameController Instance { get; private set; }

    public bool NewspaperRead { get; private set; }
    public bool LeftDrawerOpen { get; private set; }
    public bool RightDrawerOpen { get; private set; }

    /// <summary>
    /// Compatibility state for the right drawer that contains the USB.
    /// This is not a shared state for both Desk drawers.
    /// </summary>
    public bool DrawerOpened => RightDrawerOpen;
    public bool PhoneUnlocked { get; private set; }
    public bool DoorUnlocked { get; private set; }
    public bool RoomCleared { get; private set; }
    public bool PhoneCollected => inventory != null && inventory.HasItem(InventoryItemType.Phone);
    public bool UsbCollected => inventory != null && inventory.HasItem(InventoryItemType.USB);
    public bool NewspaperCollected => inventory != null && inventory.HasItem(InventoryItemType.Newspaper);
    public bool PhotoFragmentCollected => inventory != null && inventory.HasItem(InventoryItemType.PhotoFragment);

    private const string PhonePassword = "0004";

    private InventoryManager inventory;
    private IRoom1View roomUI;
    private Room1ImageLibrary imageLibrary;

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
        inventory.ItemUsed += HandleItemUsed;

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

        Debug.Log("1번 방 시작: 신문과 휴대전화 단서를 확인하고 USB를 챙겨 출구를 해결하세요.", this);
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.ItemCombined -= HandleItemCombined;
            inventory.ItemUsed -= HandleItemUsed;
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
        ShowMessage(RightDrawerOpen
            ? "열린 오른쪽 서랍 안에서 USB가 보인다."
            : "낡은 책상이다. 양쪽 첫 번째 서랍을 살펴볼 수 있다.");
    }

    /// <summary>
    /// Opens the right/USB drawer for compatibility with existing ROOM1 callers.
    /// </summary>
    public void OpenDrawer()
    {
        if (RightDrawerOpen)
        {
            ShowMessage("오른쪽 서랍은 이미 열려 있다.");
            return;
        }

        RightDrawerOpen = true;
        roomUI.SetDrawerOpened(true);
        ShowMessage("오른쪽 서랍을 열었다. 안에 USB가 있다.");
        Debug.Log("1번 방 진행: 오른쪽 서랍 열림", this);
    }

    public void ToggleLeftDrawer()
    {
        LeftDrawerOpen = !LeftDrawerOpen;
        ShowMessage(LeftDrawerOpen ? "왼쪽 서랍을 열었다." : "왼쪽 서랍을 닫았다.");
    }

    public void ToggleRightDrawer()
    {
        RightDrawerOpen = !RightDrawerOpen;
        roomUI.SetDrawerOpened(RightDrawerOpen);
        ShowMessage(RightDrawerOpen ? "오른쪽 서랍을 열었다." : "오른쪽 서랍을 닫았다.");
    }

    public Room1FieldItemAcquisitionResult AcquirePhone()
    {
        return AcquireRoomItem(InventoryItemType.Phone,
            imageLibrary != null ? imageLibrary.phoneItem : null);
    }

    public Room1FieldItemAcquisitionResult AcquireUsb()
    {
        return AcquireRoomItem(InventoryItemType.USB,
            imageLibrary != null ? imageLibrary.usbItem : null);
    }

    public Room1FieldItemAcquisitionResult AcquireNewspaper()
    {
        return AcquireRoomItem(InventoryItemType.Newspaper,
            imageLibrary != null ? imageLibrary.newspaperItem : null);
    }

    public Room1FieldItemAcquisitionResult AcquirePhotoFragment()
    {
        return AcquireRoomItem(InventoryItemType.PhotoFragment,
            imageLibrary != null ? imageLibrary.photoFragmentItem : null);
    }

    public void OpenPhone()
    {
        ReportAcquisition(AcquirePhone(), "휴대전화");
        roomUI.ShowPhone(PhoneUnlocked);
    }

    public Room1FieldItemAcquisitionResult CollectUsb()
    {
        Room1FieldItemAcquisitionResult result = AcquireUsb();
        ReportAcquisition(result, "USB");
        return result;
    }

    public void CollectPhotoFragment()
    {
        ReportAcquisition(AcquirePhotoFragment(), "오래된 단체사진의 왼쪽 조각");
        ShowMessage("흐릿한 오래된 단체사진의 왼쪽 조각이다. 다음 방에서도 필요할 것 같다.");
    }

    public bool SubmitPhonePassword(string enteredPassword)
    {
        if (enteredPassword != PhonePassword)
        {
            ShowMessage("비밀번호가 틀렸다. 힌트는 ‘사라진 사람의 수’다.");
            return false;
        }

        if (!PhoneUnlocked)
        {
            PhoneUnlocked = true;
            Debug.Log("1번 방 진행: 휴대전화 암호 0004 해제", this);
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

    public void TryExitRoom()
    {
        if (!DoorUnlocked)
        {
            ShowMessage("문은 굳게 잠겨 있다. 전자 잠금장치가 반응하지 않는다.");
            return;
        }

        if (!PhoneCollected || !UsbCollected || !NewspaperCollected || !PhotoFragmentCollected)
        {
            ShowMessage("다음 방으로 가기 전에 휴대전화, USB, 신문, 오래된 단체사진의 왼쪽 조각을 모두 챙겨야 한다.");
            return;
        }

        if (RoomCleared)
            return;

        RoomCleared = true;
        roomUI.ShowRoomClear();
        Debug.Log("1번 방 클리어!", this);
    }

    public void ReadNewspaper()
    {
        ReportAcquisition(AcquireNewspaper(), "신문");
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

    private void HandleItemUsed(InventoryItemType type)
    {
        switch (type)
        {
            case InventoryItemType.WholeNewspaper:
            case InventoryItemType.Newspaper:
                ReadNewspaper();
                break;
            case InventoryItemType.Phone:
                roomUI.ShowPhone(PhoneUnlocked);
                break;
            case InventoryItemType.USB:
                ShowMessage("ROOM 1에서 찾은 USB다. 다음 방의 컴퓨터에 연결할 수 있을 것 같다.");
                break;
        }
    }

    private Room1FieldItemAcquisitionResult AcquireRoomItem(InventoryItemType type, Sprite sprite)
    {
        return Room1FieldItemAcquisition.Acquire(inventory, type, sprite);
    }

    private void ReportAcquisition(Room1FieldItemAcquisitionResult result, string itemName)
    {
        if (result != Room1FieldItemAcquisitionResult.Acquired)
            return;

        roomUI.ShowMessage($"{itemName}을(를) 인벤토리에 넣었다.");
        Debug.Log($"1번 방 아이템 획득: {itemName}", this);
    }

    private void ShowMessage(string message)
    {
        roomUI.ShowMessage(message);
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
