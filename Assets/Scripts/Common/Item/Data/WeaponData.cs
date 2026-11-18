/// <summary>
/// 背包中的独立武器实例，通过配置 ID 查找武器属性与资源。
/// </summary>
public class WeaponData : ItemDataBase
{
    public override ItemType GetItemType()
    {
        return ItemType.Weapon;
    }

    public override ItemDataBase Copy()
    {
        return new WeaponData()
        {id = id, };
    }
}
