/// <summary>
/// 背包中的消耗品实例，保存配置 ID、堆叠数量并支持独立复制。
/// </summary>
public class ConsumableData : StackableItemDataBase
{
    public override ItemType GetItemType()
    {
        return ItemType.Consumable;
    }

    public override ItemDataBase Copy()
    {
        return new ConsumableData{id = id, count = count};
    }
}
