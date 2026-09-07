#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class Room3ImageLibraryBuilder
{
    private const string LibraryPath = "Assets/Resources/Room3ImageLibrary.asset";

    [MenuItem("Tools/Room 3/Rebuild Image Library")]
    public static Room3ImageLibrary Rebuild()
    {
        Room3ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room3ImageLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<Room3ImageLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        library.overview = Load("Assets/Art/Room3/Views/Overview/room3_overview.png");
        library.leftWall = Load("Assets/Art/Room3/Views/LeftWall/room3_left_wall_default.png");
        library.centerWall = Load("Assets/Art/Room3/Views/CenterWall/room3_center_wall_default.png");
        library.rightWall = Load("Assets/Art/Room3/Views/RightWall/room3_right_wall_default.png");
        library.coffeeTable = Load("Assets/Art/Room3/Views/CoffeeTable/room3_coffee_table_default.png");

        library.leftWallWithoutInteractables = Load("Assets/Art/Room3/Views/LeftWall/room3_left_wall_without_interactables.png");
        library.leftWallLRevealed = Load("Assets/Art/Room3/Views/LeftWall/room3_left_wall_l_revealed.png");
        library.leftWallURevealed = Load("Assets/Art/Room3/Views/LeftWall/room3_left_wall_u_revealed.png");
        library.rightWallBRevealed = Load("Assets/Art/Room3/Views/RightWall/room3_right_wall_b_revealed.png");
        library.rightWallTvCabinetOpen = Load("Assets/Art/Room3/Views/RightWall/room3_right_wall_tv_cabinet_open.png");
        library.coffeeTableMRevealed = Load("Assets/Art/Room3/Views/CoffeeTable/room3_coffee_table_m_revealed.png");
        library.pictureFrameLayer = Load("Assets/Art/Room3/Layers/Interactables/room3_picture_frame_layer.png");
        library.blueCushionLayer = Load("Assets/Art/Room3/Layers/Interactables/room3_blue_cushion_layer.png");
        library.magazineLayer = Load("Assets/Art/Room3/Layers/Interactables/room3_magazine_layer.png");
        library.letterLLayer = Load("Assets/Art/Room3/Layers/Letters/room3_letter_l_layer.png");
        library.letterBLayer = Load("Assets/Art/Room3/Layers/Letters/room3_letter_b_layer.png");
        library.letterULayer = Load("Assets/Art/Room3/Layers/Letters/room3_letter_u_layer.png");
        library.letterMLayer = Load("Assets/Art/Room3/Layers/Letters/room3_letter_m_layer.png");

        library.letterBoardA = Load("Assets/Art/Room3/Views/LetterBoard/room3_letter_board_a.png");
        library.letterBoardAL = Load("Assets/Art/Room3/Views/LetterBoard/room3_letter_board_al.png");
        library.letterBoardALB = Load("Assets/Art/Room3/Views/LetterBoard/room3_letter_board_alb.png");
        library.letterBoardALBU = Load("Assets/Art/Room3/Views/LetterBoard/room3_letter_board_albu.png");
        library.letterBoardALBUM = Load("Assets/Art/Room3/Views/LetterBoard/room3_letter_board_album.png");

        library.coffeeTableBoardAL = Load("Assets/Art/Room3/Layers/CoffeeTable/room3_coffee_table_board_al.png");
        library.coffeeTableBoardALB = Load("Assets/Art/Room3/Layers/CoffeeTable/room3_coffee_table_board_alb.png");
        library.coffeeTableBoardALBU = Load("Assets/Art/Room3/Layers/CoffeeTable/room3_coffee_table_board_albu.png");
        library.coffeeTableBoardALBUM = Load("Assets/Art/Room3/Layers/CoffeeTable/room3_coffee_table_board_album.png");

        library.cabinetLetterLockBlank = Load("Assets/Art/Room3/Views/Locks/room3_cabinet_letter_lock_blank.png");
        library.directionLockBlank = Load("Assets/Art/Room3/Views/Locks/room3_direction_lock_blank.png");
        library.calendarBlank = Load("Assets/Art/Room3/Views/Locks/room3_calendar_blank.png");
        library.calendarDeviceLayer = Load("Assets/Art/Room3/Layers/Interactables/room3_calendar_device_layer.png");

        library.cabinetOpen = Load("Assets/Art/Room3/Views/CenterWall/room3_center_wall_cabinet_open.png");
        library.drawerOpen = Load("Assets/Art/Room3/Views/RightWall/room3_right_wall_drawer_open.png");
        library.drawerCloseupWithNotice = Load("Assets/Art/Room3/Views/CenterWall/room3_center_wall_drawer_open_with_notice.png");
        library.drawerCloseupEmpty = Load("Assets/Art/Room3/Views/CenterWall/room3_center_wall_drawer_open_empty.png");
        library.activityAlbumEmpty = Load("Assets/Art/Room3/Views/Album/room3_activity_album_cutout_empty.png");
        library.activityAlbumPhotoPlaced = Load("Assets/Art/Room3/Views/Album/room3_activity_album_photo_placed.png");

        library.combinedOldPhotoItem = Load("Assets/Art/Room3/Items/room3_combined_old_photo.png");
        library.tissueRawWhiteBackgroundReference = Load("Assets/Art/Room3/Items/room3_tissue_box.png");

        library.dirtyMirror = Load("Assets/Art/Room3/Views/Mirror/room3_mirror_dirty.png");
        library.cleanMirror = Load("Assets/Art/Room3/Views/Mirror/room3_mirror_clean_face.png");
        library.studentInterviewNotice = Load("Assets/Art/Room3/Views/CenterWall/room3_drawer_notice_closeup.png");
        library.openExit = null;
        library.successFeedback = null;
        library.refusalFeedback = null;

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        return library;
    }

    private static Sprite Load(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
}
#endif
