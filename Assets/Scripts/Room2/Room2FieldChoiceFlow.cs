using System;

public sealed class Room2FieldChoiceFlow
{
    private readonly FieldChoiceModal modal;
    private readonly Room2GameController controller;
    private readonly Action<string> showMessage;
    private readonly Action refresh;
    private readonly Action<Room2ViewSurface, bool> navigate;

    public Room2FieldChoiceFlow(
        FieldChoiceModal modal,
        Room2GameController controller,
        Action<string> showMessage,
        Action refresh,
        Action<Room2ViewSurface, bool> navigate)
    {
        this.modal = modal ?? throw new ArgumentNullException(nameof(modal));
        this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
        this.showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
        this.refresh = refresh ?? throw new ArgumentNullException(nameof(refresh));
        this.navigate = navigate ?? throw new ArgumentNullException(nameof(navigate));
    }

    public Room2FieldChoice PendingChoice { get; private set; }
    public bool IsOpen => modal.IsOpen;
    public bool BlocksRaycasts => modal.BlocksRaycasts;

    public void Begin(Room2FieldChoice choice)
    {
        PendingChoice = choice;
        if (choice == Room2FieldChoice.EnlargerObject)
        {
            UseEnlarger();
            return;
        }
        if (choice == Room2FieldChoice.Hook || choice == Room2FieldChoice.RightOldPhotoPiece ||
            choice == Room2FieldChoice.SinkPhotos)
        {
            // Field pickups are immediate; controller checks still own prerequisites and capacity.
            Acquire();
            return;
        }
        BindChoice(choice);
        if (choice == Room2FieldChoice.None)
            modal.Close();
        else
            modal.Open();
    }

    public Room2ActionResult Inspect()
    {
        Room2ActionResult result = GetInspectResult(PendingChoice, out string message);
        if (!string.IsNullOrEmpty(message))
            showMessage(message);
        return result;
    }

    public Room2ActionResult Confirm()
    {
        return PendingChoice == Room2FieldChoice.EnlargerObject ? UseEnlarger() : Acquire();
    }

    public Room2ActionResult Acquire()
    {
        if (PendingChoice == Room2FieldChoice.EnlargerObject)
            return UseEnlarger();

        Room2ActionResult result = AcquirePendingChoice();
        Close();
        ShowResult(result);
        refresh();
        return result;
    }

    public void Cancel()
    {
        Close();
        refresh();
    }

    public void Close()
    {
        PendingChoice = Room2FieldChoice.None;
        modal.Close();
    }

    private void BindChoice(Room2FieldChoice choice)
    {
        ChoiceCopy copy = CopyFor(choice);
        modal.Bind(copy.Title, copy.Description,
            "확인한다", () => Inspect(),
            copy.MiddleLabel, () => Acquire(),
            "취소", Cancel);
    }

    private ChoiceCopy CopyFor(Room2FieldChoice choice)
    {
        if (choice == Room2FieldChoice.Hook)
            return new ChoiceCopy("낡은 금속 고리", "바닥에 떨어져 있다.", "획득한다");
        if (choice == Room2FieldChoice.RightOldPhotoPiece)
            return new ChoiceCopy("흐릿한 사진 조각", "열린 서랍 안에 있다.", "획득한다");
        if (choice == Room2FieldChoice.SinkPhotos)
            return new ChoiceCopy("젖은 사진 네 장", "물이 빠진 싱크대 안에 남았다.", "획득한다");
        if (choice == Room2FieldChoice.EnlargerObject)
            return new ChoiceCopy("사진 확대기", "사진을 올리면 바닥에 비친 상을 크게 확인할 수 있다.", "사용한다");
        return new ChoiceCopy(string.Empty, string.Empty, "획득한다");
    }

    private Room2ActionResult GetInspectResult(Room2FieldChoice choice, out string message)
    {
        if (choice == Room2FieldChoice.Hook)
        {
            message = controller.Rules.HasHook ? "고리가 있던 자리만 남았다." : "낡은 금속 고리다. 마개를 당길 수 있을 것 같다.";
            return Room2ActionResult.Success;
        }
        if (choice == Room2FieldChoice.RightOldPhotoPiece)
        {
            message = controller.Rules.HasRightOldPhotoPiece ? "흐릿한 오른쪽 사진 조각을 다시 확인했다." : "흐릿한 사진 조각이다. 누군가 한 명만 보인다.";
            return Room2ActionResult.Success;
        }
        if (choice == Room2FieldChoice.SinkPhotos)
        {
            bool drained = controller.Rules.IsSinkDrained;
            message = drained ? "물이 빠진 싱크대 바닥에 젖은 사진 네 장이 남아 있다." : "물이 차 있어 사진을 집을 수 없다.";
            return drained ? Room2ActionResult.Success : Room2ActionResult.MissingPrerequisite;
        }
        if (choice == Room2FieldChoice.EnlargerObject)
        {
            message = "사진을 확대기에 올리면 바닥에 확대된 상이 비칠 것 같다.";
            return Room2ActionResult.Success;
        }
        message = string.Empty;
        return Room2ActionResult.IncorrectInput;
    }

    private Room2ActionResult AcquirePendingChoice()
    {
        if (PendingChoice == Room2FieldChoice.Hook)
            return controller.CollectHook();
        if (PendingChoice == Room2FieldChoice.RightOldPhotoPiece)
            return controller.CollectRightOldPhotoPiece();
        if (PendingChoice == Room2FieldChoice.SinkPhotos)
            return controller.CollectSinkPhotos();
        return Room2ActionResult.IncorrectInput;
    }

    private Room2ActionResult UseEnlarger()
    {
        controller.OpenEnlargerBaseWorkspace();
        Close();
        navigate(Room2ViewSurface.EnlargerReveal, true);
        return Room2ActionResult.Success;
    }

    private void ShowResult(Room2ActionResult result)
    {
        showMessage(result == Room2ActionResult.Success ? "확인했다." :
            result == Room2ActionResult.AlreadyComplete ? "이미 처리했다." :
            result == Room2ActionResult.MissingPrerequisite ? "아직 필요한 조건이 갖춰지지 않았다." :
            "맞지 않는다.");
    }

    private struct ChoiceCopy
    {
        public readonly string Title;
        public readonly string Description;
        public readonly string MiddleLabel;

        public ChoiceCopy(string title, string description, string middleLabel)
        {
            Title = title;
            Description = description;
            MiddleLabel = middleLabel;
        }
    }
}
