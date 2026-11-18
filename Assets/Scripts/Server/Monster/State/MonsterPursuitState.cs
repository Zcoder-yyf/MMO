using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 在追击时限和搜索范围内靠近存活目标，距离与冷却满足时切入攻击。
/// </summary>
public class MonsterPursuitState : MonsterStateBase
{
    private float timer;
    public override void Enter()
    {
        // 追击时限从进入此状态开始计算；攻击结束再次进入追击时会重新计时。
        timer = config.pursuitTime;
        serverController.StartMove();
    }

    public override void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0 || !serverController.CheckTargetPlayer())
        {
            serverController.SetTargetPlayer(null);
            serverController.ChangeState(MonsterState.Idle);
            return;
        }

        float distance = Vector3.Distance(serverController.transform.position, serverController.targetPlayer.transform.position);
        if (distance > config.searchPlayerRange)
        {
            serverController.SetTargetPlayer(null);
            serverController.ChangeState(MonsterState.Idle);
            return;
        }

        if (distance <= config.attackRange && serverController.CheckAttack())
        {
            serverController.ChangeState(MonsterState.Attack);
            return;
        }

        NavMeshAgent agent = serverController.navMeshAgent;
        if (!agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            serverController.ChangeState(MonsterState.Idle);
            return;
        }
        agent.SetDestination(serverController.targetPlayer.transform.position);
        serverController.UpdateAOICoord();
        serverController.PlayAnimation(serverController.navMeshAgent.velocity == Vector3.zero ? "Idle" : "Move");
    }

    public override void Exit()
    {
        serverController.StopMove();
    }
}
