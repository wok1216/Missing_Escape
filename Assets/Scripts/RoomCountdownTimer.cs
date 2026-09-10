using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RoomCountdownTimer : MonoBehaviour
{
    private const float ReferenceWidth = 1536f;
    private const float ReferenceHeight = 1024f;
    private const float DefaultSessionDurationSeconds = 60f * 60f;

    private static bool sharedSessionInitialized;
    private static float sharedTotalSeconds;
    private static float sharedRemainingSeconds;
    private static double sharedLastClockTime;
    private static bool sharedSessionStopped;

    public static bool HasSharedSession => sharedSessionInitialized;
    public static float SharedTotalSeconds => sharedSessionInitialized
        ? sharedTotalSeconds
        : DefaultSessionDurationSeconds;
    public static float SharedRemainingSeconds
    {
        get
        {
            AdvanceSharedTime();
            return sharedSessionInitialized ? sharedRemainingSeconds : DefaultSessionDurationSeconds;
        }
    }

    public float RemainingSeconds { get; private set; }
    public float TotalSeconds { get; private set; }
    public float RemainingRatio => TotalSeconds <= 0f
        ? 0f
        : Mathf.Clamp01(RemainingSeconds / TotalSeconds);
    public bool IsRunning { get; private set; }
    public bool IsExpired { get; private set; }

    private RoomTimerSettings settings;
    private RectTransform trackRect;
    private Image redFill;
    private RoomTimerBarGradient redFillGradient;
    private Image timerPanel;
    private Image walker;
    private Sprite[] characterFrames;

    public void SetCharacterFrames(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0) return;
        characterFrames = frames;
        if (walker != null) walker.sprite = frames[0];
    }
    private Text timerText;
    private float penaltyFlashUntil;
    private Canvas expiredCanvas;
    private GameObject expiredOverlay;
    private RectTransform retryButton;
    private Action expiredAction;
    private Action retryAction;
    private Font uiFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSharedStateOnGameStart()
    {
        sharedSessionInitialized = false;
        sharedTotalSeconds = DefaultSessionDurationSeconds;
        sharedRemainingSeconds = DefaultSessionDurationSeconds;
        sharedLastClockTime = Time.realtimeSinceStartupAsDouble;
        sharedSessionStopped = false;
    }

    public static void ResetSharedSession(float durationSeconds = DefaultSessionDurationSeconds)
    {
        sharedTotalSeconds = Mathf.Max(1f, durationSeconds);
        sharedRemainingSeconds = sharedTotalSeconds;
        sharedSessionInitialized = true;
        sharedLastClockTime = Time.realtimeSinceStartupAsDouble;
        sharedSessionStopped = false;
    }

    public static void RestoreSharedSession(float remainingSeconds, bool stopped)
    {
        if (float.IsNaN(remainingSeconds) || float.IsInfinity(remainingSeconds) || remainingSeconds < 0f || remainingSeconds > 3600f)
            throw new ArgumentOutOfRangeException(nameof(remainingSeconds));
        ResetSharedSession();
        sharedRemainingSeconds = remainingSeconds;
        sharedSessionStopped = stopped;
        foreach (var timer in FindObjectsByType<RoomCountdownTimer>(FindObjectsSortMode.None))
        {
            timer.SynchronizeSharedTime();
            timer.IsRunning = !stopped;
            timer.RefreshVisual();
            if (remainingSeconds <= 0f) timer.Expire();
        }
    }

    public void Initialize(float durationSeconds, Action onExpired = null, Action onRetry = null)
    {
        EnsureSharedSession(durationSeconds);
        SynchronizeSharedTime();
        expiredAction = onExpired;
        retryAction = onRetry;
        settings = Resources.Load<RoomTimerSettings>("RoomTimerSettings");

        if (settings == null || !settings.IsReady)
        {
            Debug.LogError("RoomTimerSettings를 찾지 못했습니다. Tools > Room Timer > Rebuild Settings를 실행하세요.", this);
            return;
        }

        uiFont = CreateRuntimeFont();
        CreateTimerCanvas();
        CreateExpiredOverlay();
        RefreshVisual();
        IsExpired = RemainingSeconds <= 0f;
        IsRunning = !IsExpired && !sharedSessionStopped;

        if (IsExpired)
        {
            GamePresentation.GetOrCreate().ShowTimeOver();
            expiredAction?.Invoke();
        }
    }

    private void Update()
    {
        if (settings == null)
            return;

        AnimateWalker();

        if (IsExpired) return; // Shared presentation owns retry/menu input.

        if (!IsRunning || sharedSessionStopped)
            return;

        AdvanceSharedTime();
        SynchronizeSharedTime();
        RefreshVisual();

        if (RemainingSeconds <= 0f)
            Expire();
    }

    public void DeductSeconds(float seconds)
    {
        if (!IsRunning || IsExpired)
            return;

        DeductSharedTime(seconds);
        SynchronizeSharedTime();
        penaltyFlashUntil = Time.unscaledTime + 1.2f;
        RefreshVisual();

        if (RemainingSeconds <= 0f)
            Expire();
    }

    public void StopTimer()
    {
        AdvanceSharedTime();
        sharedSessionStopped = true;
        IsRunning = false;
    }

    private void Expire()
    {
        if (IsExpired)
            return;

        RemainingSeconds = 0f;
        sharedRemainingSeconds = 0f;
        IsRunning = false;
        IsExpired = true;
        RefreshVisual();
        InventoryManager.Instance?.CloseInventory();
        GamePresentation.GetOrCreate().ShowTimeOver();
        expiredAction?.Invoke();
    }

    private void HandleRetryInput()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame)
            return;

        Vector2 pointerPosition = Pointer.current.position.ReadValue();
        if (!RectTransformUtility.RectangleContainsScreenPoint(
                retryButton, pointerPosition, expiredCanvas.worldCamera))
            return;

        if (retryAction != null)
        {
            ResetSharedSession(TotalSeconds);
            retryAction.Invoke();
            return;
        }

        ResetSharedSession(TotalSeconds);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void CreateTimerCanvas()
    {
        GameObject canvasObject = new GameObject("RoomTimerCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas timerCanvas = canvasObject.AddComponent<Canvas>();
        timerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        timerCanvas.sortingOrder = 90;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject timerObject = new GameObject("RoomTimer");
        timerObject.transform.SetParent(canvasObject.transform, false);
        RectTransform timerRoot = timerObject.AddComponent<RectTransform>();
        timerRoot.anchorMin = Vector2.one;
        timerRoot.anchorMax = Vector2.one;
        timerRoot.pivot = Vector2.one;
        timerRoot.anchoredPosition = settings.anchoredPosition;
        timerRoot.sizeDelta = settings.size;

        timerPanel = timerObject.AddComponent<Image>();
        timerPanel.color = settings.panelColor;
        timerPanel.raycastTarget = false;

        GameObject trackObject = new GameObject("RedBarClipArea");
        trackObject.transform.SetParent(timerRoot, false);
        trackRect = trackObject.AddComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0.5f);
        trackRect.anchorMax = new Vector2(0f, 0.5f);
        trackRect.pivot = new Vector2(0f, 0.5f);
        trackRect.anchoredPosition = new Vector2(settings.trackLeft, settings.trackY);
        trackRect.sizeDelta = new Vector2(
            Mathf.Max(1f, settings.trackRight - settings.trackLeft),
            Mathf.Max(1f, settings.trackHeight));
        trackObject.AddComponent<RectMask2D>();

        redFill = CreateImage(trackRect, "RemainingRedBar", settings.redBarColor);
        Stretch(redFill.rectTransform);
        redFillGradient = redFill.gameObject.AddComponent<RoomTimerBarGradient>();

        Image gauge = CreateImage(timerRoot, "GaugeArtwork",
            new Color(1f, 1f, 1f, settings.gaugeOpacity));
        gauge.sprite = settings.gaugeSprite;
        gauge.preserveAspect = true;
        gauge.rectTransform.anchorMin = new Vector2(0f, 0.18f);
        gauge.rectTransform.anchorMax = new Vector2(1f, 0.7f);
        gauge.rectTransform.offsetMin = new Vector2(settings.gaugeHorizontalMargin, 0f);
        gauge.rectTransform.offsetMax = new Vector2(-settings.gaugeHorizontalMargin, 0f);

        walker = CreateImage(timerRoot, "WalkingCharacter", Color.white);
        walker.preserveAspect = true;
        walker.sprite = settings.walkingFrames[0];
        walker.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        walker.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        walker.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        walker.rectTransform.sizeDelta = settings.walkerSize;

        timerText = CreateText(timerRoot, "TimerText", "남은 시간  60:00", 24,
            TextAnchor.UpperCenter, Color.white);
        timerText.rectTransform.anchorMin = new Vector2(0f, 0.68f);
        timerText.rectTransform.anchorMax = Vector2.one;
        timerText.rectTransform.offsetMin = Vector2.zero;
        timerText.rectTransform.offsetMax = Vector2.zero;
    }

    private void CreateExpiredOverlay()
    {
        GameObject canvasObject = new GameObject("RoomTimerExpiredCanvas");
        canvasObject.transform.SetParent(transform, false);
        expiredCanvas = canvasObject.AddComponent<Canvas>();
        expiredCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        expiredCanvas.sortingOrder = 350;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        Image background = CreateImage(canvasRect, "TimeExpiredOverlay",
            new Color(0.02f, 0.005f, 0.008f, 0.985f));
        expiredOverlay = background.gameObject;
        Stretch(background.rectTransform);

        Text title = CreateText(background.rectTransform, "Title", "시간 종료", 66,
            TextAnchor.MiddleCenter, new Color(0.96f, 0.16f, 0.17f, 1f));
        SetNormalizedRect(title.rectTransform, 318f, 245f, 900f, 120f);

        Text body = CreateText(background.rectTransform, "Body",
            "전체 제한 시간 1시간이 모두 지났다.\n단서를 다시 확인하고 게임에 재도전하자.", 32,
            TextAnchor.MiddleCenter, new Color(0.9f, 0.87f, 0.83f, 1f));
        SetNormalizedRect(body.rectTransform, 318f, 390f, 900f, 170f);

        Image retryBackground = CreateImage(background.rectTransform, "RetryButton",
            new Color(0.58f, 0.08f, 0.09f, 0.96f));
        retryButton = retryBackground.rectTransform;
        SetNormalizedRect(retryButton, 618f, 620f, 300f, 84f);
        Text retryText = CreateText(retryButton, "Label", "다시 시작", 29,
            TextAnchor.MiddleCenter, Color.white);
        Stretch(retryText.rectTransform, 8f);
        expiredOverlay.SetActive(false);
    }

    private void RefreshVisual()
    {
        if (timerText == null || redFill == null || walker == null)
            return;

        int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, RemainingSeconds));
        timerText.text = $"남은 시간  {totalSeconds / 60:00}:{totalSeconds % 60:00}";
        timerText.color = Time.unscaledTime < penaltyFlashUntil
            ? new Color(1f, 0.2f, 0.17f, 1f)
            : Color.white;

        if (timerPanel != null) timerPanel.color = settings.panelColor;
        redFill.color = settings.redBarColor;
        float progress = 1f - RemainingRatio;
        redFillGradient.Configure(settings.redBarMiddleColor, settings.redBarEndColor, progress);
        redFill.rectTransform.anchorMin = new Vector2(progress, 0f);
        redFill.rectTransform.anchorMax = Vector2.one;
        redFill.rectTransform.offsetMin = Vector2.zero;
        redFill.rectTransform.offsetMax = Vector2.zero;

        float characterX = Mathf.Lerp(settings.trackLeft, settings.trackRight, progress);
        walker.rectTransform.anchoredPosition = new Vector2(characterX, settings.walkerY);
    }

    private static void EnsureSharedSession(float durationSeconds)
    {
        if (sharedSessionInitialized)
            return;

        ResetSharedSession(durationSeconds);
    }

    private static void AdvanceSharedTime()
    {
        if (GameSaveSession.InputBlocked || GamePresentation.ClockBlocked)
        {
            sharedLastClockTime = Time.realtimeSinceStartupAsDouble;
            return;
        }
        if (!sharedSessionInitialized || sharedSessionStopped || sharedRemainingSeconds <= 0f)
            return;

        double now = Time.realtimeSinceStartupAsDouble;
        float elapsed = (float)System.Math.Max(0d, now - sharedLastClockTime);
        sharedLastClockTime = now;
        sharedRemainingSeconds = Mathf.Max(0f, sharedRemainingSeconds - elapsed);
    }

    private static void DeductSharedTime(float seconds)
    {
        AdvanceSharedTime();
        if (!sharedSessionInitialized || sharedRemainingSeconds <= 0f)
            return;

        sharedRemainingSeconds = Mathf.Max(0f, sharedRemainingSeconds - Mathf.Max(0f, seconds));
    }

    private void SynchronizeSharedTime()
    {
        TotalSeconds = SharedTotalSeconds;
        RemainingSeconds = SharedRemainingSeconds;
    }

    private void AnimateWalker()
    {
        Sprite[] frames = characterFrames ?? settings.walkingFrames;
        if (walker == null || frames == null || frames.Length == 0)
            return;

        int frame = Mathf.FloorToInt(Time.unscaledTime * settings.animationFramesPerSecond) % frames.Length;
        walker.sprite = frames[frame];
        Vector2 position = walker.rectTransform.anchoredPosition;
        position.y = settings.walkerY + Mathf.Sin(Time.unscaledTime * 16f) * 2f;
        walker.rectTransform.anchoredPosition = position;
    }

    private Image CreateImage(RectTransform parent, string objectName, Color color)
    {
        GameObject imageObject = new GameObject(objectName);
        imageObject.transform.SetParent(parent, false);
        imageObject.AddComponent<RectTransform>();
        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text CreateText(
        RectTransform parent,
        string objectName,
        string content,
        int fontSize,
        TextAnchor alignment,
        Color color)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        textObject.AddComponent<RectTransform>();
        Text text = textObject.AddComponent<Text>();
        text.font = uiFont;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private static void SetNormalizedRect(
        RectTransform rect,
        float x,
        float y,
        float width,
        float height)
    {
        rect.anchorMin = new Vector2(x / ReferenceWidth, 1f - (y + height) / ReferenceHeight);
        rect.anchorMax = new Vector2((x + width) / ReferenceWidth, 1f - y / ReferenceHeight);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Stretch(RectTransform rect, float margin = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(margin, margin);
        rect.offsetMax = new Vector2(-margin, -margin);
    }

    private static Font CreateRuntimeFont()
    {
        return GameUiFont.Current;
    }
}
