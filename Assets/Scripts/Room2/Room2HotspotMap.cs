using System;

public sealed class Room2HotspotDefinition
{
    public Room2HotspotDefinition(
        Room2ViewSurface surface,
        string id,
        float x,
        float y,
        float width,
        float height,
        string hint,
        Action action,
        Func<bool> enabled = null)
    {
        Surface = surface;
        Id = id ?? throw new ArgumentNullException(nameof(id));
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Hint = hint ?? string.Empty;
        Action = action ?? throw new ArgumentNullException(nameof(action));
        Enabled = enabled;
    }

    public Room2ViewSurface Surface { get; }
    public string Id { get; }
    public float X { get; }
    public float Y { get; }
    public float Width { get; }
    public float Height { get; }
    public string Hint { get; }
    public Action Action { get; }
    public Func<bool> Enabled { get; }
}

public sealed class Room2HotspotMap
{
    private readonly Room2GameController controller;
    private readonly Action<Room2ViewSurface> navigate;
    private readonly Action<Room2FieldChoice> beginChoice;
    private readonly Action<string> showMessage;
    private readonly Action refresh;
    private readonly Func<string> activeMappingLabel;
    private readonly Action transitionToRoom3;
    private readonly Action openKeypadEntry;
    private readonly Func<bool> canOpenKeypadEntry;
    private bool onwardTransitionDispatched;

    public Room2HotspotMap(
        Room2GameController controller,
        Action<Room2ViewSurface> navigate,
        Action<Room2FieldChoice> beginChoice,
        Action<string> showMessage,
        Action refresh,
        Func<string> activeMappingLabel,
        Action transitionToRoom3,
        Action openKeypadEntry,
        Func<bool> canOpenKeypadEntry)
    {
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
        this.navigate = navigate ?? throw new ArgumentNullException(nameof(navigate));
        this.beginChoice = beginChoice ?? throw new ArgumentNullException(nameof(beginChoice));
        this.showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
        this.refresh = refresh ?? throw new ArgumentNullException(nameof(refresh));
        this.activeMappingLabel = activeMappingLabel ?? throw new ArgumentNullException(nameof(activeMappingLabel));
        this.transitionToRoom3 = transitionToRoom3;
        this.openKeypadEntry = openKeypadEntry ?? throw new ArgumentNullException(nameof(openKeypadEntry));
        this.canOpenKeypadEntry = canOpenKeypadEntry ?? throw new ArgumentNullException(nameof(canOpenKeypadEntry));
    }

