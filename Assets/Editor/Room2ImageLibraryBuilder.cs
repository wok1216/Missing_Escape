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
        library.computerCloseup = Load("Assets/Art/Room2/Views/Computer/room2_computer_closeup.png");
        library.computerCloseupUsbInserted = Load("Assets/Art/Room2/Views/Computer/room2_computer_closeup_usb_inserted.png");
        library.sinkEnlargerArea = Load("Assets/Art/Room2/Views/Sink/room2_sink_enlarger_area.png");
        library.sinkEnlargerAreaCloseup = Load("Assets/Art/Room2/Views/Sink/room2_sink_enlarger_area_closeup.png");
        library.sinkCloseupPlugged = Load("Assets/Art/Room2/Views/Sink/room2_sink_closeup_plugged.png");
        library.enlargerReveal = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_reveal.png");
        library.enlargedEmptyFloorBase = library.enlargerReveal;
        library.enlargedPhoto1Result = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo1_result.png");
        library.enlargedPhoto2Result = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo2_result.png");
        library.enlargedPhoto3Result = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo3_result.png");
        library.enlargedPhoto4Result = Load("Assets/Art/Room2/Views/Sink/room2_enlarger_photo4_result.png");
        library.doorCloseup = Load("Assets/Art/Room2/Views/Door/room2_door_closeup.png");
        library.keypadCloseup = Load("Assets/Art/Room2/Views/Door/room2_keypad_closeup.png");
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }

    private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
#endif
