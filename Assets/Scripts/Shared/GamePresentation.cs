using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Release presentation only. No save-store access. Editor scene Play bypasses the landing screen.
public sealed class GamePresentation : MonoBehaviour
{
    public enum ScreenState { Playing, Landing, Loading, TimeOver, PoliceReveal, Flashback, VideoError, Credits }
    private static GamePresentation instance;
    public static bool InputBlocked => instance != null && instance.State != ScreenState.Playing;
    public static bool ClockBlocked => instance != null &&
        (instance.State == ScreenState.Landing || instance.State == ScreenState.Loading);
    public ScreenState State { get; private set; }
    private Texture2D startArt, timeOverArt;
    private Sprite[] policeFrames;
    private VideoPlayer video;
    private AudioSource doorKnocks;
    private float deadline;
    private int loadFrame;
    private bool quitNotice, videoStarted;
    private string videoError;
    private const float PoliceRevealSeconds = 1.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (Application.isBatchMode) return;
        var flow = GetOrCreate();
        if (!Application.isEditor) flow.ShowLanding();
    }

    public static GamePresentation GetOrCreate()
    {
        if (instance != null) return instance;
        var root = new GameObject("GamePresentation");
        instance = root.AddComponent<GamePresentation>();
        DontDestroyOnLoad(root);
        instance.startArt = Resources.Load<Texture2D>("Presentation/game-start");
        instance.timeOverArt = Resources.Load<Texture2D>("Presentation/time-over");
        instance.doorKnocks = root.AddComponent<AudioSource>();
        instance.doorKnocks.playOnAwake = false;
        instance.doorKnocks.loop = false;
        instance.doorKnocks.spatialBlend = 0f;
        instance.doorKnocks.volume = 1f;
        instance.doorKnocks.clip = Resources.Load<AudioClip>("Presentation/door-knocks");
        return instance;
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Game/Show Release Start Screen (Play Mode)")]
    private static void PreviewLanding() { GetOrCreate().ShowLanding(); }
    [UnityEditor.MenuItem("Tools/Game/Show Release Start Screen (Play Mode)", true)]
    private static bool CanPreviewLanding() => Application.isPlaying &&
        (instance == null || instance.State == ScreenState.Playing || instance.State == ScreenState.Landing || instance.State == ScreenState.TimeOver);
#endif

    public void ShowLanding()
    {
        StopVideo();
        doorKnocks?.Stop();
        State = ScreenState.Landing;
        quitNotice = false;
        InventoryManager.Instance?.CloseInventory();
    }

    public void ShowTimeOver()
    {
        if (State == ScreenState.TimeOver || State == ScreenState.Landing || State == ScreenState.Loading ||
            State == ScreenState.PoliceReveal || State == ScreenState.Flashback || State == ScreenState.VideoError || State == ScreenState.Credits) return;
        State = ScreenState.TimeOver;
        InventoryManager.Instance?.CloseInventory();
    }

    public void StartNewGame()
    {
        if (State != ScreenState.Landing && State != ScreenState.TimeOver) return;
        StopVideo();
        State = ScreenState.Loading;
        loadFrame = Time.frameCount;
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.gameObject.SetActive(false);
            Destroy(InventoryManager.Instance.gameObject);
        }
        RoomCountdownTimer.ResetSharedSession();
        SceneManager.LoadScene("HorrorRoom");
    }

    public void BeginEnding()
    {
        if (State != ScreenState.Playing) return;
        InventoryManager.Instance?.CloseInventory();
        if (policeFrames == null)
        {
            var sheet = Resources.Load<Texture2D>("Presentation/police");
            if (sheet != null)
            {
                policeFrames = new Sprite[6];
                float width = sheet.width / 6f;
                for (int i = 0; i < policeFrames.Length; i++)
                    policeFrames[i] = Sprite.Create(sheet, new Rect(i * width, 0, width, sheet.height),
                        new Vector2(.5f, 0f), 100f, 0, SpriteMeshType.FullRect);
            }
            else Debug.LogError("[GamePresentation] Missing police artwork.");
        }
        foreach (var timer in FindObjectsByType<RoomCountdownTimer>(FindObjectsSortMode.None))
        {
            timer.StopTimer();
            timer.SetCharacterFrames(policeFrames);
        }
        State = ScreenState.PoliceReveal;
        // The ID trigger is guarded above: no duplicate playback on repeated clicks.
        // Keep the one-shot alive across the subsequent video transition.
        if (doorKnocks != null && doorKnocks.clip != null) doorKnocks.Play();
        else Debug.LogError("[GamePresentation] Missing door-knock audio.");
        deadline = Time.realtimeSinceStartup + PoliceRevealSeconds;
    }

    private void Update()
    {
        if (State == ScreenState.Loading && Time.frameCount > loadFrame + 1 &&
            SceneManager.GetActiveScene().name == "HorrorRoom" && Room1GameController.Instance != null &&
            Room1GameController.Instance.IsSaveReady)
            State = ScreenState.Playing;
        if (State == ScreenState.PoliceReveal && Time.realtimeSinceStartup >= deadline) StartFlashback();
        if (State == ScreenState.Flashback && video != null && !videoStarted && !video.isPlaying && Time.realtimeSinceStartup > deadline)
            VideoFailed(video, "Video did not begin playback in time.");
    }

    private void StartFlashback()
    {
        StopVideo();
        if (video == null)
        {
            video = gameObject.AddComponent<VideoPlayer>();
            video.playOnAwake = false;
            video.isLooping = false;
            video.source = VideoSource.Url;
            video.renderMode = VideoRenderMode.APIOnly;
            video.audioOutputMode = VideoAudioOutputMode.Direct;
            video.waitForFirstFrame = true;
            video.prepareCompleted += Prepared;
            video.started += Started;
            video.loopPointReached += Finished;
            video.errorReceived += VideoFailed;
        }
        string path = Application.streamingAssetsPath.TrimEnd('/', '\\') + "/Presentation/flashback.mp4";
        video.url = path.Contains("://") ? path : new Uri(Path.GetFullPath(path)).AbsoluteUri;
        State = ScreenState.Flashback;
        videoError = null;
        videoStarted = false;
        deadline = Time.realtimeSinceStartup + 30f;
        video.Prepare();
    }

    private void Prepared(VideoPlayer player)
    {
        if (State != ScreenState.Flashback) return;
        deadline = Time.realtimeSinceStartup + 30f;
        player.Play();
    }

    private void Started(VideoPlayer player)
    {
        if (State == ScreenState.Flashback) videoStarted = true;
    }

    private void Finished(VideoPlayer player)
    {
        if (State != ScreenState.Flashback) return;
        State = ScreenState.Credits;
        StopVideo();
    }

    private void VideoFailed(VideoPlayer player, string message)
    {
        if (State != ScreenState.Flashback) return;
        State = ScreenState.VideoError;
        videoError = "엔딩 영상을 재생하지 못했습니다.";
        Debug.LogError("[GamePresentation] " + message);
        StopVideo();
    }

    private void StopVideo() { if (video != null) video.Stop(); }

    private static Rect ArtworkRect()
    {
        float scale = Mathf.Min(Screen.width / 1536f, Screen.height / 1024f);
        return new Rect((Screen.width - 1536f * scale) / 2, (Screen.height - 1024f * scale) / 2,
            1536f * scale, 1024f * scale);
    }
    private static Rect Target(Rect art, float x, float y, float width, float height) =>
        new Rect(art.x + x * art.width / 1536f, art.y + y * art.height / 1024f,
            width * art.width / 1536f, height * art.height / 1024f);

    private void OnGUI()
    {
        if (State == ScreenState.Playing || State == ScreenState.PoliceReveal) return;
        GUI.depth = -3000;
        Color previous = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previous;
        var style = new GUIStyle(GUI.skin.label) { font = GameUiFont.Current, fontSize = 24,
            alignment = TextAnchor.MiddleCenter, wordWrap = true };
        Rect art = ArtworkRect();
        if (State == ScreenState.Landing || State == ScreenState.TimeOver)
        {
            bool landing = State == ScreenState.Landing;
            Texture2D image = landing ? startArt : timeOverArt;
            if (image != null) GUI.DrawTexture(art, image, ScaleMode.ScaleToFit);
            else GUI.Label(art, landing ? "시작 화면 — 이미지 누락" : "TIME OVER — 이미지 누락", style);
            // Labels and arrows are baked into the supplied art; only add transparent hit regions.
            if (GUI.Button(Target(art, 640, landing ? 480 : 580, 280, landing ? 55 : 45), GUIContent.none, GUIStyle.none)) StartNewGame();
            if (GUI.Button(Target(art, 640, landing ? 540 : 630, 300, 55), GUIContent.none, GUIStyle.none))
            {
                if (!landing) ShowLanding();
                else if (Application.platform == RuntimePlatform.WebGLPlayer || Application.isEditor) quitNotice = true;
                else Application.Quit();
            }
            if (quitNotice) GUI.Label(Target(art, 300, 700, 936, 90), "플레이 창을 닫아 종료해 주세요.", style);
            return;
        }
        if (State == ScreenState.Flashback)
        {
            if (video != null && video.texture != null)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), video.texture, ScaleMode.ScaleToFit);
            else GUI.Label(art, "엔딩 영상 불러오는 중…", style);
            return;
        }
        if (State == ScreenState.VideoError)
        {
            GUI.Label(Target(art, 250, 300, 1036, 160), videoError, style);
            var button = new GUIStyle(GUI.skin.button) { font = GameUiFont.Current, fontSize = 22 };
            if (GUI.Button(Target(art, 540, 520, 456, 65), "영상 다시 재생", button)) StartFlashback();
            if (GUI.Button(Target(art, 540, 610, 456, 65), "크레딧으로 이동", button)) State = ScreenState.Credits;
            return;
        }
        GUI.Label(art, State == ScreenState.Loading ? "불러오는 중…" :
            "ENDING CREDITS\n\nROOM 1–5 ESCAPE PROJECT\n\n기획팀 · 아트팀 · 개발팀\n\n함께해 주셔서 감사합니다.\n\nTHE END", style);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        StopVideo();
        doorKnocks?.Stop();
        if (policeFrames != null) foreach (var frame in policeFrames) if (frame != null) Destroy(frame);
        instance = null;
    }
}
