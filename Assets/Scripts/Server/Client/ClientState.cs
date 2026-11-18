/// <summary>
/// 服务端连接的会话阶段，用于约束业务执行范围并筛选广播对象。
/// </summary>
public enum ClientState
{
    Connected, //已连接
    Logined, //已登录
    Gaming //游戏中
}
