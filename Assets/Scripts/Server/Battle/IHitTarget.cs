/// <summary>
/// 服务端受击约定；攻击方根据返回结果判断本次命中是否需要继续处理击杀任务。
/// </summary>
public interface IHitTarget
{
    public bool BeHit(AttackData attackData);
}

/// <summary>
/// 封装一次命中的伤害、击退和来源位置，供受击状态计算反馈。
/// </summary>
public struct AttackData
{
    public float attackValue;
    public float repelDistance;
    public float repelTime;
    public UnityEngine.Vector3 sourcePosition;
}
