using UnityEngine;

/// <summary>
/// 播放死亡动画并等待当前配置计时，随后通知控制器处理死亡结束。
/// </summary>
public class PlayerDieState : PlayerStateBase
{
    private float timer;
    private bool finished;
    public override void Enter()
    {
        serverController.PlayAnimation("Die");
        timer = ServerResSystem.serverConfig.playerDieTime;
        finished = false;
    }

    public override void Update()
    {
        if (finished) return;
        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            finished = true;
            serverController.OnDieAnimationEnd();
        }
    }
}
