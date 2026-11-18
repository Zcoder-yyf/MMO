using UnityEngine;

/// <summary>
/// 武器静态配置，关联模型、攻击力与背包中的武器数据原型。
/// </summary>
[CreateAssetMenu(menuName = "Config/Item/" + nameof(WeaponConfig))]
public class WeaponConfig : ItemConfigBase
{
    public GameObject prefab;
    public float attackValue;
    public override ItemDataBase GetDefaultItemData()
    {
        if (defaultData == null)
        {
            defaultData = new WeaponData{id = this.name};
        }

        return defaultData;
    }

#if !UNITY_SERVER || UNITY_EDITOR
    public override string GetType(LanguageType languageType)
    {
        return LocalizationSystem.GetContent<LocalizationStringData>("武器", languageType).content;
    }

    public override string GetDescription(LanguageType languageType)
    {
        string attributeName = LocalizationSystem.GetContent<LocalizationStringData>("攻击力", languageType).content;
        string description = base.GetDescription(languageType);
        //组合攻击力和基础描述
        return $"{attributeName} + {attackValue}, {description}";
    }
#endif
}
