using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using OfficeOpenXml;
using UnityEditor;
using UnityEngine;

/// <summary>解析并校验整张任务表后写入配置，同时重建服务端任务字典。</summary>
public static class TaskConfigImport
{
    #region 导入路径与类型缓存

    private static string soDirPath = "Assets/Config/Task";
    private static string excelFilePath = "Assets/Config/Excel/任务.xlsx";
    private static Dictionary<string, Type> allTaskInfoTypeDic;
    private static Dictionary<string, Type> allTastRewardTypeDic;

    #endregion

    #region 整表解析、任务链校验与资源写入

    [MenuItem("Project/导入任务", priority = 4)]
    public static void Import()
    {
        try
        {
            allTaskInfoTypeDic = FindTypes(typeof(TaskInfoBase));
            allTastRewardTypeDic = FindTypes(typeof(TaskRewardBase));
            using (ExcelPackage excelPackage = new ExcelPackage(new FileInfo(excelFilePath)))
            {
                ExcelWorksheet worksheet = excelPackage.Workbook.Worksheets[1];
                if (worksheet.Dimension == null)
                    throw new FormatException("任务表为空。");
                var tasks = new List<ImportedTask>();
                var taskIds = new HashSet<string>();
                for (int row = 2; row <= worksheet.Dimension.End.Row; row++)
                {
                    string key = worksheet.Cells[row, 1].Text.Trim();
                    if (string.IsNullOrEmpty(key))
                        continue;
                    if (!taskIds.Add(key))
                        throw new FormatException($"第{row}行任务ID重复：{key}");
                    try
                    {
                        tasks.Add(new ImportedTask{row = row, key = key, chineseName = worksheet.Cells[row, 2].Text.Trim(), englishName = worksheet.Cells[row, 3].Text.Trim(), chineseDescription = worksheet.Cells[row, 4].Text.Trim(), englishDescription = worksheet.Cells[row, 5].Text.Trim(), nextTaskId = worksheet.Cells[row, 6].Text.Trim(), taskInfo = ConvertTaskInfo(worksheet.Cells[row, 7].Text.Trim()), taskReward = ConvertTaskReward(worksheet.Cells[row, 8].Text.Trim()), guidePosition = ConvertVector3(worksheet.Cells[row, 9].Text.Trim())});
                    }
                    catch (Exception exception)
                    {
                        throw new FormatException($"第{row}行任务[{key}]：{exception.Message}", exception);
                    }
                }

                // 全表解析通过后再修改资产，错误内容不会覆盖已有任务。
                foreach (ImportedTask task in tasks)
                {
                    if (string.IsNullOrEmpty(task.nextTaskId) || taskIds.Contains(task.nextTaskId))
                        continue;
                    // 兼容课程表中的 Task2，实际资产ID仍保持 Task_2。
                    string normalizedId = task.nextTaskId.StartsWith("Task", StringComparison.Ordinal) ? "Task_" + task.nextTaskId.Substring(4) : task.nextTaskId;
                    if (!taskIds.Contains(normalizedId))
                        throw new FormatException($"第{task.row}行任务[{task.key}] F列下一任务不存在：{task.nextTaskId}");
                    task.nextTaskId = normalizedId;
                }

                var tasksById = new Dictionary<string, ImportedTask>();
                foreach (ImportedTask task in tasks)
                {
                    if (task.taskInfo == null)
                        throw new FormatException($"第{task.row}行任务[{task.key}] G列任务目标不能为空。");
                    if ((task.taskInfo is CollectionTaskInfo || task.taskInfo is StruckDownTaskInfo) && task.taskInfo.GetCount() <= 0)
                        throw new FormatException($"第{task.row}行任务[{task.key}] G列任务数量必须大于0。");
                    if (task.taskReward is CoinTaskReward reward && reward.count < 0)
                        throw new FormatException($"第{task.row}行任务[{task.key}] H列金币奖励不能为负数。");
                    tasksById.Add(task.key, task);
                }

                foreach (ImportedTask task in tasks)
                {
                    var visited = new HashSet<string>();
                    string id = task.key;
                    while (!string.IsNullOrEmpty(id))
                    {
                        if (!visited.Add(id))
                            throw new FormatException($"第{task.row}行任务[{task.key}] F列后续任务存在循环：{id}");
                        id = tasksById[id].nextTaskId;
                    }
                }

                Directory.CreateDirectory(soDirPath);
                foreach (ImportedTask task in tasks)
                {
                    string configPath = $"{soDirPath}/{task.key}.asset";
                    TaskConfig taskConfig = AssetDatabase.LoadAssetAtPath<TaskConfig>(configPath);
                    bool create = taskConfig == null;
                    if (create)
                        taskConfig = ScriptableObject.CreateInstance<TaskConfig>();
                    taskConfig.nameDic = new Dictionary<LanguageType, string>{{LanguageType.SimplifiedChinese, task.chineseName}, {LanguageType.English, task.englishName}};
                    taskConfig.descriptionDic = new Dictionary<LanguageType, string>{{LanguageType.SimplifiedChinese, task.chineseDescription}, {LanguageType.English, task.englishDescription}};
                    taskConfig.nextTastId = task.nextTaskId;
                    taskConfig.taskInfo = task.taskInfo;
                    taskConfig.taskReward = task.taskReward;
                    taskConfig.guildPosition = task.guidePosition;
                    if (create)
                        AssetDatabase.CreateAsset(taskConfig, configPath);
                    else
                    {
                        EditorUtility.SetDirty(taskConfig);
                        AssetDatabase.SaveAssetIfDirty(taskConfig);
                    }
                }

                UnityEngine.Object serverConfig =
                    AssetDatabase.LoadMainAssetAtPath("Assets/Config/ServerConfig.asset");

                if (serverConfig != null)
                {
                    MethodInfo method = serverConfig.GetType().GetMethod(
                        "SetTaskConfigDic", BindingFlags.Public | BindingFlags.Instance);

                    if (method == null)
                        throw new MissingMethodException("ServerConfig 缺少 SetTaskConfigDic");

                    method.Invoke(serverConfig, null);
                }
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"任务导入失败：{exception.Message}");
        }
    }

