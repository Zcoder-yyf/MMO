/// <summary>
/// 怪物状态机使用的同步状态标识；枚举数值也会写入网络变量。
/// </summary>
public enum MonsterState
{
    Idle,
    None,
    Patrol,
    Pursuit,
    Damage,
    Attack,
    Die,
}
