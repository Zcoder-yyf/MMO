using UnityEngine;

/// <summary>
/// 根据伤害来源计算击退，等待击退与受伤动画结束后返回追击或巡逻。
/// </summary>
public class MonsterDamageState : MonsterStateBase
{
    private float repelTimer;
    private float repelSpeed;
    private Vector3 repelDir;
    public override void Enter()
    {
        serverController.PlayAnimation("Damage");
    }

    public void SetAttackData(AttackData attackData)
    {
        repelTimer = attackData.repelTime;
        // 零击退时长按零速度处理，避免计算距离/时长时出现除零。
        repelSpeed = attackData.repelTime > 0 ? attackData.repelDistance / attackData.repelTime : 0;
        repelDir = serverController.transform.position - attackData.sourcePosition;
        repelDir.Normalize();
    }

    public override void Update()
    {
        repelTimer -= Time.deltaTime;
        if (repelTimer <= 0 && (serverController.CheckAnimationState("Damage", out float normalizedTime) && normalizedTime >= 0.95f))
        {
            if (serverController.CheckTargetPlayer())
            {
                serverController.ChangeState(MonsterState.Pursuit);
            }
            else
            {
                serverController.ChangeState(MonsterState.Patrol);
            }
        }
        else if (repelTimer > 0)
        {
            Vector3 motion = repelSpeed * repelDir;
            motion.y = -5f;
            serverController.characterController.Move(motion * Time.deltaTime);
            serverController.UpdateAOICoord();
        }
    }
}
