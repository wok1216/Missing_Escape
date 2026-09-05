using UnityEngine;

[CreateAssetMenu(fileName = "Room4PuzzleSettings", menuName = "Room 4/Puzzle Settings")]
public class Room4PuzzleSettings : ScriptableObject
{
    [Header("비밀번호")]
    [Tooltip("신문 낱말퀴즈로 알아내는 서랍 비밀번호입니다. 숫자 다섯 자리로 입력하세요.")]
    public string drawerPassword = string.Empty;

    [Tooltip("지도와 필름 단서로 알아내는 출입문 비밀번호입니다. 숫자 네 자리로 입력하세요.")]
    public string doorPassword = string.Empty;

    [Header("지도 위 필름 글자")]
    [Tooltip("필름을 지도에 올렸을 때 첫 번째로 표시할 글자입니다.")]
    public string firstMapClue = "Z8";

    [Tooltip("필름을 지도에 올렸을 때 두 번째로 표시할 글자입니다.")]
    public string secondMapClue = "Y6";

    [Tooltip("1536 x 1024 화면 기준 첫 번째 글자의 중심 위치입니다. X는 오른쪽, Y는 아래쪽으로 커집니다.")]
    public Vector2 firstMapCluePosition = new Vector2(380f, 225f);

    [Tooltip("1536 x 1024 화면 기준 두 번째 글자의 중심 위치입니다. X는 오른쪽, Y는 아래쪽으로 커집니다.")]
    public Vector2 secondMapCluePosition = new Vector2(970f, 790f);

    [Tooltip("두 글자가 차지하는 영역의 크기입니다.")]
    public Vector2 mapClueSize = new Vector2(190f, 90f);

    [Range(16, 120)]
    public int mapClueFontSize = 48;

    public Color mapClueColor = new Color(0.88f, 0.04f, 0.03f, 1f);

    public bool IsDrawerPasswordConfigured => IsDigitPassword(drawerPassword, 5);
    public bool IsDoorPasswordConfigured => IsDigitPassword(doorPassword, 4);

    private static bool IsDigitPassword(string value, int requiredLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length != requiredLength)
            return false;

        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]))
                return false;
        }

        return true;
    }
}
