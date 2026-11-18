/// <summary>
/// 背包中的材料实例，保存配置 ID、堆叠数量并支持独立复制。
/// </summary>
public class MaterialData : StackableItemDataBase
{
    public override ItemType GetItemType()
    {
        return ItemType.Material;
    }

    public override ItemDataBase Copy()
    {
        return new MaterialData()
        {id = id, count = count};
    }
}
