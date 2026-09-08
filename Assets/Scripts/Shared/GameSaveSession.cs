using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// One run-wide save, with room adapters supplying only domain state.
// LateUpdate captures inventory and puzzle mutations together, never by replaying actions.
[DefaultExecutionOrder(31000)]
public sealed class GameSaveSession : MonoBehaviour
{
    private static GameSaveSession instance;
    // Retained for a later save-enabled release. This presentation release has no save UI or startup I/O.
    public static bool FeatureEnabled => false;
    public static bool InputBlocked => instance != null && (instance.prompt || instance.loading);
    private GameSaveStore store;
    private GameSaveData data, pending;
    private bool prompt, loading;
    private int loadFrame;
    private bool saveRequested, saveGesture;
    private float statusUntil;
    private string error;
    private static Rect SaveButtonRect => new Rect(18f, Screen.height - 66f, 140f, 46f);

    public static bool SaveControlBlocksInput
    {
        get
        {
            if (instance == null || InputBlocked || InventoryManager.Instance == null ||
                InventoryManager.Instance.IsDraggingItem || InventoryManager.Instance.IsDraggingPanel) return false;
            var pointer = Pointer.current;
            if (pointer == null) return false;
            Vector2 position = pointer.position.ReadValue();
            bool over = SaveButtonRect.Contains(new Vector2(position.x, Screen.height - position.y));
            if (pointer.press.wasPressedThisFrame && over) instance.saveGesture = true;
            if (!pointer.press.isPressed && !pointer.press.wasReleasedThisFrame) instance.saveGesture = false;
            return instance.saveGesture;
        }
    }

    public void RequestSave()
    {
        if (!InputBlocked && InventoryManager.Instance != null && !InventoryManager.Instance.IsDraggingItem &&
            !InventoryManager.Instance.IsDraggingPanel) saveRequested = true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        // Existing batch puzzle tests must not read or overwrite the player's saves.
        if (!FeatureEnabled || Application.isBatchMode || instance != null) return;
#if UNITY_EDITOR
        // Direct scene Play is a room test, not a launch through the game's landing view.
        // Keep explicit editor saves separate from the player's single checkpoint.
        StartSession("GhostGame.EditorPreview.Save.v1", false);
#else
        StartSession("GhostGame.Save.v1", true);
#endif
    }

#if UNITY_EDITOR
    public static GameSaveSession StartForTesting(string key, bool showLanding = true)
    {
        if (!key.StartsWith("GhostGame.Tests.", StringComparison.Ordinal)) throw new ArgumentException("Tests need an isolated save key.");
        if (instance != null) throw new InvalidOperationException("A save session already exists.");
        return StartSession(key, showLanding);
    }

    [UnityEditor.MenuItem("Tools/Game/Show Start Screen (Play Mode)")]
    private static void ShowEditorLanding()
    {
        if (!CanShowEditorLanding()) return;
        instance.saveRequested = false;
        instance.saveGesture = false;
        instance.OpenLanding();
    }

    [UnityEditor.MenuItem("Tools/Game/Show Start Screen (Play Mode)", true)]
    private static bool CanShowEditorLanding() => Application.isPlaying && instance != null &&
        !instance.loading && (InventoryManager.Instance == null ||
        (!InventoryManager.Instance.IsDraggingItem && !InventoryManager.Instance.IsDraggingPanel));

    public void ContinueForTesting() => Choose(true);
    public void NewGameForTesting() => Choose(false);
    public void EnterCurrentSceneForTesting() { prompt = false; pending = null; }
#endif

    private static GameSaveSession StartSession(string key, bool showLanding)
    {
        var root = new GameObject("GameSaveSession");
        instance = root.AddComponent<GameSaveSession>();
        DontDestroyOnLoad(root);
        instance.store = new GameSaveStore(key);
        if (showLanding) instance.OpenLanding();
        return instance;
    }

