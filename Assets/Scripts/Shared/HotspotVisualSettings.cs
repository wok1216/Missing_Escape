using UnityEngine;
using UnityEngine.UI;

[CreateAssetMenu(fileName = "HotspotVisualSettings", menuName = "Shared/Hotspot Visual Settings")]
public sealed class HotspotVisualSettings : ScriptableObject
{
    [Tooltip("호버 박스 스킨. 비워두면 testproject와 같은 런타임 기본 GUI.Box 스킨을 사용합니다.")]
    public GUISkin hoverSkin;

    [Tooltip("박스 스킨에 곱하는 호버 색상. A(알파)로 투명도를 조절합니다.")]
    public Color hoverColor = new Color(1f, 1f, 1f, .25f);

    [Tooltip("호환되는 아이템 드래그 대상의 강조색. A(알파)로 투명도를 조절합니다.")]
    public Color dragTargetColor = new Color(.98f, .82f, .18f, .58f);

    [Range(0f, 1f), Tooltip("배경색이 있는 버튼에 호버 색상을 섞는 강도입니다.")]
    public float buttonHoverBlend = .26f;

    private static HotspotVisualSettings current;
    public static HotspotVisualSettings Current
    {
        get
        {
            if (current == null)
            {
                current = Resources.Load<HotspotVisualSettings>("HotspotVisualSettings");
                if (current == null)
                {
                    current = CreateInstance<HotspotVisualSettings>();
                    current.hideFlags = HideFlags.HideAndDontSave;
                }
            }
            return current;
        }
    }

    public void ApplyHover(Image image, Color normalColor = default(Color))
    {
        if (image == null) return;
        if (normalColor.a > .001f)
        {
            // Visible buttons keep their own background; only field regions use the box skin.
            image.color = HoverFor(normalColor);
            return;
        }

        Sprite sprite = HotspotBoxSkin.Sprite;
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.fillCenter = true;
        // Keep the skin border in screen pixels, like the reference IMGUI box.
        Canvas canvas = image.canvas;
        if (sprite != null && canvas != null)
            image.pixelsPerUnitMultiplier = Mathf.Max(.001f, canvas.scaleFactor * canvas.referencePixelsPerUnit / sprite.pixelsPerUnit);
        // No solid-color flash before the runtime skin has been captured.
        image.color = sprite != null ? hoverColor : Color.clear;
    }

    public void ApplyDragHighlight(Image image)
    {
        if (image == null) return;
        // Drag affordances retain their existing filled-region appearance.
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = dragTargetColor;
    }

    public Color HoverFor(Color normalColor)
    {
        if (normalColor.a <= .001f) return hoverColor;
        Color result = Color.Lerp(normalColor, hoverColor, buttonHoverBlend);
        result.a = normalColor.a; // Do not turn opaque button backgrounds into transparent hit areas.
        return result;
    }

    public bool IsDragHighlightVisible(Color color) => color.a > 0f && color == dragTargetColor;
}
