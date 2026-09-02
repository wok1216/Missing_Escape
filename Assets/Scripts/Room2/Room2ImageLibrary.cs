using UnityEngine;

[CreateAssetMenu(fileName = "Room2ImageLibrary", menuName = "Room 2/Image Library")]
public sealed class Room2ImageLibrary : ScriptableObject
{
    public Sprite overviewHookAvailable;
    // Collected/open/inserted full-frame variants are catalogued as canonical source views
    // for future clipped patches only. Room2View must not choose them as whole backgrounds.
    public Sprite overviewHookCollected;
    public Sprite computerAreaDrawerClosed;
    public Sprite computerAreaDrawerOpen;
    public Sprite computerCloseup;
    public Sprite computerCloseupUsbInserted;
    public Sprite sinkEnlargerArea;
    public Sprite sinkEnlargerAreaCloseup;
    public Sprite sinkCloseupPlugged;
    public Sprite enlargerReveal;
    public Sprite doorCloseup;
    public Sprite keypadCloseup;

    public bool IsReady => overviewHookAvailable != null && overviewHookCollected != null &&
        computerAreaDrawerClosed != null && computerAreaDrawerOpen != null &&
        computerCloseup != null && computerCloseupUsbInserted != null &&
        sinkEnlargerArea != null && sinkEnlargerAreaCloseup != null && sinkCloseupPlugged != null &&
        enlargerReveal != null && doorCloseup != null && keypadCloseup != null;
}
