using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room3Bootstrap : MonoBehaviour
{
    public Room3GameController Controller { get; private set; }
    public Room3View View { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreateInRoom3()
    {
        EnsureForActiveScene();
    }

    public static Room3Bootstrap EnsureForActiveScene()
    {
        if (SceneManager.GetActiveScene().name != "Room3")
            return null;

        Room3Bootstrap existing = FindFirstObjectByType<Room3Bootstrap>();
        if (existing != null)
        {
            existing.Initialize();
            return existing;
        }

        GameObject root = new GameObject("Room3Bootstrap");
        Room3Bootstrap bootstrap = root.AddComponent<Room3Bootstrap>();
        bootstrap.Initialize();
        return bootstrap;
    }

    private void Awake()
    {
        if (SceneManager.GetActiveScene().name == "Room3" && Controller == null)
            Initialize();
    }

    private void Initialize()
    {
        if (Controller != null)
            return;

        EnsureRenderingCamera();
        InventoryManager inventory = InventoryManager.GetOrCreate();
        Room3ImageLibrary library = Resources.Load<Room3ImageLibrary>("Room3ImageLibrary");
        if (Application.isPlaying && inventory.ItemCount == 0)
            SeedRoom2CarryoverForStandaloneStart(
                inventory,
                Resources.Load<Room1ImageLibrary>("Room1ImageLibrary"),
                Resources.Load<Room2ImageLibrary>("Room2ImageLibrary"));

        Controller = new Room3GameController(inventory, null,
            itemType => library != null ? library.InventorySpriteFor(itemType) : null);
        View = gameObject.GetComponent<Room3View>();
        if (View == null)
            View = gameObject.AddComponent<Room3View>();
        View.Initialize(Controller, inventory, library);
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

    public static void SeedRoom2CarryoverForStandaloneStart(
        IInventoryAccess inventory,
        Room1ImageLibrary room1Images,
        Room2ImageLibrary room2Images = null)
    {
        if (inventory == null)
            throw new System.ArgumentNullException(nameof(inventory));

        if (InventoryContainsAny(inventory))
            return;

        inventory.AddItemOnce(InventoryItemType.Phone, room1Images != null ? room1Images.phoneItem : null);
        inventory.AddItemOnce(InventoryItemType.Newspaper, room1Images != null ? room1Images.newspaperItem : null);
        inventory.AddItemOnce(InventoryItemType.PhotoFragment, room1Images != null ? room1Images.photoFragmentItem : null);
        inventory.AddItemOnce(InventoryItemType.RightOldPhotoFragment,
            room2Images != null ? room2Images.InventoryInspectionFor(InventoryItemType.RightOldPhotoFragment) : null);
    }

    private static bool InventoryContainsAny(IInventoryAccess inventory)
    {
        foreach (InventoryItemType type in System.Enum.GetValues(typeof(InventoryItemType)))
            if (inventory.HasItem(type))
                return true;
        return false;
    }
}
