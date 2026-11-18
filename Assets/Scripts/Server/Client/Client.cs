using JKFrame;

/// <summary>
/// 保存一个连接的会话状态、玩家存档与已生成角色引用，断线后归还连接记录池。
/// </summary>
public class Client
{
    public ulong clientId;
    public ClientState clientState;
    public PlayerData playerData;
    public PlayerServerController playerController;
    public void OnDestroy()
    {
        playerData = null;
        this.ObjectPushPool();
    }
}
