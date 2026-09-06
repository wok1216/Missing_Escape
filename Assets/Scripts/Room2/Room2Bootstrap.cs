using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room2Bootstrap : MonoBehaviour
{
    public Room2GameController Controller { get; private set; }
    public Room2View View { get; private set; }
    public RoomCountdownTimer Timer { get; private set; }
    public RoomExitOverlay ExitOverlay { get; private set; }
    private bool transitionStarted;

    private void ContinueToRoom3()
    {
        if (transitionStarted || ExitOverlay == null || !ExitOverlay.IsVisible ||
            RoomCountdownTimer.SharedRemainingSeconds <= 0f ||
            !Application.CanStreamedLevelBeLoaded("Room3")) return;
        transitionStarted = true;
        InventoryManager.Instance?.CloseInventory();
        SceneManager.LoadScene("Room3");
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateInRoom2()
    {
        EnsureForActiveScene();
    }

    public static Room2Bootstrap EnsureForActiveScene()
    {
        if (SceneManager.GetActiveScene().name != "Room2")
            return null;

        Room2Bootstrap existing = FindFirstObjectByType<Room2Bootstrap>();
        if (existing != null)
        {
            existing.Initialize();
            return existing;
        }

        GameObject root = new GameObject("Room2Bootstrap");
        Room2Bootstrap bootstrap = root.AddComponent<Room2Bootstrap>();
        bootstrap.Initialize();
        return bootstrap;
    }

    private void Awake()
    {
        if (SceneManager.GetActiveScene().name == "Room2" && Controller == null)
            Initialize();
    }

    private void Initialize()
    {
        if (Controller != null)
            return;

        EnsureRenderingCamera();
        InventoryManager inventory = InventoryManager.GetOrCreate();
        Room2ImageLibrary library = Resources.Load<Room2ImageLibrary>("Room2ImageLibrary");
        Controller = new Room2GameController(inventory, inventorySpriteResolver: library != null ? library.InventoryInspectionFor : null);
        ExitOverlay = gameObject.AddComponent<RoomExitOverlay>();
        ExitOverlay.Initialize(2, ContinueToRoom3);
        View = gameObject.AddComponent<Room2View>();
        View.Initialize(Controller, inventory, library, () =>
        {
            if (RoomCountdownTimer.SharedRemainingSeconds <= 0f) return;
            View.ExitConfirmationVisible = true;
            ExitOverlay.Show();
        });
        Timer = gameObject.AddComponent<RoomCountdownTimer>();
        Timer.Initialize(60f * 60f, () =>
        {
            inventory.CloseInventory();
            Debug.LogWarning("2번 방: 전체 제한 시간 종료", this);
        }, () =>
        {
            // Restart the whole run so consumed carryover items and room progress cannot diverge.
            inventory.gameObject.SetActive(false);
            Destroy(inventory.gameObject);
            SceneManager.LoadScene("HorrorRoom");
        });
    }

    private static void EnsureRenderingCamera()
    {
        if (FindFirstObjectByType<Camera>() != null)
            return;

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
    }

    // Explicit editor-test fixture only. Runtime entry never supplies missing carryover.
#if UNITY_EDITOR
    public static void SeedRoom1CarryoverForStandaloneStart(
        IInventoryAccess inventory, Room1ImageLibrary room1Images)
    {
        if (inventory == null)
            throw new System.ArgumentNullException(nameof(inventory));

        inventory.AddItemOnce(InventoryItemType.Phone, room1Images != null ? room1Images.phoneItem : null);
        inventory.AddItemOnce(InventoryItemType.USB, room1Images != null ? room1Images.usbItem : null);
        inventory.AddItemOnce(InventoryItemType.Newspaper, room1Images != null ? room1Images.newspaperItem : null);
        inventory.AddItemOnce(InventoryItemType.PhotoFragment, room1Images != null ? room1Images.photoFragmentItem : null);
    }
#endif
}