    public void RegisterAll(Action<Room2HotspotDefinition> register)
    {
        if (register == null) throw new ArgumentNullException(nameof(register));

        Register(register, Room2ViewSurface.Overview, "ComputerArea", 45f, 475f, 455f, 320f, "컴퓨터 주변을 자세히 본다", () => navigate(Room2ViewSurface.ComputerArea));
        Register(register, Room2ViewSurface.Overview, "SinkArea", 900f, 500f, 450f, 330f, "싱크대와 확대기를 본다", () => navigate(Room2ViewSurface.SinkArea));
        Register(register, Room2ViewSurface.Overview, "DoorArea", 575f, 300f, 275f, 500f, "철문 쪽으로 간다", () => navigate(Room2ViewSurface.DoorCloseup));
        Register(register, Room2ViewSurface.Overview, "FloorHook", 760f, 925f, 320f, 115f, "바닥의 금속 고리를 확인한다", () => beginChoice(Room2FieldChoice.Hook), () => !controller.Rules.HasHook);

        Register(register, Room2ViewSurface.ComputerArea, "ComputerCloseup", 150f, 145f, 355f, 245f, "컴퓨터 화면을 가까이 본다", () => navigate(Room2ViewSurface.ComputerCloseup));
        Register(register, Room2ViewSurface.ComputerArea, "Drawer", 730f, 455f, 365f, 330f, "서랍을 열어 본다", ToggleDrawer);
        Register(register, Room2ViewSurface.ComputerArea, "DrawerRightPhoto", 805f, 570f, 150f, 120f, "열린 서랍 안의 사진 조각", () => beginChoice(Room2FieldChoice.RightOldPhotoPiece), () => controller.IsDrawerOpen && !controller.Rules.HasRightOldPhotoPiece);

        Register(register, Room2ViewSurface.ComputerCloseup, "ComputerUsbTarget", 215f, 600f, 365f, 170f, "USB를 이곳에 끌어 놓으면 컴퓨터의 메모를 열 수 있다", () => showMessage("인벤토리의 USB를 이곳으로 끌어 놓자."), () => !controller.Rules.IsMemoAvailable);
        Register(register, Room2ViewSurface.ComputerCloseup, "ComputerMemo", 220f, 110f, 760f, 430f, "화면의 메모를 읽는다", ShowComputerMemo, () => controller.Rules.IsMemoAvailable);

        Register(register, Room2ViewSurface.SinkArea, "SinkCloseup", 155f, 545f, 500f, 300f, "물이 찬 싱크대를 자세히 본다", () => navigate(Room2ViewSurface.SinkCloseup));
        Register(register, Room2ViewSurface.SinkArea, "EnlargerCloseup", 875f, 210f, 410f, 610f, "확대기를 자세히 본다", () => navigate(Room2ViewSurface.EnlargerCloseup));
        Register(register, Room2ViewSurface.SinkCloseup, "SinkDrainTarget", 415f, 615f, 340f, 250f, "마개를 당길 도구가 필요하다", () => showMessage("손으로는 마개를 빼기 어렵다. 고리 같은 도구가 필요하다."), () => !controller.Rules.IsSinkDrained);
        Register(register, Room2ViewSurface.SinkCloseup, "SinkPhotos", 350f, 690f, 330f, 150f, "물이 빠진 뒤 드러난 사진을 확인한다", () => beginChoice(Room2FieldChoice.SinkPhotos), () => controller.Rules.IsSinkDrained && !controller.Rules.AreSinkPhotosCollected);

        Register(register, Room2ViewSurface.EnlargerCloseup, "EnlargerPhotoTarget", 905f, 355f, 380f, 530f, "확대기를 확인하거나 젖은 사진을 이곳에 끌어 놓는다", () => beginChoice(Room2FieldChoice.EnlargerObject));
        Register(register, Room2ViewSurface.EnlargerReveal, "EnlargerWorkspacePhotoTarget", 380f, 295f, 650f, 465f, "다른 젖은 사진을 같은 확대기 대상에 끌어 놓아 바꿔 본다", ShowWorkspaceMessage);

        Register(register, Room2ViewSurface.DoorCloseup, "DoorKeypad", 770f, 350f, 170f, 250f, "문 옆 키패드를 누른다", () => navigate(Room2ViewSurface.Keypad), () => !controller.Rules.IsExitUnlocked);
        Register(register, Room2ViewSurface.DoorCloseup, "DoorExit", 430f, 110f, 330f, 760f, "잠금이 풀리면 문을 연다", ShowDoorExitStatus);
        Register(register, Room2ViewSurface.Keypad, "KeypadReopen", 344f, 0f, 714f, 1122f, "키패드 입력창을 다시 연다", openKeypadEntry,
            () => !controller.Rules.IsExitUnlocked && canOpenKeypadEntry());
    }

    private void ToggleDrawer()
    {
        controller.ToggleDrawer();
        refresh();
    }

    private void ShowWorkspaceMessage()
    {
        string mapping = activeMappingLabel();
        showMessage(string.IsNullOrEmpty(mapping) ? "사진은 올려져 있지만 아직 확대하지 않았다." : mapping);
    }

    private void ShowComputerMemo()
    {
        showMessage("① X가 죽었을 때 Y와 W 중 정확히 한 명만 살아 있었다. ② X와 Z는 연달아 죽지 않았다. ③ Y와 Z는 연달아 죽지 않았다. ④ W가 죽었을 때 X와 Y는 모두 살아 있었다.");
    }

    private void ShowDoorExitStatus()
    {
        if (!controller.Rules.IsExitUnlocked)
        {
            showMessage("문은 아직 잠겨 있다.");
            return;
        }

        Room2OnwardResult eligibility = controller.CheckOnwardEligibility();
        if (eligibility == Room2OnwardResult.MissingLeftPiece)
            showMessage("문은 열렸지만 ROOM1의 왼쪽 사진 조각이 필요하다.");
        else if (eligibility == Room2OnwardResult.MissingRightPiece)
            showMessage("문은 열렸지만 서랍의 오른쪽 사진 조각을 챙겨야 한다.");
        else
        {
            if (onwardTransitionDispatched)
                return;
            onwardTransitionDispatched = true;
            showMessage("ROOM2 완료. 두 사진 조각을 가지고 ROOM3로 진행한다.");
            transitionToRoom3?.Invoke();
        }
    }

    private void Register(
        Action<Room2HotspotDefinition> register,
        Room2ViewSurface surface,
        string id,
        float x,
        float y,
        float width,
        float height,
        string hint,
        Action action,
        Func<bool> enabled = null)
    {
        register(new Room2HotspotDefinition(surface, id, x, y, width, height, hint, () => { showMessage(string.Empty); action(); }, enabled));
    }
}
