using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Consume the transition gesture before the destination room can receive a new one.
[DefaultExecutionOrder(-32000)]
public sealed class SceneEntryInputGuard : MonoBehaviour
{
    private const float MinimumQuietSeconds = .2f;
    private static SceneEntryInputGuard instance;
    private GameObject blocker;
    private float enteredAt;
    private int enteredFrame;
    private static bool entryBlocked;
    public static bool IsBlocked { get => entryBlocked || GamePresentation.InputBlocked || GameSaveSession.InputBlocked || GameSaveSession.SaveControlBlocksInput; private set => entryBlocked = value; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        IsBlocked = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (instance != null) return;
        instance = new GameObject("SceneEntryInputGuard").AddComponent<SceneEntryInputGuard>();
        DontDestroyOnLoad(instance.gameObject);
        SceneManager.sceneLoaded += instance.OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        enteredAt = Time.realtimeSinceStartup;
        enteredFrame = Time.frameCount;
        IsBlocked = true;
        if (blocker == null)
        {
            blocker = new GameObject("SceneEntryPointerBlocker", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            blocker.transform.SetParent(transform, false);
            Canvas canvas = blocker.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            GameObject surface = new GameObject("ConsumePointer", typeof(RectTransform), typeof(Image));
            surface.transform.SetParent(blocker.transform, false);
            Image image = surface.GetComponent<Image>();
            image.color = Color.clear;
            image.raycastTarget = true;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        blocker.SetActive(true);
    }

    private void Update()
    {
        if (GameSaveSession.InputBlocked || GamePresentation.InputBlocked)
        {
            if (blocker != null) blocker.SetActive(true);
            return;
        }
        if (!IsBlocked || Time.frameCount <= enteredFrame ||
            Time.realtimeSinceStartup - enteredAt < MinimumQuietSeconds) return;
        // Include release and press edges: neither is a neutral frame.
        Pointer pointer = Pointer.current;
        if (pointer != null && (pointer.press.isPressed || pointer.press.wasPressedThisFrame ||
            pointer.press.wasReleasedThisFrame)) return;
        IsBlocked = false;
        blocker.SetActive(false);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance != this) return;
        instance = null;
        IsBlocked = false;
    }
}
