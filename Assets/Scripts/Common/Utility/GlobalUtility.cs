using JKFrame;
using UnityEngine;

/// <summary>
/// 两端共用的背包常量、物品类型查询和按预制体名称复用对象的工具。
/// </summary>
public static class GlobalUtility
{
    public const int itemShortcutBarCount = 8;
    public static ItemType GetItemType(ItemDataBase data)
    {
        if (data == null)
            return ItemType.Empty;
        return data.GetItemType();
    }

    public static GameObject GetOrInstancetiate(GameObject prefab, Transform parent)
    {
        GameObject obj = PoolSystem.GetGameObject(prefab.name, parent);
        if (obj == null)
        {
            obj = GameObject.Instantiate(prefab, parent);
            obj.name = prefab.name;
        }

        return obj;
    }
}
