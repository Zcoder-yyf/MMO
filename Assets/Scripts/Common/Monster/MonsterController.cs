using JKFrame;

/// <summary>
/// 怪物的共享网络实体，持有怪物配置、同步状态并通知客户端生成。
/// </summary>
public class MonsterController : CharacterControllerBase<MonsterView, IMonsterClientController, IMonsterServerController>
{
    public MonsterConfig monsterConfig;
    public NetVarible<MonsterState> currentState = new NetVarible<MonsterState>(MonsterState.None);
    public override void OnNetworkSpawn()
    {
#if !UNITY_SERVER || UNITY_EDITOR
        // 本地表现订阅生成事件；专用服务器构建不包含这段客户端通知。
        if (IsClient)
            EventSystem.TypeEventTrigger(new SpawnMonsterEvent{newMonster = this});
#endif
        base.OnNetworkSpawn();
    }
}
