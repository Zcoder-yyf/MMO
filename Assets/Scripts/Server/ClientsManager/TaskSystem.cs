using System;
using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 任务业务分部：校验提交上下文，推进任务，并将成本、奖励和后续任务作为一次存档变更处理。
/// </summary>
public partial class ClientsManager : SingletonMono<ClientsManager>
{
    #region 请求入口与提交上下文校验

    public void InitTaskSystem()
    {
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_GetTaskDatas, OnClientTaskDatas);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_CompleteTaskDialogTask, OnClientCompleteTask);
    }

    private bool TryGetTaskClient(ulong clientId, out Client client)
    {
        client = null;
        if (clientIdDic == null || !clientIdDic.TryGetValue(clientId, out client) || client.playerData == null || client.clientState != ClientState.Gaming)
            return false;
        if (client.playerData.taskDatas == null)
            client.playerData.taskDatas = new TaskDatas();
        if (client.playerData.taskDatas.tasks == null)
            client.playerData.taskDatas.tasks = new List<TaskData>();
        if (client.playerData.bagData == null)
            client.playerData.bagData = new BagData();
        return true;
    }

    private void OnClientTaskDatas(ulong clientId, INetworkSerializable serializable)
    {
        if (!TryGetTaskClient(clientId, out Client client) || !(serializable is C_S_GetTaskDatas message))
            return;
        SendTaskSnapshot(client, message.dataVersion < 0 || message.dataVersion != client.playerData.taskDatas.dataVersion);
    }

    private void SendTaskSnapshot(Client client, bool haveData = true)
    {
        NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_GetTaskDatas, new S_C_GetTaskDatas{haveData = haveData, taskDatas = haveData ? client.playerData.taskDatas : null}, client.clientId);
    }

    private void OnClientCompleteTask(ulong clientId, INetworkSerializable serializable)
    {
        if (!TryGetTaskClient(clientId, out Client client) || !(serializable is C_S_CompleteTaskDialogTask message))
            return;
        TaskDatas tasks = client.playerData.taskDatas;
        // 同时校验版本和任务ID，防止旧请求把移入原索引的另一任务误当成已完成。
        if (message.dataVersion != tasks.dataVersion || message.taskIndex < 0 || message.taskIndex >= tasks.tasks.Count)
        {
            SendTaskSnapshot(client);
            return;
        }

        TaskData data = tasks.tasks[message.taskIndex];
        if (data == null || data.taskConfigId != message.taskConfigId || !TryGetTaskConfig(data.taskConfigId, out TaskConfig config) || !(config.taskInfo is DialogTaskInfo dialog) || string.IsNullOrEmpty(message.npcId) || dialog.npcID != message.npcId || !IsPlayerAtTaskNpc(client, message.npcId))
        {
            SendTaskSnapshot(client);
            return;
        }

        RunTaskChange(client, change => CompleteTask(change, client, message.taskIndex));
    }

    private bool IsPlayerAtTaskNpc(Client client, string npcId)
    {
        if (client.playerController == null || !client.playerController.Living)
            return false;
        foreach (TaskNpcAnchor npc in UnityEngine.Object.FindObjectsOfType<TaskNpcAnchor>())
        {
            if (npc.NpcId == npcId && npc.IsInRange(client.playerController.transform.position))
                return true;
        }

        return false;
    }

    #endregion

    #region 配置读取与任务链合法性

    private bool TryGetTaskConfig(string id, out TaskConfig config)
    {
        config = null;
        var configs = ServerGlobal.Instance.ServerConfig.taskConfigDic;
        return !string.IsNullOrEmpty(id) && configs != null && configs.TryGetValue(id, out config) && config != null && config.taskInfo != null;
    }

    private TaskConfig RequireTaskConfig(string id)
    {
        if (!TryGetTaskConfig(id, out TaskConfig config))
            throw new InvalidOperationException("任务配置不存在或目标为空：" + id);
        return config;
    }

    private void ValidateTaskChain(string id)
    {
        var visited = new HashSet<string>();
        while (!string.IsNullOrEmpty(id))
        {
            if (!visited.Add(id))
                throw new InvalidOperationException("任务链存在循环：" + id);
            TaskConfig config = RequireTaskConfig(id);
            if (config.taskInfo is CollectionTaskInfo collection && collection.count <= 0)
                throw new InvalidOperationException("收集任务数量必须大于0：" + id);
            if (config.taskInfo is StruckDownTaskInfo struck && struck.count <= 0)
                throw new InvalidOperationException("击杀任务数量必须大于0：" + id);
            if (config.taskReward is CoinTaskReward coins && coins.count < 0)
                throw new InvalidOperationException("任务奖励不能为负数：" + id);
            id = config.nextTastId;
        }
    }

    #endregion

    #region 一次任务变更的快照、保存与通知

    private sealed class TaskChange
    {
        public readonly List<Action> notifications = new List<Action>();
        public readonly HashSet<string> completed = new HashSet<string>();
    }

    private void QueueTaskMessage<T>(TaskChange change, Client client, MessageType type, T message)
        where T : INetworkSerializable
    {
        change.notifications.Add(() => NetMessageManager.Instance.SendMessageToClient(type, message, client.clientId));
    }

    // 消耗、奖励与后续任务先写入同一玩家文档，保存成功后才发送已排队的增量通知。
    private bool RunTaskChange(Client client, Action<TaskChange> action, bool saveUnchanged = false)
    {
        // 保存前保留独立副本；异常时同时恢复任务和背包，并丢弃本次增量通知。
        TaskDatas oldTasks = CopyTaskDatas(client.playerData.taskDatas);
        BagData oldBag = CopyTaskBag(client.playerData.bagData);
        CharacterData character = client.playerData.characterData;
        CharacterData oldCharacter = character == null ? null : new CharacterData{position = character.position, rotation_Y = character.rotation_Y, hp = character.hp, usedWeaponName = character.usedWeaponName};
        float? oldHp = client.playerController == null ? (float? )null : client.playerController.mainController.currentHp.Value;
        var change = new TaskChange();
        try
        {
            action(change);
            bool changed = oldTasks.dataVersion != client.playerData.taskDatas.dataVersion || oldBag.dataVersion != client.playerData.bagData.dataVersion;
            if (!changed && !saveUnchanged)
                return true;
            if (!SaveClientData(client))
                throw new InvalidOperationException("玩家数据未能保存，任务变更已回退。");
        }
        catch (Exception exception)
        {
            client.playerData.taskDatas = oldTasks;
            client.playerData.bagData = oldBag;
            client.playerData.characterData = oldCharacter;
            if (oldHp.HasValue && client.playerController != null)
                client.playerController.mainController.currentHp.Value = oldHp.Value;
            Debug.LogError("任务处理失败：" + exception.Message);
            NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_GetBagData, new S_C_GetBagData{haveBagData = true, bagData = oldBag}, client.clientId);
            SendTaskSnapshot(client);
            return false;
        }

        foreach (Action notify in change.notifications)
        {
            try { notify(); }
            catch (Exception exception)
            {
                // 存档已经提交，通知异常不能让同一击杀再次发奖；客户端靠版本校验补全快照。
                Debug.LogError("任务通知失败：" + exception.Message);
            }
        }
        return true;
    }

    private static TaskData CopyTask(TaskData task)
    {
        return task == null ? null : new TaskData{taskConfigId = task.taskConfigId, taskProgress = task.taskProgress};
    }

    private static TaskDatas CopyTaskDatas(TaskDatas source)
    {
        var result = new TaskDatas{dataVersion = source.dataVersion};
        foreach (TaskData task in source.tasks)
            result.tasks.Add(CopyTask(task));
        return result;
    }

    private static BagData CopyTaskBag(BagData source)
    {
        var result = new BagData{dataVersion = source.dataVersion, coinCount = source.coinCount, usedWeaponIndex = source.usedWeaponIndex, shortcutBarIndes = source.shortcutBarIndes == null ? null : (int[])source.shortcutBarIndes.Clone()};
        result.itemList.Clear();
        foreach (ItemDataBase item in source.itemList)
            result.itemList.Add(item == null ? null : item.Copy());
        return result;
    }

    #endregion

    #region 任务完成、奖励与后续任务

    private void CompleteTask(TaskChange change, Client client, int taskIndex)
    {
        TaskDatas tasks = client.playerData.taskDatas;
        TaskData data = tasks.tasks[taskIndex];
        TaskConfig config = RequireTaskConfig(data.taskConfigId);
        ValidateTaskChain(data.taskConfigId);
        if (!change.completed.Add(data.taskConfigId))
            throw new InvalidOperationException("同一次任务链重复完成：" + data.taskConfigId);
        int coins = config.taskReward is CoinTaskReward reward ? reward.count : 0;
        BagData bag = client.playerData.bagData;
        if (coins > 0)
        {
            bag.coinCount = checked(bag.coinCount + coins);
            bag.AddDataVersion();
        }

        tasks.tasks.RemoveAt(taskIndex);
        tasks.AddDataVersion();
        QueueTaskMessage(change, client, MessageType.S_C_CompleteTask, new S_C_CompleteTask{taskIndex = taskIndex, taskConfigId = data.taskConfigId, dataVersion = tasks.dataVersion, coinReward = coins});
        if (coins > 0)
            QueueTaskMessage(change, client, MessageType.S_C_UpdateCoinCount, new S_C_UpdateCoinCount{coinCount = bag.coinCount, bagDataVersion = bag.dataVersion});
        AddNextTask(change, client, config.nextTastId);
    }

    private void AddNextTask(TaskChange change, Client client, string id)
    {
        if (string.IsNullOrEmpty(id))
            return;
        TaskDatas tasks = client.playerData.taskDatas;
        foreach (TaskData existing in tasks.tasks)
            if (existing != null && existing.taskConfigId == id)
                return;
        TaskConfig config = RequireTaskConfig(id);
        var task = new TaskData{taskConfigId = id};
        // 新接收集任务从当前总库存计算初始进度，也允许已经备齐材料时立即结算。
        if (config.taskInfo is CollectionTaskInfo collection)
            task.taskProgress = Mathf.Min(CountTaskItems(client.playerData.bagData, collection.targetItemId), collection.count);
        tasks.tasks.Add(task);
        tasks.AddDataVersion();
        QueueTaskMessage(change, client, MessageType.S_C_AddTask, new S_C_AddTask{dataVersion = tasks.dataVersion, taskData = CopyTask(task)});
        if (config.taskInfo is CollectionTaskInfo collect)
            CheckCollectionTask(change, client, tasks.tasks.Count - 1, collect);
    }

    #endregion

    #region 收集物品统计与跨槽扣除

    private static int CountTaskItems(BagData bag, string itemId)
    {
        return (int)Math.Min(int.MaxValue, bag.GetItemCount(itemId));
    }

    private void CheckCollectionTask(TaskChange change, Client client, int taskIndex, CollectionTaskInfo collection)
    {
        if (collection.count <= 0)
            throw new InvalidOperationException("收集数量必须大于0。");
        BagData bag = client.playerData.bagData;
        TaskDatas tasks = client.playerData.taskDatas;
        TaskData task = tasks.tasks[taskIndex];
        int total = CountTaskItems(bag, collection.targetItemId);
        if (total >= collection.count)
        {
            ValidateTaskChain(task.taskConfigId);
            // 先确认跨槽总量足够，再按槽位顺序扣除，避免只扣到一部分就提前发奖。
            int remaining = collection.count;
            int[] oldShortcuts = (int[])bag.shortcutBarIndes.Clone();
            int oldEquippedIndex = bag.usedWeaponIndex;
            for (int slot = 0; slot < bag.itemList.Count && remaining > 0; slot++)
            {
                ItemDataBase item = bag.itemList[slot];
                if (item == null || item.id != collection.targetItemId) continue;
                if (item is StackableItemDataBase stack)
                {
                    if (stack.count <= 0) continue;
                    int consumed = Mathf.Min(stack.count, remaining);
                    stack.count -= consumed;
                    remaining -= consumed;
                    if (stack.count == 0) bag.RemoveItem(slot);
                }
                else
                {
                    bag.RemoveItem(slot);
                    remaining--;
                }
                bag.AddDataVersion();
                ItemDataBase updated = bag.itemList[slot];
                QueueTaskMessage(change, client, MessageType.S_C_BagUpdateItem, new S_C_BagUpdateItem{itemIndex = slot, bagDataVersion = bag.dataVersion, newItemData = updated == null ? null : updated.Copy(), itemType = GlobalUtility.GetItemType(updated), usedWeapon = false});
            }

            if (remaining != 0) throw new InvalidOperationException("收集物品未完整扣除，已取消本次结算。");
            QueueInventoryShortcutChanges(change, client, oldShortcuts);
            if (bag.usedWeaponIndex != oldEquippedIndex) QueueInventoryWeapon(change, client);
            CompleteTask(change, client, taskIndex);
        }
        else if (task.taskProgress != total)
        {
            task.taskProgress = total;
            tasks.AddDataVersion();
            QueueTaskMessage(change, client, MessageType.S_C_UpdateTask, new S_C_UpdateTask{taskIndex = taskIndex, taskData = CopyTask(task), dataVersion = tasks.dataVersion});
        }
    }

    #endregion

    #region 背包和击杀事件入口

    private void CheckAllCollectItemTask(Client client)
    {
        if (client == null || client.playerData == null)
            return;
        if (client.playerData.taskDatas == null)
            client.playerData.taskDatas = new TaskDatas();
        if (client.playerData.taskDatas.tasks == null)
            client.playerData.taskDatas.tasks = new List<TaskData>();
        if (client.playerData.bagData == null)
            client.playerData.bagData = new BagData();
        RunTaskChange(client, change => CheckAllCollectItemTask(change, client), true);
    }

    // 物品和任务共用外层存档事务，避免合成/买卖途中另开快照或提前通知。
    private void CheckAllCollectItemTask(TaskChange change, Client client)
    {
        // 先固定待检查的任务身份，完成时删除或追加任务不会扰乱这轮遍历。
        var ids = new List<string>();
        foreach (TaskData task in client.playerData.taskDatas.tasks)
            if (task != null)
                ids.Add(task.taskConfigId);
        foreach (string id in ids)
        {
            int index = client.playerData.taskDatas.tasks.FindIndex(t => t != null && t.taskConfigId == id);
            if (index >= 0 && RequireTaskConfig(id).taskInfo is CollectionTaskInfo collection)
                CheckCollectionTask(change, client, index, collection);
        }
    }

    public void CheckAndAddStruckDownTaskProgress(ulong clientId, string monsterId)
    {
        if (!TryGetTaskClient(clientId, out Client client) || string.IsNullOrEmpty(monsterId))
            return;
        // 在死亡发生时固定任务身份。存档重试期间新接的任务不能追认之前的击杀。
        var taskIds = new HashSet<string>();
        foreach (TaskData task in client.playerData.taskDatas.tasks)
            if (task != null && TryGetTaskConfig(task.taskConfigId, out TaskConfig config) &&
                config.taskInfo is StruckDownTaskInfo struck && !string.IsNullOrEmpty(struck.targetMonsterKeyword) &&
                monsterId.Contains(struck.targetMonsterKeyword))
                taskIds.Add(task.taskConfigId);
        if (taskIds.Count == 0)
            return;

        string account = client.playerData.name;
        if (string.IsNullOrEmpty(account))
            return;
        if (!pendingKills.TryGetValue(account, out PendingKillQueue queue))
        {
            queue = new PendingKillQueue();
            pendingKills.Add(account, queue);
        }
        queue.events.Enqueue(taskIds);
        if (Time.unscaledTime >= queue.nextRetry)
            FlushPendingKills(account, queue, client);
    }

    private sealed class PendingKillQueue
    {
        public readonly Queue<HashSet<string>> events = new Queue<HashSet<string>>();
        public float nextRetry;
    }

    // 只保留尚未成功落盘的死亡事件；按账号保存，断线重连不会转交给被对象池复用的连接。
    private readonly Dictionary<string, PendingKillQueue> pendingKills = new Dictionary<string, PendingKillQueue>();
    private float nextKillRetry;

    private void Update()
    {
        if (pendingKills.Count == 0 || Time.unscaledTime < nextKillRetry || accountDic == null)
            return;
        nextKillRetry = Time.unscaledTime + 1f;
        // Flush 会删除成功队列，遍历独立键快照以免改变字典枚举器。
        foreach (string account in new List<string>(pendingKills.Keys))
            if (pendingKills.TryGetValue(account, out PendingKillQueue queue) && Time.unscaledTime >= queue.nextRetry &&
                accountDic.TryGetValue(account, out ulong clientId) && TryGetTaskClient(clientId, out Client client))
                FlushPendingKills(account, queue, client);
    }

    private void FlushPendingKills(string account, PendingKillQueue queue, Client client)
    {
        while (queue.events.Count > 0)
        {
            HashSet<string> taskIds = queue.events.Peek();
            if (!RunTaskChange(client, change => ApplyStruckDownProgress(change, client, taskIds)))
            {
                queue.nextRetry = Time.unscaledTime + 1f;
                return;
            }
            queue.events.Dequeue();
        }
        pendingKills.Remove(account);
    }

    private void ApplyStruckDownProgress(TaskChange change, Client client, HashSet<string> taskIds)
    {
        // 固定已有任务集合，完成/追加任务不会使同一次死亡被后续任务重复消费。
        foreach (string id in taskIds)
        {
            TaskDatas tasks = client.playerData.taskDatas;
            int index = tasks.tasks.FindIndex(task => task != null && task.taskConfigId == id);
            if (index < 0 || !(RequireTaskConfig(id).taskInfo is StruckDownTaskInfo struck))
                continue;
            if (struck.count <= 0)
                throw new InvalidOperationException("击杀数量必须大于0。");
            TaskData data = tasks.tasks[index];
            data.taskProgress = Math.Min(checked(data.taskProgress + 1), struck.count);
            if (data.taskProgress >= struck.count)
                CompleteTask(change, client, index);
            else
            {
                tasks.AddDataVersion();
                QueueTaskMessage(change, client, MessageType.S_C_UpdateTask, new S_C_UpdateTask{taskIndex = index, taskData = CopyTask(data), dataVersion = tasks.dataVersion});
            }
        }
    }

    #endregion

}
