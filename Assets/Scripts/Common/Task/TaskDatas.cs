using System.Collections.Generic;
using MongoDB.Bson.Serialization.Attributes;
using Unity.Netcode;

/// <summary>
/// 玩家任务列表的持久化数据与网络快照，使用版本号识别同步批次。
/// </summary>
public class TaskDatas : INetworkSerializable
{
    // 网络同步批次，不写入持久化文档。
    [BsonIgnore]
    public int dataVersion;
    public List<TaskData> tasks = new List<TaskData>();
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        // 固定顺序：版本、数量、逐条任务数据；读写两端必须保持一致。
        serializer.SerializeValue(ref dataVersion);
        if (tasks == null)
            tasks = new List<TaskData>();
        int count = tasks.Count;
        serializer.SerializeValue(ref count);
        if (count < 0 || count > 4096)
            throw new System.InvalidOperationException("任务列表数量无效。");
        // NGO 可复用同一对象读取新快照，先清空旧列表，防止多次同步累加任务。
        if (serializer.IsReader)
            tasks.Clear();
        for (int i = 0; i < count; i++)
        {
            if (serializer.IsReader)
            {
                TaskData taskData = new TaskData();
                serializer.SerializeValue(ref taskData);
                tasks.Add(taskData);
            }
            else
            {
                TaskData taskData = tasks[i];
                serializer.SerializeValue(ref taskData);
            }
        }
    }

    public void AddDataVersion()
    {
        dataVersion += 1;
    }
}
