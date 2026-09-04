#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class Room2ImageLibraryBuilder
{
    private const string LibraryPath = "Assets/Resources/Room2ImageLibrary.asset";

    [MenuItem("Tools/Room 2/Rebuild Image Library")]
    public static void Rebuild()
    {
        Room2ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room2ImageLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<Room2ImageLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        library.overviewHookAvailable = Load("Assets/Art/Room2/Views/Overview/room2_overview_hook_available.png");
        library.overviewHookCollected = Load("Assets/Art/Room2/Views/Overview/room2_overview_hook_collected.png");
        library.oldMetalHook = Load("Assets/Art/Room2/Layers/room2_old_metal_hook.png");
        library.computerAreaDrawerClosed = Load("Assets/Art/Room2/Views/Computer/room2_computer_area_drawer_closed.png");
        library.computerAreaDrawerOpen = Load("Assets/Art/Room2/Views/Computer/room2_computer_area_drawer_open.png");
        library.rightOldPhotoFragmentDrawerLayer = Load("Assets/Art/Room2/Layers/room2_right_old_photo_fragment_drawer.png");
        library.rightOldPhotoFragmentInventoryInspection = Load("Assets/Art/Room2/Inventory/room2_right_old_photo_fragment_inspection.png");
        library.computerCloseup = Load("Assets/Art/Room2/Views/Computer/room2_computer_closeup.png");
        library.computerCloseupUsbInserted = Load("Assets/Art/Room2/Views/Computer/room2_computer_closeup_usb_inserted.png");
        library.computerMemoScreenBase = Load("Assets/Art/Room2/Layers/room2_computer_memo_screen_base.png");
        library.sinkEnlargerArea = Load("Assets/Art/Room2/Views/Sink/room2_sink_enlarger_area.png");
        library.sinkEnlargerAreaCloseup = Load("Assets/Art/Room2/Views/Sink/room2_sink_enlarger_area_closeup.png");
        library.sinkCloseupPlugged = Load("Assets/Art/Room2/Views/Sink/room2_sink_closeup_plugged.png");
        library.sinkCloseupDrained = Load("Assets/Art/Room2/Views/Sink/room2_sink_closeup_drained.png");
        library.sinkCloseupDrainedWithPhotos = Load("Assets/Art/Room2/Views/Sink/room2_sink_closeup_drained_with_photos.png");
        library.sinkWetPhotosLayer = Load("Assets/Art/Room2/Layers/room2_sink_wet_photos_layer.png");
        Sprite sharedSinkPhoto = Load("Assets/Art/Room2/Inventory/room2_sink_photo_shared_inspection.png");
        library.sinkPhoto1InventoryInspection = sharedSinkPhoto;
        library.sinkPhoto2InventoryInspection = sharedSinkPhoto;
        library.sinkPhoto3InventoryInspection = sharedSinkPhoto;
        library.sinkPhoto4InventoryInspection = sharedSinkPhoto;
        library.enlargerCloseupBeforeUse = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_closeup_before_use.png");
        library.enlargerReveal = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_reveal.png");
        library.enlargedEmptyFloorBase = library.enlargerReveal;
        library.enlargerPhotoLoaded = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo_loaded.png");
        library.enlargerPhotoMagnified = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo_magnified.png");
        library.enlargerPhoto1Loaded = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo1_loaded.png");
        library.enlargerPhoto2Loaded = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo2_loaded.png");
        library.enlargerPhoto3Loaded = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo3_loaded.png");
        library.enlargerPhoto4Loaded = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo4_loaded.png");
        library.enlargedPhoto1Result = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo1_result.png");
        library.enlargedPhoto2Result = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo2_result.png");
        library.enlargedPhoto3Result = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo3_result.png");
        library.enlargedPhoto4Result = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo4_result.png");
        library.doorCloseup = Load("Assets/Art/Room2/Views/Door/room2_door_closeup.png");
        library.doorUnlockedCloseup = Load("Assets/Art/Room2/Views/Door/room2_door_unlocked_closeup.png");
        library.keypadCloseup = Load("Assets/Art/Room2/Views/Door/room2_keypad_closeup.png");
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }

    private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
#endif
