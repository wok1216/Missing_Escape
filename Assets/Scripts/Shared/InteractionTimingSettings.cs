using UnityEngine;

[CreateAssetMenu(fileName = "InteractionTimingSettings", menuName = "Shared/Interaction Timing Settings")]
public sealed class InteractionTimingSettings : ScriptableObject
{
    [Min(0f), Tooltip("잠금 해제 성공 후 화면으로 돌아가기 전 대기 시간(초). 게임 타이머는 계속 흐릅니다.")]
    public float keypadUnlockSeconds = 1f;

    [Min(0f), Tooltip("확인/사용/획득 등 결과 메시지 표시 시간(초). 호버 힌트나 문서 읽기 창에는 적용하지 않습니다.")]
    public float resultMessageSeconds = 2f;

    private static InteractionTimingSettings current;
    public static InteractionTimingSettings Current
    {
        get
        {
            if (current == null)
            {
                current = Resources.Load<InteractionTimingSettings>("InteractionTimingSettings");
                if (current == null)
                {
                    current = CreateInstance<InteractionTimingSettings>();
                    current.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            return current;
        }
    }

    public float UnlockDelay => ValidSeconds(keypadUnlockSeconds, 1f);
    public float MessageDuration => ValidSeconds(resultMessageSeconds, 2f);

    private static float ValidSeconds(float value, float fallback) =>
        float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Max(0f, value);
}
