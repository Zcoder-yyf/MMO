using UnityEngine;

/// <summary>
/// 约定子弹客户端的发射与命中特效入口，使 Common 无需依赖具体客户端类。
/// </summary>
public interface IBulletClientController : INetworkController
{
    public void PlayReleaseEffect();
    public void PlayHitEffect(Vector3 point);
}
