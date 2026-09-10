using UnityEngine;

[CreateAssetMenu(fileName = "RoomTimerSettings", menuName = "Room Timer/Layout Settings")]
public class RoomTimerSettings : ScriptableObject
{
    [Header("타이머 전체 위치와 크기")]
    [Tooltip("오른쪽 위 기준 위치입니다. X를 더 작게 하면 왼쪽, Y를 더 작게 하면 아래로 이동합니다.")]
    public Vector2 anchoredPosition = new Vector2(-100f, -16f);

    [Tooltip("타이머 UI 전체 크기입니다.")]
    public Vector2 size = new Vector2(476f, 132f);

    [Tooltip("타이머 뒤 배경색입니다. 현재 기획값은 RGBA(53, 52, 52, 189)입니다.")]
    public Color panelColor = new Color32(53, 52, 52, 0);

    [Header("게이지 그림")]
    public Sprite gaugeSprite;
    public Sprite[] walkingFrames;

    [Range(0f, 1f)]
    [Tooltip("게이지바 그림의 투명도입니다. 낮출수록 뒤쪽 빨간 바가 더 잘 보입니다.")]
    public float gaugeOpacity = 0.2f;

    [Tooltip("게이지 그림의 좌우 여백입니다.")]
    public float gaugeHorizontalMargin = 10f;

    [Header("빨간 잔여시간 바 위치")]
    [Tooltip("타이머 왼쪽 끝을 기준으로 빨간 바가 시작하는 X 위치입니다.")]
    public float trackLeft = 42f;

    [Tooltip("타이머 왼쪽 끝을 기준으로 빨간 바가 끝나는 X 위치입니다.")]
    public float trackRight = 457f;

    [Tooltip("타이머 가운데를 기준으로 빨간 바의 세로 위치입니다.")]
    public float trackY = -7f;

    [Tooltip("빨간 바의 높이입니다.")]
    public float trackHeight = 34f;

    public Color redBarColor = new Color(216f / 255f, 58f / 255f, 50f / 255f, 0.75f);

    public Color redBarMiddleColor = new Color32(139, 23, 29, 255);
    public Color redBarEndColor = new Color32(53, 7, 12, 255);

    [Header("걷는 사람")]
    public Vector2 walkerSize = new Vector2(42f, 78f);
    public float walkerY = 7f;
    [Min(1f)] public float animationFramesPerSecond = 8f;

    public bool IsReady =>
        gaugeSprite != null &&
        walkingFrames != null &&
        walkingFrames.Length > 0;
}
