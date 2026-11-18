/// <summary>
/// 玩家网络对象在客户端的生成通知，由订阅者判断归属并连接相机、输入和界面。
/// </summary>
public struct SpawnPlayerEvent
{
    public PlayerController newPlayer;
}

/// <summary>
/// 怪物网络对象生成通知，供客户端建立血条等本地表现。
/// </summary>
public struct SpawnMonsterEvent
{
    public MonsterController newMonster;
}
