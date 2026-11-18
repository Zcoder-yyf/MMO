using Unity.Netcode;

/// <summary>
/// 一条进行中任务的运行数据，只保存任务配置 ID 与当前进度。
/// </summary>
public class TaskData : INetworkSerializable
{
    public string taskConfigId;
    public int taskProgress;
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref taskConfigId);
        serializer.SerializeValue(ref taskProgress);
    }
}
