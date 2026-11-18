using Unity.Netcode;

/// <summary>
/// 项目使用的网络变量包装，保留 NGO 读写权限并兼容序列化器尚未绑定的检查阶段。
/// </summary>
public class NetVarible<T> : NetworkVariable<T>
{
    public NetVarible(T value = default, NetworkVariableReadPermission readPerm = DefaultReadPerm, NetworkVariableWritePermission writePerm = DefaultWritePerm) : base(value, readPerm, writePerm)
    {
    }

    public override bool IsDirty()
    {
        //本项目中 客户端没有修改网络变量的权限 所以直接过滤且避免NetworkVariableSerialization为null的情况
        // 显式绑定完成后，恢复使用 NGO 原有的脏值比较。
        if (NetworkVariableSerialization<T>.AreEqual == null)
            return false;
        return base.IsDirty();
    }
}