    #endregion

    #region 导入中间数据

    private class ImportedTask
    {
        public int row;
        public string key;
        public string chineseName;
        public string englishName;
        public string chineseDescription;
        public string englishDescription;
        public string nextTaskId;
        public TaskInfoBase taskInfo;
        public TaskRewardBase taskReward;
        public Vector3 guidePosition;
    }

    #endregion

    #region 单元格转换与类型发现

    private static TaskInfoBase ConvertTaskInfo(string cellString)
    {
        if (string.IsNullOrEmpty(cellString))
            return null;
        string[] taskString = cellString.Split(new[]{':'}, 2);
        if (taskString.Length != 2)
            throw new FormatException($"G列任务信息格式应为 类型:参数，实际为[{cellString}]");
        string typeString = taskString[0].Trim();
        string valueString = taskString[1].Trim();
        // 先匹配真实类型名，再兼容课程旧表中的别名，避免重构后无法重新导入。
        string typeName = typeString + "TaskInfo";
        if (!allTaskInfoTypeDic.ContainsKey(typeName))
        {
            if (typeString == "StructDown")
                typeName = "StruckDownTaskInfo";
            else if (typeString == "StruckDown")
                typeName = "StructDownTaskInfo";
            else if (typeString == "CollectItem")
                typeName = "CollectionTaskInfo";
        }

        if (allTaskInfoTypeDic.TryGetValue(typeName, out Type type))
        {
            TaskInfoBase taskInfo = (TaskInfoBase)Activator.CreateInstance(type);
            try
            {
                taskInfo.ConvertFromString(valueString);
            }
            catch (Exception exception)
            {
                throw new FormatException($"G列任务参数不正确[{cellString}]：{exception.Message}", exception);
            }

            return taskInfo;
        }
        else
        {
            throw new FormatException($"G列任务类型不存在：{typeName}，原始内容[{cellString}]");
        }
    }

    private static TaskRewardBase ConvertTaskReward(string cellString)
    {
        if (string.IsNullOrEmpty(cellString))
            return null;
        string[] rewardString = cellString.Split(new[]{':'}, 2);
        if (rewardString.Length != 2)
            throw new FormatException($"H列奖励信息格式应为 类型:参数，实际为[{cellString}]");
        string typeString = rewardString[0].Trim();
        string valueString = rewardString[1].Trim();
        if (allTastRewardTypeDic.TryGetValue($"{typeString}TaskReward", out Type type))
        {
            TaskRewardBase tastRewrad = (TaskRewardBase)Activator.CreateInstance(type);
            try
            {
                tastRewrad.ConvertFromString(valueString);
            }
            catch (Exception exception)
            {
                throw new FormatException($"H列奖励参数不正确[{cellString}]：{exception.Message}", exception);
            }

            return tastRewrad;
        }
        else
        {
            throw new FormatException($"H列奖励类型不存在：{typeString}TaskReward，原始内容[{cellString}]");
        }
    }

    private static Vector3 ConvertVector3(string cellString)
    {
        if (string.IsNullOrEmpty(cellString))
            return Vector3.zero;
        string[] valueString = cellString.Split(',');
        if (valueString.Length != 3)
        {
            throw new FormatException($"I列指引坐标应有3个数，实际为[{cellString}]");
        }

        float x;
        float y;
        float z;
        if (!float.TryParse(valueString[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) || !float.TryParse(valueString[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y) || !float.TryParse(valueString[2], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
            throw new FormatException($"I列指引坐标不是有效数字：[{cellString}]");
        return new Vector3(x, y, z);
    }

    private static Dictionary<string, Type> FindTypes(Type baseType)
    {
        Dictionary<string, Type> dic = new Dictionary<string, Type>();
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        foreach (Assembly assembly in assemblies)
        {
            Type[] types = assembly.GetTypes().Where(t => baseType.IsAssignableFrom(t) && !t.IsAbstract).ToArray();
            foreach (Type t in types)
            {
                dic.Add(t.Name, t);
            }
        }

        return dic;
    }

    #endregion

}
