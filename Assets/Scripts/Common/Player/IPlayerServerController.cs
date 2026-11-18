using UnityEngine;

/// <summary>
/// 玩家服务端输入入口；客户端请求经过共享层 ServerRpc 转发至这些方法。
/// </summary>
public interface IPlayerServerController : ICharacterServerController
{
    public void ReceiveMoveInput(Vector3 moveDir);
    public void ReceiveJumpInput();
    public void ReceiveAttackInput(bool value);
}
