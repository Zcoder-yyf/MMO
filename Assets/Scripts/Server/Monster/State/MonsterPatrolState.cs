using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 在出生范围选择可导航位置巡逻，途中优先响应玩家目标并更新AOI坐标。
/// </summary>
public class MonsterPatrolState : MonsterStateBase
{
    private float timer;
    private bool hasPatrolDestination;
    public override void Enter()
    {
        timer = Random.Range(config.maxPatrolTime / 2f, config.maxPatrolTime);
        Vector3 point = serverController.GetPatrolPoint();
        serverController.StartMove();
        NavMeshAgent agent = serverController.navMeshAgent;
        hasPatrolDestination = agent.isOnNavMesh && agent.SetDestination(point);
        if (hasPatrolDestination)
        {
            serverController.PlayAnimation("Move");
        }
        else
        {
            Debug.LogWarning("怪物巡逻目标设置失败，请检查出生点、巡逻目标和 NavMesh。", serverController);
        }
    }

    public override void Update()
    {
        timer -= Time.deltaTime;
        NavMeshAgent agent = serverController.navMeshAgent;
        if (!hasPatrolDestination || timer <= 0 || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
        {
            serverController.ChangeState(MonsterState.Idle);
            return;
        }

        serverController.RecoverHp();
        serverController.UpdateAOICoord();
        PlayerServerController player = serverController.SearchPlayer();
        if (player != null)
        {
            serverController.SetTargetPlayer(player);
            serverController.ChangeState(MonsterState.Pursuit);
            return;
        }

        // 优先响应玩家，再在寻路完成后判断是否到达巡逻点。
        if (agent.pathPending)
            return;
        if (agent.pathStatus == NavMeshPathStatus.PathInvalid || !agent.hasPath || agent.remainingDistance <= Mathf.Max(1f, agent.stoppingDistance))
        {
            serverController.ChangeState(MonsterState.Idle);
        }
    }

    public override void Exit()
    {
        hasPatrolDestination = false;
        serverController.StopMove();
    }
}
