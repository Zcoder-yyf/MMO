using Unity.Netcode;

/// <summary>
/// 可堆叠物品的公共数据，在物品 ID 之后序列化数量。
/// </summary>
public abstract class StackableItemDataBase : ItemDataBase
{
    public int count;
    public override void NetworkSerialize<T>(BufferSerializer<T> serializer)
    {
        base.NetworkSerialize(serializer);
        serializer.SerializeValue(ref count);
    }
}
