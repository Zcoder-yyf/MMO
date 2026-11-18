using JKFrame;
using UnityEngine;

/// <summary>
/// 怪物状态的公共上下文，提供服务端控制器、怪物配置与动画进度查询。
/// </summary>
public class MonsterStateBase : StateBase
{
    protected MonsterServerController serverController;
    public MonsterController mainController { get => serverController.mainController; }

    public MonsterConfig config { get => mainController.monsterConfig; }

    public override void UnInit()
    {
        serverController = null;
        base.UnInit();
    }

    public override void Init(IStateMachineOwner owner)
    {
        base.Init(owner);
        serverController = (MonsterServerController)owner;
    }

    public bool CheckAnimationState(string stateName, out float normalizedTime)
    {
        AnimatorStateInfo nextInfo = serverController.animator.GetNextAnimatorStateInfo(0);
        if (nextInfo.IsName(stateName))
        {
            normalizedTime = nextInfo.normalizedTime;
            return true;
        }

        AnimatorStateInfo currentInfo = serverController.animator.GetCurrentAnimatorStateInfo(0);
        normalizedTime = currentInfo.normalizedTime;
        return currentInfo.IsName(stateName);
    }
}
