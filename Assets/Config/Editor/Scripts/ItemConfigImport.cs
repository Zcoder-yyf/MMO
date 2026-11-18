using System.Collections.Generic;
using System.IO;
using OfficeOpenXml;
using UnityEditor;
using UnityEngine;

/// <summary>按工作表顺序导入武器、消耗品和材料，并保留已有配置资产及其 GUID。</summary>
public static class ItemConfigImport
{
    #region 三类物品的表格导入

    [MenuItem("Project/导入物品表格", priority = 1)]
    public static void Import()
    {
        string excelPath = Path.Combine(Application.dataPath, "Config/Excel/物品配置.xlsx");
        FileInfo fileInfo = new FileInfo(excelPath);
        using (ExcelPackage excelPackage = new ExcelPackage(fileInfo))
        {
            for (int i = 1; i <= 3; i++)
            {
                ExcelWorksheet workSheet = excelPackage.Workbook.Worksheets[i];
                if (workSheet.Dimension == null)
                {
                    continue;
                }

                int maxRow = workSheet.Dimension.End.Row;
                for (int x = 2; x <= maxRow; x++)
                {
                    string key = workSheet.Cells[x, 1].Text.Trim();
                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    string chineseName = workSheet.Cells[x, 2].Text.Trim();
                    string englishName = workSheet.Cells[x, 3].Text.Trim();
                    string chineseDescription = workSheet.Cells[x, 4].Text.Trim();
                    string englishDescription = workSheet.Cells[x, 5].Text.Trim();
                    int price = int.Parse(workSheet.Cells[x, 6].Text.Trim());
                    //合成
                    string craftString = workSheet.Cells[x, 7].Text.Trim();
                    string[] craftSplitStrings = craftString.Split(',');
                    ItemCraftConfig itemCraftConfig = new ItemCraftConfig();
                    for (int s = 0; s < craftSplitStrings.Length - 1; s += 2)
                    {
                        string name = craftSplitStrings[s];
                        int count = int.Parse(craftSplitStrings[s + 1]);
                        itemCraftConfig.itemDic.Add(name, count);
                    }

                    if (i == 1)
                    {
                        // 第八列是武器攻击力。
                        float attackValue = float.Parse(workSheet.Cells[x, 8].Text.Trim());
                        // 当前物品对应的资源路径
                        string configPath = $"Assets/Config/Item/Weapon/{key}.asset";
                        string iconPath = $"Assets/Res/Icon/Weapon/{key}.png";
                        string prefabPath = $"Assets/Prefab/Weapon/{key}.prefab";
                        string slotPrefabPath = "UI_WeaponSlot";
                        // 尝试读取已有配置
                        WeaponConfig itemConfig = AssetDatabase.LoadAssetAtPath<WeaponConfig>(configPath);
                        bool isCreate = itemConfig == null;
                        // 配置不存在，就创建一个配置对象
                        if (isCreate)
                        {
                            itemConfig = ScriptableObject.CreateInstance<WeaponConfig>();
                        }

                        // 填写所有物品都有的公共字段
                        SetConfigCommon(itemConfig, chineseName, englishName, chineseDescription, englishDescription, iconPath, slotPrefabPath, price, itemCraftConfig);
                        // 填写武器独有的字段
                        itemConfig.attackValue = attackValue;
                        itemConfig.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                        // 标记配置已经修改
                        EditorUtility.SetDirty(itemConfig);
                        if (isCreate)
                        {
                            AssetDatabase.CreateAsset(itemConfig, configPath);
                        }
                        else
                        {
                            AssetDatabase.SaveAssetIfDirty(itemConfig);
                        }
                    }
                    else if (i == 2)
                    {
                        // 第八列是消耗品生命值回复量。
                        float hpRegeneration = float.Parse(workSheet.Cells[x, 8].Text.Trim());
                        string configPath = $"Assets/Config/Item/Consumable/{key}.asset";
                        string iconPath = $"Assets/Res/Icon/Consumable/{key}.png";
                        string slotPrefabPath = "UI_ConsumableSlot";
                        int defaultCountOnShop = int.Parse(workSheet.Cells[x, 9].Text.Trim());
                        ConsumableConfig itemConfig = AssetDatabase.LoadAssetAtPath<ConsumableConfig>(configPath);
                        bool isCreate = itemConfig == null;
                        if (isCreate)
                        {
                            itemConfig = ScriptableObject.CreateInstance<ConsumableConfig>();
                        }

                        SetConfigCommon(itemConfig, chineseName, englishName, chineseDescription, englishDescription, iconPath, slotPrefabPath, price, itemCraftConfig);
                        // 保存消耗品独有的生命值回复量
                        itemConfig.HPRegeneration = hpRegeneration;
                        itemConfig.defaultCountInShop = defaultCountOnShop;
                        EditorUtility.SetDirty(itemConfig);
                        if (isCreate)
                        {
                            AssetDatabase.CreateAsset(itemConfig, configPath);
                        }
                        else
                        {
                            AssetDatabase.SaveAssetIfDirty(itemConfig);
                        }
                    }
                    else if (i == 3)
                    {
                        string configPath = $"Assets/Config/Item/Material/{key}.asset";
                        string iconPath = $"Assets/Res/Icon/Material/{key}.png";
                        string slotPrefabPath = "UI_MaterialSlot";
                        int defaultCountOnShop = int.Parse(workSheet.Cells[x, 8].Text.Trim());
                        MaterialConfig itemConfig = AssetDatabase.LoadAssetAtPath<MaterialConfig>(configPath);
                        bool isCreate = itemConfig == null;
                        if (isCreate)
                        {
                            itemConfig = ScriptableObject.CreateInstance<MaterialConfig>();
                        }

                        SetConfigCommon(itemConfig, chineseName, englishName, chineseDescription, englishDescription, iconPath, slotPrefabPath, price, itemCraftConfig);
                        itemConfig.defaultCountInShop = defaultCountOnShop;
                        EditorUtility.SetDirty(itemConfig);
                        if (isCreate)
                        {
                            AssetDatabase.CreateAsset(itemConfig, configPath);
                        }
                        else
                        {
                            AssetDatabase.SaveAssetIfDirty(itemConfig);
                        }
                    }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("物品配置导入完成");
        }
    }

    #endregion

    #region 公共配置字段与资源绑定

    private static void SetConfigCommon(ItemConfigBase itemConfig, string chineseName, string englishName, string chineseDescription, string englishDescription, string iconPath, string slotPrefabPath, int price, ItemCraftConfig itemCraftConfig)
    {
        itemConfig.craftConfig = itemCraftConfig;
        //填写名称字典
        itemConfig.nameDic = new Dictionary<LanguageType, string>()
        {{LanguageType.SimplifiedChinese, chineseName}, {LanguageType.English, englishName}};
        //填写描述字典
        itemConfig.descriptionDic = new Dictionary<LanguageType, string>()
        {{LanguageType.SimplifiedChinese, chineseDescription}, {LanguageType.English, englishDescription}};
        //绑定图标
        itemConfig.icon = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
        if (string.IsNullOrEmpty(itemConfig.slotPrefabPath))
        {
            itemConfig.slotPrefabPath = slotPrefabPath;
        }

        itemConfig.price = price;
    }

    #endregion

}
