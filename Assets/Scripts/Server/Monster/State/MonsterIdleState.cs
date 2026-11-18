using UnityEngine;

/// <summary>
/// 在待机等待期间恢复生命并周期索敌，等待结束后转入巡逻。
/// </summary>
public class MonsterIdleState : MonsterStateBase
{
    private float timer;
    public override void Enter()
    {
        serverController.PlayAnimation("Idle");
        timer = Random.Range(config.maxIdleTime / 2f, config.maxIdleTime);
    }

    public override void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            serverController.ChangeState(MonsterState.Patrol);
            return;
        }

        serverController.RecoverHp();
        //搜索玩家
        PlayerServerController player = serverController.SearchPlayer();
        if (player != null)
        {
            serverController.SetTargetPlayer(player);
            serverController.ChangeState(MonsterState.Pursuit);
        }
    }
}
