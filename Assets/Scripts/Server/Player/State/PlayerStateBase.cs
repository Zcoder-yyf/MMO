using JKFrame;

/// <summary>
/// 玩家状态的公共上下文，将状态机的所有者关联到服务端玩家控制器。
/// </summary>
public class PlayerStateBase : StateBase
{
    protected PlayerServerController serverController;
    protected PlayerController mainController { get => serverController.mainController; }

    public override void UnInit()
    {
        serverController = null;
        base.UnInit();
    }

    public override void Init(IStateMachineOwner owner)
    {
        base.Init(owner);
        serverController = (PlayerServerController)owner;
    }
}
