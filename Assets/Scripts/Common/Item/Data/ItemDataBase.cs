using MongoDB.Bson.Serialization.Attributes;
using Unity.Netcode;

/// <summary>
/// 可持久化和网络序列化的物品实例基类，通过配置 ID 关联静态资源。
/// </summary>
 // MongoDB 通过已知派生类型恢复物品；网络快照由外层 ItemType 标记选择具体类型。
[BsonKnownTypes(typeof(WeaponData), typeof(ConsumableData), typeof(MaterialData))]
public abstract class ItemDataBase : INetworkSerializable
{
    public string id; //对应物品的id 同时也是配置在Addressables中的key
    public abstract ItemType GetItemType();
    public virtual void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        //发送时候把id写入网络数据
        //接受时读取网络数据 填回id
        serializer.SerializeValue(ref id);
    }

    // 返回独立运行数据，避免多个格子或配置原型共享可变数量。
    public abstract ItemDataBase Copy();
}
