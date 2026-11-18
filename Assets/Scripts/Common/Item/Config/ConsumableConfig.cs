using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 消耗品配置，提供商店默认数量、生命回复属性与客户端描述。
/// </summary>
[CreateAssetMenu(menuName = "Config/Item/" + nameof(ConsumableConfig))]
public class ConsumableConfig : ItemConfigBase
{
    [FormerlySerializedAs("defaultCountShopWindow")]
    public int defaultCountInShop;
    public float HPRegeneration; //HP回复量
    public override ItemDataBase GetDefaultItemData()
    {
        if (defaultData == null)
            defaultData = new ConsumableData{id = this.name, count = defaultCountInShop};
        return defaultData;
    }

#if !UNITY_SERVER || UNITY_EDITOR
    public override string GetType(LanguageType languageType)
    {
        return LocalizationSystem.GetContent<LocalizationStringData>("消耗品", languageType).content;
    }

    public override string GetDescription(LanguageType languageType)
    {
        string attributeName = LocalizationSystem.GetContent<LocalizationStringData>("生命值回复", languageType).content;
        string description = base.GetDescription(languageType);
        //组合生命值和基础描述
        return $"{attributeName} + {HPRegeneration}, {description}";
    }
#endif
}
