using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 子弹的共享网络入口；把发射和命中表现通知转交给客户端控制器。
/// </summary>
public class BulletController : NetworkEntityBase
{
    public BulletConfig config;
    // RPC 由网络层送达客户端后，交给该端控制器播放配置中的表现资源。
    [ClientRpc]
    public void OnReleaseClientRpc()
    {
        ((IBulletClientController)sideController).PlayReleaseEffect();
    }

    [ClientRpc]
    public void OnHitClientRpc(Vector3 point)
    {
        ((IBulletClientController)sideController).PlayHitEffect(point);
    }
}
