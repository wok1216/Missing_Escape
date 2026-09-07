#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class Room5ProjectBuilder
{
    private const string LibraryPath = "Assets/Resources/Room5ImageLibrary.asset";
    private const string TimerSettingsPath = "Assets/Resources/RoomTimerSettings.asset";
    private const string ScenePath = "Assets/Scenes/Room5.unity";
    private const string SourceScenePath = "Assets/Scenes/SampleScene.unity";

    [InitializeOnLoadMethod]
    private static void ScheduleProjectSetup()
    {
        EditorApplication.delayCall -= EnsureProjectSetup;
        EditorApplication.delayCall += EnsureProjectSetup;
    }

    [MenuItem("Tools/Room 5/Create or Update Scene")]
    public static void CreateOrUpdateScene()
    {
        RebuildImageLibrary();
        EnsureSceneExists();
        EnsureSceneInBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Room5ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room5ImageLibrary>(LibraryPath);
        if (library != null && library.IsReady)
            Debug.Log("[Room 5] 새 Scene과 이미지 연결을 완료했습니다. Assets/Scenes/Room5.unity를 여세요.", library);
        else
            Debug.LogError("[Room 5] 일부 이미지를 찾지 못했습니다. Assets/5번방과 게이지바 파일을 확인하세요.");
    }

    [MenuItem("Tools/Room 5/Rebuild Image Library")]
    public static void RebuildImageLibrary()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        Room5ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room5ImageLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<Room5ImageLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        library.overview = FindSprite("5번방_전체");
        library.overviewWithoutPaper = FindSprite("5번방_전체_종이없음");
        library.rightWall = FindSprite("5번방_오른쪽 벽");
        library.rightWallOpened = FindSprite("5번방_오른쪽 벽_칠판오픈");
        library.desks = FindSprite("5번방_책상");
        library.desksWithoutPaper = FindSprite("5번방_책상_종이없음");
        library.movedDesks = new[]
        {
            FindSprite("5번방_책상_1번_움직임"),
            FindSprite("5번방_책상_2번_움직임"),
            FindSprite("5번방_책상_3번(살인마)_움직임"),
            FindSprite("5번방_책상_4번_움직임"),
            FindSprite("5번방_책상_5번_움직임")
        };

        library.lockers = FindSprite("5번방_왼쪽벽");
        library.doyunLocker = FindSprite("5번방_왼쪽벽_도윤캐비넷");
        library.doyunLock = FindSprite("5번방_왼쪽벽_도윤캐비넷_자물쇠");
        library.doyunLockWrong = FindSprite("5번방_왼쪽벽_도윤캐비넷_자물쇠_숫자x");
        library.doyunLockerWithNote = FindSprite("5번방_왼쪽벽_도윤캐비넷_쪽지");
        library.noteDetail = FindSprite("5번방_쪽지_QA", "/5번방/누끼/");

        library.minjunLocker = FindSprite("5번방_왼쪽벽_민준캐비넷");
        library.minjunLockerWithStudentId = FindSprite("5번방_왼쪽벽_민준캐비넷_학생증");
        library.studentIdDetail = FindSprite("5번방_학생증_QA", "/5번방/누끼/");
        library.interviewRecordDetail = FindSprite("5번방_면담종이", "/5번방/누끼/");

        library.interviewRecordItem = FindSprite("5번방_면담종이", "/5번방/누끼/");
        library.interviewRecordField = FindSprite("5번방_책상_면담기록", "/5번방/누끼/");
        library.betrayalNoteItem = FindSprite("5번방_쪽지", "/5번방/누끼/");
        library.studentIdItem = FindSprite("5번방_학생증", "/5번방/누끼/");

        library.timerGauge = FindSprite("게이지바", "/1번방/게이지바/");
        library.walkingFrames = FindSprites("사람", "/1번방/게이지바/");

        EditorUtility.SetDirty(library);
        RebuildTimerSettings();
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Room Timer/Rebuild Settings")]
    public static void RebuildTimerSettings()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        RoomTimerSettings settings = AssetDatabase.LoadAssetAtPath<RoomTimerSettings>(TimerSettingsPath);
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<RoomTimerSettings>();
            AssetDatabase.CreateAsset(settings, TimerSettingsPath);
        }

        settings.gaugeSprite = FindSprite("게이지바", "/1번방/게이지바/");
        settings.walkingFrames = FindSprites("사람", "/1번방/게이지바/");
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Room Timer/Select Layout Settings")]
    public static void SelectTimerLayoutSettings()
    {
        RoomTimerSettings settings = AssetDatabase.LoadAssetAtPath<RoomTimerSettings>(TimerSettingsPath);
        if (settings == null || !settings.IsReady)
            RebuildTimerSettings();

        settings = AssetDatabase.LoadAssetAtPath<RoomTimerSettings>(TimerSettingsPath);
        Selection.activeObject = settings;
        EditorGUIUtility.PingObject(settings);
    }

    private static void EnsureProjectSetup()
    {
        Room5ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room5ImageLibrary>(LibraryPath);
        if (library == null || !library.IsReady)
            RebuildImageLibrary();

        RoomTimerSettings timerSettings = AssetDatabase.LoadAssetAtPath<RoomTimerSettings>(TimerSettingsPath);
        if (timerSettings == null || !timerSettings.IsReady)
            RebuildTimerSettings();

        EnsureSceneExists();
        EnsureSceneInBuildSettings();
    }

    private static void EnsureSceneExists()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScenePath) == null)
        {
            Debug.LogError($"[Room 5] 복사할 기본 Scene을 찾지 못했습니다: {SourceScenePath}");
            return;
        }

        if (!AssetDatabase.CopyAsset(SourceScenePath, ScenePath))
        {
            Debug.LogError($"[Room 5] Scene 생성에 실패했습니다: {ScenePath}");
            return;
        }

        AssetDatabase.ImportAsset(ScenePath);
        Debug.Log($"[Room 5] 새 Scene 생성: {ScenePath}");
    }

    private static void EnsureSceneInBuildSettings()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            return;

        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        int existingIndex = scenes.FindIndex(scene => scene.path == ScenePath);

        if (existingIndex >= 0)
        {
            if (!scenes[existingIndex].enabled)
            {
                scenes[existingIndex] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            return;
        }

        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Sprite FindSprite(string expectedFileName, string preferredFolder = "/5번방/")
    {
        Sprite[] sprites = FindSprites(expectedFileName, preferredFolder);
        return sprites.FirstOrDefault();
    }

    private static Sprite[] FindSprites(string expectedFileName, string preferredFolder)
    {
        string normalizedExpectedName = expectedFileName.Normalize(NormalizationForm.FormC);
        string normalizedPreferredFolder = preferredFolder.Normalize(NormalizationForm.FormC);
        string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" });
        List<Sprite> fallback = null;

        foreach (string guid in textureGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string normalizedPath = path.Normalize(NormalizationForm.FormC);
            string normalizedFileName = Path.GetFileNameWithoutExtension(normalizedPath);

            if (normalizedFileName != normalizedExpectedName)
                continue;

            List<Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name.Normalize(NormalizationForm.FormC))
                .ToList();

            if (sprites.Count == 0)
                continue;

            if (normalizedPath.Contains(normalizedPreferredFolder))
                return sprites.ToArray();

            if (fallback == null)
                fallback = sprites;
        }

        return fallback?.ToArray() ?? new Sprite[0];
    }
}

public sealed class Room5ImagePostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (!ContainsRelevantImage(importedAssets) &&
            !ContainsRelevantImage(deletedAssets) &&
            !ContainsRelevantImage(movedAssets) &&
            !ContainsRelevantImage(movedFromAssetPaths))
            return;

        EditorApplication.delayCall -= Room5ProjectBuilder.RebuildImageLibrary;
        EditorApplication.delayCall += Room5ProjectBuilder.RebuildImageLibrary;
    }

    private static bool ContainsRelevantImage(string[] assetPaths)
    {
        return assetPaths.Any(path =>
        {
            string normalizedPath = path.Normalize(NormalizationForm.FormC);
            bool relevantFolder = normalizedPath.Contains("/5번방/") ||
                                  normalizedPath.Contains("/1번방/게이지바/");
            return relevantFolder &&
                   (normalizedPath.EndsWith(".png") || normalizedPath.EndsWith(".jpg") ||
                    normalizedPath.EndsWith(".jpeg"));
        });
    }
}
#endif
