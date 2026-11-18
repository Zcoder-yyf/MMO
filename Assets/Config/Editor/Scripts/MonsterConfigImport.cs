using System.Collections.Generic;
using System.IO;
using OfficeOpenXml;
using UnityEditor;
using UnityEngine;

/// <summary>把怪物表中的数值写入同名配置，模型、技能等预制体设置仍由资源配置维护。</summary>
public static class MonsterConfigImport
{
    [MenuItem("Project/导入怪物表格", priority = 2)]
    public static void Import()
    {
        string excelPath = Application.dataPath + "/Config/Excel/怪物配置.xlsx";
        FileInfo fileInfo = new FileInfo(excelPath);
        using (ExcelPackage excelPackage = new ExcelPackage(fileInfo))
        {
            ExcelWorksheet worksheet = excelPackage.Workbook.Worksheets[1];
            int maxCol = worksheet.Cells.Columns;
            for (int x = 2; x < maxCol; x++)
            {
                string key = worksheet.Cells[x, 1].Text.Trim();
                if (string.IsNullOrEmpty(key))
                    break;
                string configPath = $"Assets/Config/Monster/{key}.asset";
                MonsterConfig monsterConfig = AssetDatabase.LoadAssetAtPath<MonsterConfig>(configPath);
                // 更新现有资产时不替换对象，保持已绑定的怪物配置引用。
                bool isCreate = monsterConfig == null;
                if (isCreate)
                    monsterConfig = MonsterConfig.CreateInstance<MonsterConfig>();
                monsterConfig.nameDic = new Dictionary<LanguageType, string>()
                {{LanguageType.SimplifiedChinese, worksheet.Cells[x, 2].Text.Trim()}, {LanguageType.English, worksheet.Cells[x, 3].Text.Trim()}, };
                monsterConfig.maxHp = float.Parse(worksheet.Cells[x, 4].Text.Trim());
                monsterConfig.attackValue = float.Parse(worksheet.Cells[x, 5].Text.Trim());
                monsterConfig.maxIdleTime = float.Parse(worksheet.Cells[x, 6].Text.Trim());
                monsterConfig.maxPatrolTime = float.Parse(worksheet.Cells[x, 7].Text.Trim());
                monsterConfig.searchPlayerRange = float.Parse(worksheet.Cells[x, 8].Text.Trim());
                monsterConfig.pursuitTime = float.Parse(worksheet.Cells[x, 9].Text.Trim());
                monsterConfig.audioGroupIndex = int.Parse(worksheet.Cells[x, 10].Text.Trim());
                monsterConfig.attackRange = float.Parse(worksheet.Cells[x, 11].Text.Trim());
                monsterConfig.attackCD = float.Parse(worksheet.Cells[x, 12].Text.Trim());
                EditorUtility.SetDirty(monsterConfig);
                if (isCreate)
                    AssetDatabase.CreateAsset(monsterConfig, configPath);
                else
                    AssetDatabase.SaveAssetIfDirty(monsterConfig);
            }
        }

        Debug.Log("创建怪物表格成功");
    }
}