    private void OpenLanding()
    {
        prompt = true;
        pending = null;
        error = null;
        if (store.HasData && !store.TryRead(out pending))
            error = "저장 데이터를 읽을 수 없습니다. 새로 시작할 수 있습니다.";
    }

    private bool Ready(string scene)
    {
        switch (scene)
        {
            case "HorrorRoom": return Room1GameController.Instance != null && Room1GameController.Instance.IsSaveReady;
            case "Room2": return FindFirstObjectByType<Room2Bootstrap>()?.Timer != null;
            case "Room3": return FindFirstObjectByType<Room3Bootstrap>()?.Timer != null;
            case "Room4": return Room4GameController.Instance != null && Room4GameController.Instance.IsSaveReady;
            case "Room5": return Room5GameController.Instance != null && Room5GameController.Instance.IsSaveReady;
            default: return false;
        }
    }

    private void LateUpdate()
    {
        if (prompt) return;
        string scene = SceneManager.GetActiveScene().name;
        if (!Ready(scene)) return;
        if (loading)
        {
            if (Time.frameCount <= loadFrame + 1) return;
            try
            {
                if (pending != null) Apply(pending);
                else InventoryManager.GetOrCreate().RestoreSavedItems(Array.Empty<InventoryItemType>());
                data = pending; pending = null; loading = false;
                saveRequested = false;
            }
            catch (Exception ex)
            {
                error = "불러오기에 실패했습니다. 저장은 덮어쓰지 않았습니다.";
                Debug.LogException(ex); loading = false; prompt = true;
            }
            return;
        }
        CaptureProgress(saveRequested);
        saveRequested = false;
    }

    private void CaptureProgress(bool writeToStorage)
    {
        if (prompt || loading || InventoryManager.Instance == null) return;
        string scene = SceneManager.GetActiveScene().name;
        if (!Ready(scene)) return;
        try
        {
            if (data == null || (scene == "HorrorRoom" && data.scene != scene)) data = new GameSaveData();
            data.scene = scene;
            data.visitedRooms |= GameSaveData.RoomBit(scene);
            data.inventory = InventoryManager.Instance.CaptureSavedItems();
            switch (scene)
            {
                case "HorrorRoom": data.room1 = Room1GameController.Instance.CaptureSaveState(); break;
                case "Room2":
                    var second = FindFirstObjectByType<Room2Bootstrap>();
                    data.room2 = second.Controller.Rules.CaptureSaveState(); data.room2Cleared = second.View.ExitConfirmationVisible; break;
                case "Room3": data.room3 = FindFirstObjectByType<Room3Bootstrap>().Controller.Rules.CaptureSaveState(); break;
                case "Room4": data.room4 = Room4GameController.Instance.CaptureSaveState(); break;
                case "Room5": data.room5 = Room5GameController.Instance.CaptureSaveState(); break;
            }
            data.remainingSeconds = RoomCountdownTimer.SharedRemainingSeconds;
            // Keep visited-room state in memory, but only an explicit button request writes a save.
            if (!writeToStorage) return;
            store.Write(data);
            error = "저장했습니다.";
            statusUntil = Time.realtimeSinceStartup + 3f;
        }
        catch (Exception ex)
        {
            error = "저장 실패 — 브라우저 저장 공간·권한을 확인해 주세요.";
            statusUntil = Time.realtimeSinceStartup + 6f;
            Debug.LogWarning("[GameSave] " + ex.Message);
        }
    }

