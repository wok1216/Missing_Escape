using UnityEngine;

// Reads the actual runtime GUI.Box skin used by the reference prototype.
// Only its texture is reused: uGUI still owns drawing order, clipping and input.
public sealed class HotspotBoxSkin : MonoBehaviour
{
    private static HotspotBoxSkin instance;
    private Sprite boxSprite;
    private Texture2D sourceTexture;
    private Vector4 sourceBorder;

    public static Sprite Sprite
    {
        get
        {
            EnsureInstance();
            return instance != null ? instance.boxSprite : null;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnsureInstance()
    {
        if (instance != null || !Application.isPlaying) return;
        GameObject root = new GameObject("SharedHotspotBoxSkin");
        instance = root.AddComponent<HotspotBoxSkin>();
        DontDestroyOnLoad(root);
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        GUISkin skin = HotspotVisualSettings.Current.hoverSkin;
        GUIStyle style = (skin != null ? skin : GUI.skin).box;
        Texture2D texture = style.hover.background != null ? style.hover.background : style.normal.background;
        Vector4 border = new Vector4(style.border.left, style.border.bottom, style.border.right, style.border.top);
        if (texture == sourceTexture && border == sourceBorder && boxSprite != null) return;

        if (boxSprite != null) Destroy(boxSprite);
        boxSprite = null;
        sourceTexture = texture;
        sourceBorder = border;
        if (texture == null) return;

        boxSprite = UnityEngine.Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, border);
        boxSprite.name = "Runtime GUI.Box Hotspot Skin";
        boxSprite.hideFlags = HideFlags.HideAndDontSave;
    }

    private void OnDestroy()
    {
        if (boxSprite != null) Destroy(boxSprite);
        if (instance == this) instance = null;
    }
}
