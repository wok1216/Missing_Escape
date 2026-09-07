#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Room4ProjectBuilder
{
    private const string LibraryPath = "Assets/Resources/Room4ImageLibrary.asset";
    private const string SettingsPath = "Assets/Resources/Room4PuzzleSettings.asset";
    private const string ScenePath = "Assets/Scenes/Room4.unity";

    [InitializeOnLoadMethod]
    private static void ScheduleProjectSetup()
    {
        EditorApplication.delayCall -= EnsureProjectSetup;
        EditorApplication.delayCall += EnsureProjectSetup;
    }

    [MenuItem("Tools/Room 4/Create or Update Scene")]
    public static void CreateOrUpdateScene()
    {
        RebuildImageLibrary();
        EnsurePuzzleSettings();
        EnsureSceneExists();
        EnsureSceneInBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Room4ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room4ImageLibrary>(LibraryPath);
        if (library != null && library.IsReady)
            Debug.Log("[Room 4] 새 Scene과 이미지 연결을 완료했습니다. Assets/Scenes/Room4.unity를 여세요.", library);
        else
            Debug.LogError("[Room 4] 일부 이미지를 찾지 못했습니다. Assets/4번방 폴더의 파일을 확인하세요.");
    }

    [MenuItem("Tools/Room 4/Rebuild Image Library")]
    public static void RebuildImageLibrary()
    {
        EnsureResourcesFolder();

        Room4ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room4ImageLibrary>(LibraryPath);
        if (library == null)
        {
            library = ScriptableObject.CreateInstance<Room4ImageLibrary>();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }

        library.overview = FindSprite("전체 룸 모습 (최종)", "/4번방/");
        library.leftWall = FindSprite("왼쪽 벽 부근", "/4번방/왼쪽벽 부근/");
        library.rightWall = FindSprite("오른쪽벽 부근 최종(서랍 안여림)", "/4번방/오른쪽벽 부근/");
        library.rightWallDrawerOpened = FindSprite("오른쪽 벽 서랍열림", "/4번방/오른쪽벽 부근/");
        library.door = FindSprite("문 근처", "/4번방/문 근처/");

        library.newspaperOne = FindSprite("신문 1", "/4번방/오른쪽벽 부근/");
        library.newspaperTwo = FindSprite("신문 2(배경제거)", "/4번방/오른쪽벽 부근/");
        library.crosswordCloseup = FindSprite("낱말퀴즈_확대", "/4번방/오른쪽벽 부근/");
        library.memoOne = FindSprite("메모 1(배경제거) v2", "/4번방/오른쪽벽 부근/");
        library.memoTwo = FindSprite("메모 2(배경제거) v2", "/4번방/오른쪽벽 부근/");
        library.drawerKeypad = FindSprite("키패드 확대", "/4번방/오른쪽벽 부근/");
        library.drawerWithFilm = FindSprite("서랍안에 필름있음_QA", "/4번방/오른쪽벽 부근/");
        library.drawerEmpty = FindSprite("오른쪽 벽 서랍열림", "/4번방/오른쪽벽 부근/");

        library.map = FindSprite("지도v2", "/4번방/왼쪽벽 부근/");
        library.mapWithFilm = FindSprite("지도 위에 필름을 올린 결과 v2", "/4번방/왼쪽벽 부근/");
        library.doorKeypad = FindSprite("키패드", "/4번방/문 근처/");
        library.filmItem = FindSprite("필름_아이템", "/4번방/오른쪽벽 부근/")
            ?? FindSprite("필름", "/4번방/오른쪽벽 부근/");

        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Room 4/Select Puzzle Settings")]
    public static void SelectPuzzleSettings()
    {
        EnsurePuzzleSettings();
        Room4PuzzleSettings settings = AssetDatabase.LoadAssetAtPath<Room4PuzzleSettings>(SettingsPath);
        Selection.activeObject = settings;
        EditorGUIUtility.PingObject(settings);
    }

    private static void EnsureProjectSetup()
    {
        Room4ImageLibrary library = AssetDatabase.LoadAssetAtPath<Room4ImageLibrary>(LibraryPath);
        if (library == null || !library.IsReady)
            RebuildImageLibrary();

        EnsurePuzzleSettings();
        EnsureSceneExists();
        EnsureSceneInBuildSettings();
    }

    private static void EnsureResourcesFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");
    }

    private static void EnsurePuzzleSettings()
    {
        EnsureResourcesFolder();

        Room4PuzzleSettings settings = AssetDatabase.LoadAssetAtPath<Room4PuzzleSettings>(SettingsPath);
        if (settings != null)
            return;

        settings = ScriptableObject.CreateInstance<Room4PuzzleSettings>();
        AssetDatabase.CreateAsset(settings, SettingsPath);
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    private static void EnsureSceneExists()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            return;

        Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        newScene.name = "Room4";
        EditorSceneManager.SaveScene(newScene, ScenePath);
        EditorSceneManager.CloseScene(newScene, true);
        AssetDatabase.ImportAsset(ScenePath);
        Debug.Log($"[Room 4] 새 Scene 생성: {ScenePath}");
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

        EditorBuildSettingsScene room4Scene = new EditorBuildSettingsScene(ScenePath, true);
        int room5Index = scenes.FindIndex(scene => scene.path == "Assets/Scenes/Room5.unity");
        if (room5Index >= 0)
            scenes.Insert(room5Index, room4Scene);
        else
            scenes.Add(room4Scene);

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static Sprite FindSprite(string expectedFileName, string preferredFolder)
    {
        string normalizedExpectedName = expectedFileName.Normalize(NormalizationForm.FormC);
        string normalizedPreferredFolder = preferredFolder.Normalize(NormalizationForm.FormC);
        string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/4번방" });
        Sprite fallback = null;

        foreach (string guid in textureGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string normalizedPath = path.Normalize(NormalizationForm.FormC);
            string normalizedFileName = Path.GetFileNameWithoutExtension(normalizedPath);
            if (normalizedFileName != normalizedExpectedName)
                continue;

            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            if (sprite == null)
                continue;

            if (normalizedPath.Contains(normalizedPreferredFolder))
                return sprite;

            if (fallback == null)
                fallback = sprite;
        }

        return fallback;
    }
}

public sealed class Room4ImagePostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        if (!ContainsRoom4Image(importedAssets) &&
            !ContainsRoom4Image(deletedAssets) &&
            !ContainsRoom4Image(movedAssets) &&
            !ContainsRoom4Image(movedFromAssetPaths))
            return;

        EditorApplication.delayCall -= Room4ProjectBuilder.RebuildImageLibrary;
        EditorApplication.delayCall += Room4ProjectBuilder.RebuildImageLibrary;
    }

    private static bool ContainsRoom4Image(string[] assetPaths)
    {
        return assetPaths.Any(path =>
        {
            string normalizedPath = path.Normalize(NormalizationForm.FormC);
            return normalizedPath.Contains("/4번방/") &&
                   (normalizedPath.EndsWith(".png") || normalizedPath.EndsWith(".jpg") ||
                    normalizedPath.EndsWith(".jpeg"));
        });
    }
}
#endif
