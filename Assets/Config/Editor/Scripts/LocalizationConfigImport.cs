using System.Collections.Generic;
using System.IO;
using OfficeOpenXml;
using UnityEditor;
using UnityEngine;

/// <summary>重建全局本地化键值表；运行时按语言与 Key 获取界面文字。</summary>
public static class LocalizationConfigImport
{
    [MenuItem("Project/导入全局本地化", priority = 0)]
    public static void Import()
    {
        // 此导入按整表覆盖：Excel 中的条目构成完整的全局本地化配置。
        string soPath = "Assets/Config/GlobalLocalizationConfig.asset";
        LocalizationConfig localizationConfig = AssetDatabase.LoadAssetAtPath<LocalizationConfig>(soPath);
        localizationConfig.config.Clear();
        string excelPath = Application.dataPath + "/Config/Excel/本地化全局配置.xlsx";
        FileInfo fileInfo = new FileInfo(excelPath);
        using (ExcelPackage excelPackage = new ExcelPackage(fileInfo))
        {
            ExcelWorksheet worksheet = excelPackage.Workbook.Worksheets[1];
            int maxCol = worksheet.Cells.Columns; //不能完全相信 有可能有空行
            //Key 中文 英文
            for (int x = 2; x < maxCol; x++)
            {
                string key = worksheet.Cells[x, 1].Text.Trim();
                if (string.IsNullOrEmpty(key))
                    break;
                string chinese = worksheet.Cells[x, 2].Text.Trim();
                string english = worksheet.Cells[x, 3].Text.Trim();
                localizationConfig.config.Add(key, new Dictionary<LanguageType, LocalizationDataBase>()
                {{LanguageType.SimplifiedChinese, new LocalizationStringData{content = chinese}}, {LanguageType.English, new LocalizationStringData{content = english}}, });
            }
        }

        EditorUtility.SetDirty(localizationConfig);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("完成全局本地化Excel的转换");
    }
}
