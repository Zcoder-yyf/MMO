using UnityEngine;

/// <summary>
/// 按技能时间窗决定连击与转向，由视图事件开关伤害窗口并接收动画位移。
/// </summary>
public class PlayerAttackState : PlayerStateBase
{
    private bool canSwitch;
    private SkillConfig skillConfig => serverController.skillConfig;
    public override void Enter()
    {
        serverController.skillConfigIndex = -1;
        PlayerView view = mainController.View;
        // 伤害窗口和根位移都由本次攻击状态订阅，退出时必须一并清理。
        view.startSkillHitAction += View_startSkillHitAction;
        view.stopSkillHitAction += View_stopSkillHitAction;
        view.rootMotionAction += OnRootMotion;
        StartAttack();
    }

    private void StartAttack()
    {
        // 动画切招可能早于上一招Stop事件，先关闭并清理上一命中窗口。
        serverController.weapon?.StopHit();
        canSwitch = false;
        int attackIndex = serverController.skillConfigIndex + 1;
        if (attackIndex >= mainController.skillConfigList.Count)
            attackIndex = 0;
        serverController.skillConfigIndex = attackIndex;
        serverController.PlayAnimation(skillConfig.animationName);
        mainController.StartSkillClientRpc(attackIndex);
    }

    public override void Update()
    {
        if (serverController.CheckAnimationState(skillConfig.animationName, out float normalizedTime))
        {
            if (serverController.inputData.moveDir != Vector3.zero && normalizedTime < skillConfig.rotateNormalizedTime)
            {
                mainController.View.transform.rotation = Quaternion.RotateTowards(mainController.View.transform.rotation, Quaternion.LookRotation(serverController.inputData.moveDir), Time.deltaTime * serverController.rotateSpeed);
            }

            // 连击只在技能配置允许的时间窗内衔接，未衔接时等待本招结束。
            if (normalizedTime >= skillConfig.switchNormalizedTime && serverController.inputData.attack)
            {
                StartAttack();
            }
            else if (normalizedTime >= skillConfig.endNormalizedTime)
            {
                serverController.ChangeState(serverController.inputData.moveDir == Vector3.zero ? PlayerState.Idle : PlayerState.Move);
            }
        }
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

    private void View_skillCanSwitchAction()
    {
        canSwitch = true;
    }

    private void OnRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
    {
        serverController.animator.speed = serverController.rootMotionMoveSpeedMultiply;
        deltaPosition.x = 0f;
        deltaPosition.z = 0f;
        deltaPosition.y -= 9.8f * Time.deltaTime; //模拟重力
        serverController.characterController.Move(deltaPosition);
        if (deltaPosition != Vector3.zero)
        {
            serverController.UpdateAOICoord();
        }
    }

    public override void Exit()
    {
        PlayerView view = mainController.View;
        view.startSkillHitAction -= View_startSkillHitAction;
        view.stopSkillHitAction -= View_stopSkillHitAction;
        view.rootMotionAction -= OnRootMotion;
        View_stopSkillHitAction();
    }
}
