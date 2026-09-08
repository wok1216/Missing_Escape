using System;
using UnityEngine;

public sealed class Room2SurfacePresentation
{
    private readonly Room2GameController controller;
    private readonly Room2ImageLibrary library;

    public Room2SurfacePresentation(Room2GameController controller, Room2ImageLibrary library)
    {
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
        this.library = library;
    }

    public Sprite GetBackground(Room2ViewSurface surface)
    {
        if (library == null)
            return null;

        switch (surface)
        {
            case Room2ViewSurface.Overview:
                return library.overviewHookCollected;
            case Room2ViewSurface.ComputerArea:
                return controller.IsDrawerOpen && library.computerAreaDrawerOpen != null
                    ? library.computerAreaDrawerOpen : library.computerAreaDrawerClosed;
            case Room2ViewSurface.ComputerCloseup:
                return controller.Rules.IsMemoAvailable && library.computerCloseupUsbInserted != null
                    ? library.computerCloseupUsbInserted
                    : library.computerCloseup;
            case Room2ViewSurface.SinkArea:
                return library.sinkEnlargerArea;
            case Room2ViewSurface.SinkCloseup:
                if (!controller.Rules.IsSinkDrained)
                    return library.sinkCloseupPlugged;
                if (!controller.Rules.AreSinkPhotosCollected && library.sinkCloseupDrainedWithPhotos != null)
                    return library.sinkCloseupDrainedWithPhotos;
                return library.sinkCloseupDrained != null ? library.sinkCloseupDrained : library.sinkCloseupPlugged;
            case Room2ViewSurface.EnlargerCloseup:
                return library.enlargerCloseupBeforeUse != null
                    ? library.enlargerCloseupBeforeUse
                    : library.sinkEnlargerAreaCloseup;
            case Room2ViewSurface.EnlargerReveal:
                if (controller.EnlargerWorkspace.TryGetPhoto(out Room2SinkPhoto photo))
                {
                    if (!controller.EnlargerWorkspace.IsMagnified)
                        return library.EnlargerLoadedPresentation(photo);

                    Sprite result = library.EnlargerResultFor(photo);
                    if (result != null)
                        return result;
                    Sprite sharedMagnified = library.EnlargerMagnifiedPresentation();
                    return sharedMagnified != null ? sharedMagnified : library.EnlargedEmptyFloorBase;
                }
                return library.EnlargedEmptyFloorBase;
            case Room2ViewSurface.DoorCloseup:
                return library.doorCloseup;
            case Room2ViewSurface.Keypad:
                return library.keypadCloseup;
            default:
                return null;
        }
    }

    public string GetTitle(Room2ViewSurface surface)
    {
        switch (surface)
        {
            case Room2ViewSurface.Overview: return "2번 방 · 암실";
            case Room2ViewSurface.ComputerArea: return "컴퓨터 책상";
            case Room2ViewSurface.ComputerCloseup: return "컴퓨터";
            case Room2ViewSurface.SinkArea: return "싱크대와 확대기";
            case Room2ViewSurface.SinkCloseup: return "싱크대";
            case Room2ViewSurface.EnlargerCloseup: return "확대기";
            case Room2ViewSurface.EnlargerReveal: return controller.EnlargerWorkspace.IsMagnified ? "확대된 사진" : "확대기에 올린 사진";
            case Room2ViewSurface.DoorCloseup: return "철문";
            case Room2ViewSurface.Keypad: return "키패드";
            default: return string.Empty;
        }
    }

    public string GetDefaultHint(Room2ViewSurface surface)
    {
        switch (surface)
        {
            case Room2ViewSurface.Overview: return "방 안 물체를 눌러 가까이 살펴보자.";
            case Room2ViewSurface.ComputerArea: return "컴퓨터 화면과 서랍을 살펴보자.";
            case Room2ViewSurface.ComputerCloseup: return "컴퓨터에 연결할 물건이나 화면을 확인하자.";
            case Room2ViewSurface.SinkArea: return "싱크대와 확대기 중 살펴볼 곳을 누르자.";
            case Room2ViewSurface.SinkCloseup: return "마개와 물 아래를 확인하자.";
            case Room2ViewSurface.EnlargerCloseup: return "사진을 올릴 자리를 확인하자.";
            case Room2ViewSurface.EnlargerReveal: return controller.EnlargerWorkspace.CanEnlarge ? "확대한다를 눌러 사진을 확인하자." : "확대된 결과를 확인하자.";
            case Room2ViewSurface.DoorCloseup: return "문과 키패드를 살펴보자.";
            case Room2ViewSurface.Keypad: return "네 자리 숫자를 누르고 입력한다.";
            default: return string.Empty;
        }
    }
}
