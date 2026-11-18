using JKFrame;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 按任务索引维护箭头，优先指向已加载的 NPC 或存活怪物，未加载时使用配置坐标。
/// </summary>
[DefaultExecutionOrder(1000)]
public class UI_TaskGuiderWindow : UI_WindowBase
{
    [SerializeField]
    private GameObject itemTemplate;
    private List<UI_TaskGuiderWindowItem> itemList = new List<UI_TaskGuiderWindowItem>();
    private readonly List<TaskConfig> itemConfigs = new List<TaskConfig>();
    private TaskNpcAnchor[] npcs = new TaskNpcAnchor[0];
    private MonsterController[] monsters = new MonsterController[0];
    private float nextTargetRefresh;
    public override void Init()
    {
        if (itemTemplate != null)
            itemTemplate.SetActive(false);
    }

    // 玩家移动或相机转向都会影响指引，因此每帧按当前相机投影更新有效条目。
    private void LateUpdate()
    {
        PlayerManager playerManager = PlayerManager.Instance;
        if (playerManager == null || playerManager.localPlayer == null || Camera.main == null)
            return;
        Vector3 playerPosition = playerManager.localPlayer.transform.position;
        Camera mainCamera = Camera.main;
        if (Time.unscaledTime >= nextTargetRefresh)
        {
            npcs = FindObjectsOfType<TaskNpcAnchor>();
            monsters = FindObjectsOfType<MonsterController>();
            nextTargetRefresh = Time.unscaledTime + 0.25f;
        }
        for (int i = 0; i < itemList.Count; i++)
        {
            if (itemList[i] != null)
            {
                TaskConfig config = itemConfigs[i];
                if (config != null)
                    itemList[i].SetTargetPosition(ResolveTarget(config, playerPosition));
                itemList[i].UpdatePosition(playerPosition, mainCamera);
            }
        }
    }

    private Vector3 ResolveTarget(TaskConfig config, Vector3 playerPosition)
    {
        if (config.taskInfo is DialogTaskInfo dialog)
        {
            foreach (TaskNpcAnchor npc in npcs)
                if (npc != null && npc.isActiveAndEnabled && npc.NpcId == dialog.npcID)
                    return npc.transform.position;
        }
        else if (config.taskInfo is StruckDownTaskInfo struck && !string.IsNullOrEmpty(struck.targetMonsterKeyword))
        {
            MonsterController nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (MonsterController monster in monsters)
            {
                if (monster == null || !monster.isActiveAndEnabled || !monster.IsSpawned ||
                    monster.currentHp.Value <= 0 || monster.monsterConfig == null ||
                    !monster.monsterConfig.name.Contains(struck.targetMonsterKeyword))
                    continue;
                float distance = (monster.transform.position - playerPosition).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearest = monster;
                    nearestDistance = distance;
                }
            }
            if (nearest != null)
                return nearest.transform.position;
        }
        return config.guildPosition;
    }

    #region 任务快照与指引索引同步

    public void Show(TaskDatas taskDatas)
    {
        foreach (UI_TaskGuiderWindowItem item in itemList)
            DestroyItem(item);
        itemList.Clear();
        itemConfigs.Clear();
        nextTargetRefresh = 0;
        if (taskDatas == null || taskDatas.tasks == null)
            return;
        foreach (TaskData taskData in taskDatas.tasks)
        {
            TaskConfig config = taskData == null || string.IsNullOrEmpty(taskData.taskConfigId) ? null : ResSystem.LoadAsset<TaskConfig>(taskData.taskConfigId);
            AddTask(config);
        }
    }

    public void AddItem(Vector3 targetPos)
    {
        AppendItem(null, targetPos);
    }

    public void AddTask(TaskConfig config)
    {
        AppendItem(config, config == null ? Vector3.zero : config.guildPosition);
        nextTargetRefresh = 0;
    }

    private void AppendItem(TaskConfig config, Vector3 targetPos)
    {
        // 没有指引位置也占一个列表索引，删除或更新任务时才不会误操作相邻箭头。
        UI_TaskGuiderWindowItem item = targetPos == Vector3.zero ? null : CreateItem();
        if (item != null)
            item.Init(targetPos, itemList.Count);
        itemList.Add(item);
        itemConfigs.Add(config);
    }

    public void RemoveItem(int index)
    {
        if (index < 0 || index >= itemList.Count)
            return;
        UI_TaskGuiderWindowItem item = itemList[index];
        itemList.RemoveAt(index);
        itemConfigs.RemoveAt(index);
        DestroyItem(item);
        UpdateAllItemIndex(index);
    }

    private void UpdateAllItemIndex(int startIndex)
    {
        for (int i = startIndex; i < itemList.Count; i++)
        {
            if (itemList[i] == null)
                continue;
            itemList[i].UpdateIndex(i);
            itemList[i].transform.SetAsLastSibling();
        }
    }

    public void UpdateItem(Vector3 targetPos, int index)
    {
        if (index < 0 || index >= itemList.Count)
            return;
        itemConfigs[index] = null;
        ApplyItemPosition(targetPos, index);
    }

    public void UpdateTask(TaskConfig config, int index)
    {
        if (index < 0 || index >= itemList.Count)
            return;
        itemConfigs[index] = config;
        ApplyItemPosition(config == null ? Vector3.zero : config.guildPosition, index);
        nextTargetRefresh = 0;
    }

    private void ApplyItemPosition(Vector3 targetPos, int index)
    {
        if (targetPos == Vector3.zero)
        {
            DestroyItem(itemList[index]);
            itemList[index] = null;
            return;
        }

        if (itemList[index] == null)
            itemList[index] = CreateItem();
        if (itemList[index] == null)
            return;
        itemList[index].Init(targetPos, index);
        UpdateAllItemIndex(0);
    }

    #endregion

    private UI_TaskGuiderWindowItem CreateItem()
    {
        if (itemTemplate == null)
        {
            Debug.LogError("任务指引窗口缺少条目模板。", this);
            return null;
        }

        GameObject instance = Instantiate(itemTemplate, transform);
        UI_TaskGuiderWindowItem item = instance.GetComponent<UI_TaskGuiderWindowItem>();
        if (item == null)
        {
            Debug.LogError("任务指引模板缺少UI_TaskGuiderWindowItem组件。", this);
            Destroy(instance);
            return null;
        }

        item.gameObject.SetActive(true);
        return item;
    }

    private static void DestroyItem(UI_TaskGuiderWindowItem item)
    {
        if (item == null)
            return;
        item.gameObject.SetActive(false);
        Destroy(item.gameObject);
    }
}
