#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Room1ImageLibraryBuilder
{
    private const string LibraryPath = "Assets/Resources/Room1ImageLibrary.asset";

    [InitializeOnLoadMethod]
    private static void ScheduleLibraryCheck()
    {
        EditorApplication.delayCall -= EnsureLibraryExists;
        EditorApplication.delayCall += EnsureLibraryExists;
    }

    [MenuItem("Tools/Room 1/Rebuild Image Library")]
    public static void Rebuild()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        Room1ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room1ImageLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<Room1ImageLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        library.overview = FindRoomSprite("1번방_전체", "/1번방/0831/");
        library.overviewWithoutPhone = FindRoomSprite(
            "1번방_전체_휴대폰 없음", "/1번방/0903 추가/");
        library.desk = FindRoomSprite("1번방_책상", "/1번방/0831/");
        library.rightWall = FindRoomSprite("1번방_오른쪽 벽");
        library.door = FindRoomSprite("1번방_문", "/1번방/0831/");
        library.todoList = FindRoomSprite("1번방_TDL");
        library.newspaper = FindRoomSprite("1번방_신문", "/1번방/0831/");
        library.dailySchedule = FindRoomSprite("1번방_하루일과");
        library.drawer = FindRoomSprite("1번방_책상 1번서랍");
        library.phone = FindRoomSprite("1번방_핸드폰 확대", "/1번방/0831/");

        library.phoneHome = FindRoomSprite("1번방_핸드폰 확대_앱", "/1번방/0831/");
        library.phoneMessages = FindRoomSprite("1번방_문자확인", "/1번방/0831/");
        library.phoneGallery = FindRoomSprite("1번방_갤러리 확인", "/1번방/0831/");
        library.doorKeypad = FindRoomSprite(
            "ChatGPT Image 2026년 8월 31일 오후 03_26_50", "/1번방/0831/");
        library.usbDrawer = FindRoomSprite("1번방_USB", "/1번방/0831/");
        library.emptyUsbDrawer = FindRoomSprite(
            "1번방_USB_없는서랍", "/1번방/0903 추가/");
        library.usbDetail = FindRoomSprite("1번방_usb 확대", "/1번방/0831/");
        library.photoDrawer = FindRoomSprite("1번방_서랍속 사진", "/1번방/0831/");
        library.emptyPhotoDrawer = FindRoomSprite("1번방_왼쪽 서랍  비어있는", "/1번방/0831/");

        library.phoneItem = FindRoomSprite("핸드폰_잠금화면", "/1번방/0831 누끼/");
        library.usbItem = FindRoomSprite("USB", "/1번방/0831 누끼/");
        library.newspaperItem = FindRoomSprite("신문", "/1번방/0831 누끼/");
        library.photoFragmentItem = FindRoomSprite("사진조각", "/1번방/0831 누끼/");
        if (library.photoFragmentItem == null)
            library.photoFragmentItem = FindRoomSprite("사진 조각", "/1번방/0831 누끼/");

        // 이 이미지들은 없어도 게임이 실행됩니다. 기본 이미지와 같은 크기의 투명 PNG에
        // 숨길 글자나 그림만 그린 뒤 아래 이름으로 저장하면 돋보기 안에서만 나타납니다.
        library.hiddenOverview = FindRoomSprite("1번방_전체_숨은단서");
        library.hiddenDesk = FindRoomSprite("1번방_책상_숨은단서");
        library.hiddenRightWall = FindRoomSprite("1번방_오른쪽 벽_숨은단서");
        library.hiddenDoor = FindRoomSprite("1번방_문_숨은단서");
        library.hiddenTodoList = FindRoomSprite("1번방_TDL_숨은단서");
        library.hiddenNewspaper = FindRoomSprite("1번방_신문_숨은단서");
        library.hiddenDailySchedule = FindRoomSprite("1번방_하루일과_숨은단서");
        library.hiddenDrawer = FindRoomSprite("1번방_책상 1번서랍_숨은단서");
        library.hiddenPhone = FindRoomSprite("1번방_핸드폰_숨은단서");

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        if (library.IsReady)
            Debug.Log("[Room 1] 이미지 라이브러리 연결 완료.", library);
        else
            Debug.LogError("[Room 1] 일부 화면 이미지를 찾지 못했습니다. Assets/1번방의 파일 이름을 확인하세요.", library);
    }

    private static void EnsureLibraryExists()
    {
        Room1ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room1ImageLibrary>(LibraryPath);
        if (library == null || !library.IsReady)
            Rebuild();
    }

    private static Sprite FindRoomSprite(string expectedFileName, string preferredFolder = null)
    {
        string normalizedExpectedName = expectedFileName.Normalize(NormalizationForm.FormC);
        string normalizedPreferredFolder = preferredFolder?.Normalize(NormalizationForm.FormC);
        string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        Sprite fallback = null;

        foreach (string guid in textureGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string normalizedPath = path.Normalize(NormalizationForm.FormC);

            if (!normalizedPath.Contains("/1번방/") || normalizedPath.Contains("/누끼모음/"))
                continue;

            string normalizedFileName = System.IO.Path.GetFileNameWithoutExtension(normalizedPath);
            if (normalizedFileName != normalizedExpectedName)
                continue;

            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sprite == null)
                continue;

            if (!string.IsNullOrEmpty(normalizedPreferredFolder) &&
                normalizedPath.Contains(normalizedPreferredFolder))
                return sprite;

            if (fallback == null)
                fallback = sprite;
        }

        return fallback;
    }
}

public sealed class Room1ImageLibraryPostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (!ContainsRoomImage(importedAssets) &&
            !ContainsRoomImage(deletedAssets) &&
            !ContainsRoomImage(movedAssets) &&
            !ContainsRoomImage(movedFromAssetPaths))
            return;

        EditorApplication.delayCall -= Room1ImageLibraryBuilder.Rebuild;
        EditorApplication.delayCall += Room1ImageLibraryBuilder.Rebuild;
    }

    private static bool ContainsRoomImage(string[] assetPaths)
    {
        return assetPaths.Any(path =>
        {
            string normalizedPath = path.Normalize(NormalizationForm.FormC);
            return normalizedPath.Contains("/1번방/") &&
                   (normalizedPath.EndsWith(".png") || normalizedPath.EndsWith(".jpg") ||
                    normalizedPath.EndsWith(".jpeg"));
        });
    }
}
#endif
