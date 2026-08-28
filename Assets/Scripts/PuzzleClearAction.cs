using UnityEngine;

public class PuzzleClearAction : MonoBehaviour
{
    [Header("클리어 후 표시")]
    public GameObject objectToShow;

    [Header("클리어 후 숨김")]
    public GameObject objectToHide;

    [Header("선택 효과음")]
    public AudioSource audioSource;
    public AudioClip clearSound;

    public void ExecuteClearAction()
    {
        if (objectToShow != null)
            objectToShow.SetActive(true);

        if (objectToHide != null)
            objectToHide.SetActive(false);

        if (audioSource != null && clearSound != null)
            audioSource.PlayOneShot(clearSound);

        Debug.Log("원형 퍼즐 클리어 함수 실행!", this);
    }
}
