using UnityEngine;

// Bundle the font: browser players must not depend on fonts installed on the host OS.
public static class GameUiFont
{
    private static Font current;
    public static Font Current
    {
        get
        {
            if (current == null)
            {
                current = Resources.Load<Font>("Fonts/NanumGothic-Regular");
                if (current == null)
                    throw new System.InvalidOperationException("Bundled Korean UI font is missing: Fonts/NanumGothic-Regular");
            }
            return current;
        }
    }
}
