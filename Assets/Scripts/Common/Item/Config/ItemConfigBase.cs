using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 物品静态配置基类，统一价格、合成材料、本地化展示与默认数据原型。
/// </summary>
public abstract class ItemConfigBase : ConfigBase
{
    public int price;
    public ItemCraftConfig craftConfig;
    // 缓存的是只读用途的默认原型；调用方创建实际背包实例时应使用 Copy。
    protected ItemDataBase defaultData;
    public abstract ItemDataBase GetDefaultItemData();
    public string slotPrefabPath;
    public Sprite icon;
    public Dictionary<LanguageType, string> nameDic;
    public Dictionary<LanguageType, string> descriptionDic;
    public string GetName(LanguageType languageType)
    {
        //就是根据传入的语言，取出对应名称。
        return nameDic[languageType];
    }

    public virtual string GetDescription(LanguageType languageType)
    {
        //就是根据传入的语言，取出对应描述
        return descriptionDic[languageType];
    }

    // 本地化类型文本依赖客户端本地化系统，专用服务端仍可读取静态物品数据。
#if !UNITY_SERVER || UNITY_EDITOR
    public abstract string GetType(LanguageType languageType);
#endif
}

/// <summary>
/// 合成配方：字典键为材料配置 ID，值为所需数量。
/// </summary>
public class ItemCraftConfig
{
    public Dictionary<string, int> itemDic = new Dictionary<string, int>();
}
