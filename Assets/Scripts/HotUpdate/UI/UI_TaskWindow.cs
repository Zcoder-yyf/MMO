using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 任务列表视图：全量快照重建条目，增量按任务索引更新、追加或删除。
/// </summary>
public class UI_TaskWindow : UI_WindowBase
{
    [SerializeField]
    private GameObject itemPrefab;
    [SerializeField]
    private Transform itemRoot;
    private List<UI_TaskWindowItem> itemList = new List<UI_TaskWindowItem>();
    // 快照替换可能多次到达；先清理旧行，避免重复展示并确保UI索引从零重新对齐。
    public void Show(TaskDatas taskDatas)
    {
        foreach (UI_TaskWindowItem item in itemList)
        {
            if (item != null)
                DestroyImmediate(item.gameObject);
        }

        itemList.Clear();
        if (taskDatas == null || taskDatas.tasks == null)
            return;
        for (int i = 0; i < taskDatas.tasks.Count; i++)
        {
            AddTask(taskDatas.tasks[i]);
        }
    }

    public void UpdateTask(int taskIndex, TaskData taskData)
    {
        if (taskIndex < 0 || taskIndex >= itemList.Count)
            return;
        UI_TaskWindowItem item = itemList[taskIndex];
        TaskConfig taskConfig = LoadTaskConfig(taskData);
        if (item == null)
        {
            item = CreateItem();
            itemList[taskIndex] = item;
            if (item == null)
                return;
            item.Init(taskConfig, taskData);
        }
        else
        {
            item.Set(taskConfig, taskData);
        }

        item.transform.SetSiblingIndex(taskIndex);
    }

    public void RemoveTask(int taskIndex)
    {
        if (taskIndex < 0 || taskIndex >= itemList.Count)
            return;
        UI_TaskWindowItem item = itemList[taskIndex];
        if (item != null)
            DestroyImmediate(item.gameObject);
        itemList.RemoveAt(taskIndex);
    }

    private UI_TaskWindowItem CreateItem()
    {
        if (itemPrefab == null || itemRoot == null)
        {
            Debug.LogError("任务窗口缺少条目预制体或列表节点。", this);
            return null;
        }

        GameObject instance = Instantiate(itemPrefab, itemRoot);
        UI_TaskWindowItem item = instance.GetComponent<UI_TaskWindowItem>();
        if (item == null)
        {
            Debug.LogError("任务条目预制体缺少UI_TaskWindowItem组件。", this);
            DestroyImmediate(instance);
        }

        return item;
    }

    public void AddTask(TaskData taskData)
    {
        UI_TaskWindowItem item = CreateItem();
        if (item != null)
        {
            item.Init(LoadTaskConfig(taskData), taskData);
            item.transform.SetSiblingIndex(itemList.Count);
        }

        // 即使条目资源不可用，也保留列表位置，使后续任务索引不会整体偏移。
        itemList.Add(item);
    }

    private static TaskConfig LoadTaskConfig(TaskData taskData)
    {
        if (taskData == null || string.IsNullOrEmpty(taskData.taskConfigId))
            return null;
        return ResSystem.LoadAsset<TaskConfig>(taskData.taskConfigId);
    }
}
