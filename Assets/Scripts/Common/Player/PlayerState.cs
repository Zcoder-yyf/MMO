/// <summary>
/// 玩家状态机使用的同步状态标识；枚举顺序也决定网络中的状态数值。
/// </summary>
public enum PlayerState
{
    None,
    Idle,
    Move,
    Jump,
    AirDown,
    Attack,
    BeHit,
    Die
}
