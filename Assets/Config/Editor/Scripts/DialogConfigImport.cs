using System;
using System.Collections.Generic;
using System.IO;
using OfficeOpenXml;
using UnityEditor;
using UnityEngine;

/// <summary>每个对话工作簿生成一份对话配置，行顺序即客户端播放顺序。</summary>
public class DialogConfigImport
{
    private static string soDirPath = "Assets/Config/Dialog";
    private static string excelDirPath = "Assets/Config/Excel/对话";
    [MenuItem("Project/导入对话", priority = 3)]
    public static void ImportAll()
    {
        string[] filePaths = Directory.GetFiles(excelDirPath, "*.xlsx", SearchOption.AllDirectories);
        foreach (string filePath in filePaths)
        {
            // Excel 打开工作簿时会产生锁文件，不能把它当作有效对话表导入。
            if (filePath.Contains("~$"))
                continue;
            string fullPath = $"{Application.dataPath.Replace("/Assets", "")}/{filePath}";
            ImportExcel(fullPath);
        }
    }

    private static void ImportExcel(string excelPath)
    {
        FileInfo fileInfo = new FileInfo(excelPath);
        string configPath = $"{soDirPath}/{Path.GetFileNameWithoutExtension(fileInfo.Name)}.asset";
        DialogConfig dialogConfig = AssetDatabase.LoadAssetAtPath<DialogConfig>(configPath);
        // 复用已有资产以保留预制体和 Addressables 引用；只重建对话内容。
        bool create = dialogConfig == null;
        if (create)
            dialogConfig = ScriptableObject.CreateInstance<DialogConfig>();
        else
            dialogConfig.stepList.Clear();
        using (ExcelPackage excelPackage = new ExcelPackage(fileInfo))
        {
            ExcelWorksheet worksheet = excelPackage.Workbook.Worksheets[1];
            int maxCol = worksheet.Cells.Columns;
            for (int x = 2; x < maxCol; x++)
            {
                string key = worksheet.Cells[x, 1].Text.Trim();
                if (string.IsNullOrEmpty(key))
                    break;
                DialogStepConfig step = new DialogStepConfig();
                step.player = Convert.ToBoolean(worksheet.Cells[x, 1].Value);
                step.contentDic = new Dictionary<LanguageType, string>()
                {{LanguageType.SimplifiedChinese, worksheet.Cells[x, 2].Text.Trim()}, {LanguageType.English, worksheet.Cells[x, 3].Text.Trim()}, };
                dialogConfig.stepList.Add(step);
            }
        }

        if (create)
            AssetDatabase.CreateAsset(dialogConfig, configPath);
        else
        {
            EditorUtility.SetDirty(dialogConfig);
            AssetDatabase.SaveAssetIfDirty(dialogConfig);
        }
    }
}
