/// <summary>
/// 等待死亡动画接近结束，再回收怪物网络对象并释放刷怪槽位。
/// </summary>
public class MonsterDieState : MonsterStateBase
{
    public override void Enter()
    {
        serverController.PlayAnimation("Die");
    }

    public override void Update()
    {
        if (serverController.CheckAnimationState("Die", out float normalizedTime) && normalizedTime >= 0.95f)
        {
            serverController.Die();
        }
    }
}