    private void Apply(GameSaveData saved)
    {
        saved.Validate();
        foreach (var item in saved.inventory)
            if (InventoryManager.SavedItemSprite(item) == null) throw new InvalidOperationException("Missing saved item artwork: " + item);
        InventoryManager.GetOrCreate().RestoreSavedItems(saved.inventory);
        RoomCountdownTimer.RestoreSharedSession(saved.remainingSeconds, saved.scene == "Room5" && saved.room5.ending);
        switch (saved.scene)
        {
            case "HorrorRoom": Room1GameController.Instance.RestoreSaveState(saved.room1); break;
            case "Room2":
                var second = FindFirstObjectByType<Room2Bootstrap>();
                second.Controller.Rules.RestoreSaveState(saved.room2); second.View.Refresh();
                if (saved.room2Cleared && saved.remainingSeconds > 0)
                { second.View.ExitConfirmationVisible = true; second.ExitOverlay.Show(); }
                break;
            case "Room3":
                var third = FindFirstObjectByType<Room3Bootstrap>();
                third.Controller.Rules.RestoreSaveState(saved.room3); third.View.Refresh();
                if (saved.room3.exitUsed && saved.remainingSeconds > 0) third.ExitOverlay.Show();
                break;
            case "Room4": Room4GameController.Instance.RestoreSaveState(saved.room4); break;
            case "Room5": Room5GameController.Instance.RestoreSaveState(saved.room5); break;
        }
    }

    private void Choose(bool resume)
    {
        try
        {
            if (!resume) pending = null; // Starting a new run does not delete/overwrite the previous manual save.
            if (resume && pending == null) return;
            prompt = false; loading = true; loadFrame = Time.frameCount; error = null;
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.gameObject.SetActive(false);
                Destroy(InventoryManager.Instance.gameObject);
            }
            RoomCountdownTimer.ResetSharedSession();
            SceneManager.LoadScene(resume ? pending.scene : "HorrorRoom");
        }
        catch (Exception ex) { loading = false; prompt = true; error = "시작하지 못했습니다: " + ex.Message; }
    }

    private void OnGUI()
    {
        GUI.depth = -2000;
        var label = new GUIStyle(GUI.skin.label) { font = GameUiFont.Current, fontSize = 23, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        var button = new GUIStyle(GUI.skin.button) { font = GameUiFont.Current, fontSize = 25 };
        float width = Mathf.Min(520, Screen.width - 24);
        Rect box = new Rect((Screen.width - width) / 2, (Screen.height - 280) / 2, width, 280);
        if (!prompt && !loading)
        {
            if (!GameSaveData.IsGameScene(SceneManager.GetActiveScene().name)) return;
            GUI.enabled = Ready(SceneManager.GetActiveScene().name) && InventoryManager.Instance != null &&
                !InventoryManager.Instance.IsDraggingItem && !InventoryManager.Instance.IsDraggingPanel;
            if (GUI.Button(SaveButtonRect, "저장", button)) RequestSave();
            GUI.enabled = true;
            if (Time.realtimeSinceStartup < statusUntil)
                GUI.Label(new Rect(175f, Screen.height - 70f, Mathf.Max(100f, Screen.width - 190f), 58f), error, label);
            return;
        }
        Color previous = GUI.color;
        GUI.color = new Color(.025f, .03f, .04f, 1f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previous;
        if (loading) { GUI.Label(box, "불러오는 중…", label); return; }
        GUI.Label(new Rect(box.x + 16, box.y - 65, width - 32, 65), "시작 화면", new GUIStyle(label) { fontSize = 36 });
        GUI.Label(new Rect(box.x + 16, box.y + 16, width - 32, 90), error ??
            (pending == null ? "새 게임을 시작하세요." : "저장한 게임을 이어서 진행할 수 있습니다."), label);
        GUI.enabled = pending != null;
        if (GUI.Button(new Rect(box.x + 28, box.y + 118, width - 56, 58), "이어하기", button)) Choose(true);
        GUI.enabled = true;
        if (GUI.Button(new Rect(box.x + 28, box.y + 192, width - 56, 58), "새로 시작", button)) Choose(false);
        GUI.Label(new Rect(box.x, box.y + 265, width, 75), "플레이 중 저장 버튼을 눌러야 진행이 저장됩니다.\n새 게임은 저장하기 전까지 기존 저장을 바꾸지 않습니다.", new GUIStyle(label) { fontSize = 18 });
    }

    // No pause/focus/quit autosave: unsaved progress must never silently replace the chosen checkpoint.
    private void OnDestroy() { if (instance == this) instance = null; }
}
