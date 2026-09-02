using UnityEngine;

[CreateAssetMenu(fileName = "Room2ImageLibrary", menuName = "Room 2/Image Library")]
public sealed class Room2ImageLibrary : ScriptableObject
{
    // Legacy whole-frame hook-present reference kept only for source comparison/future patch extraction.
    // Room2View must not choose it as a playable whole background.
    public Sprite overviewHookAvailable;
    // Hook-removed overview is the stable playable overview background.
    public Sprite overviewHookCollected;
    // Replaceable independent room-object art. Null means Room2View renders an object-local placeholder.
    public Sprite oldMetalHook;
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
