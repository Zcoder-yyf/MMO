using UnityEngine;

/// <summary>
/// 按技能动画阶段控制转向、伤害窗口和发射事件，退出状态时撤销事件订阅。
/// </summary>
public class MonsterAttackState : MonsterStateBase
{
    private SkillConfig skillConfig => serverController.skillConfig;
    public override void Enter()
    {
        MonsterView view = mainController.View;
        // 状态只在存活期间订阅动画事件，退出时成对撤销，防止对象池复用累积回调。
        view.startSkillHitAction += View_startSkillHitAction;
        view.stopSkillHitAction += View_stopSkillHitAction;
        view.shootAction += View_shootAction;
        StartAttack();
    }

    public override void Exit()
    {
        MonsterView view = mainController.View;
        view.startSkillHitAction -= View_startSkillHitAction;
        view.stopSkillHitAction -= View_stopSkillHitAction;
        view.shootAction -= View_shootAction;
        View_stopSkillHitAction();
    }

    public override void Update()
    {
        if (!serverController.CheckTargetPlayer())
        {
            serverController.ChangeState(MonsterState.Idle);
            return;
        }
        if (serverController.CheckAnimationState(skillConfig.animationName, out float normalizedTime))
        {
            if (normalizedTime < skillConfig.rotateNormalizedTime)
            {
                if (serverController.CheckTargetPlayer())
                {
                    Vector3 dir = serverController.targetPlayer.transform.position - serverController.transform.position;
                    if (dir != Vector3.zero)
                        serverController.transform.rotation = Quaternion.RotateTowards(mainController.View.transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * MonsterServerController.attackRotateSpeed);
                }
            }

            if (normalizedTime >= skillConfig.endNormalizedTime)
            {
                serverController.ChangeState(MonsterState.Pursuit);
            }
        }
    }

    private void StartAttack()
    {
        serverController.weapon?.StopHit();
        serverController.OnAttack();
        serverController.skillConfigIndex = Random.Range(0, mainController.skillConfigList.Count);
        serverController.PlayAnimation(skillConfig.animationName);
        mainController.StartSkillClientRpc(serverController.skillConfigIndex);
    }

    private void View_startSkillHitAction()
    {
        serverController.weapon?.StartHit();
        mainController.StartSkillHitClientRpc();
    }

    private void View_stopSkillHitAction()
    {
        serverController.weapon?.StopHit();
    }

    private void View_shootAction()
    {
        serverController.Shoot();
    }
}
