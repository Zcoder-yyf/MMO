using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 材料物品配置，生成默认堆叠数据并提供客户端类型名称。
/// </summary>
[CreateAssetMenu(menuName = "Config/Item/" + nameof(MaterialConfig))]
public class MaterialConfig : ItemConfigBase
{
    [FormerlySerializedAs("defaultCountShop")]
    [FormerlySerializedAs("defaultCountShopWindow")]
    public int defaultCountInShop;
    public override ItemDataBase GetDefaultItemData()
    {
        if (defaultData == null)
            defaultData = new MaterialData{id = this.name, count = defaultCountInShop};
        return defaultData;
    }

#if !UNITY_SERVER || UNITY_EDITOR
    public override string GetType(LanguageType languageType)
    {
        return LocalizationSystem.GetContent<LocalizationStringData>("材料", languageType).content;
    }
#endif
}
