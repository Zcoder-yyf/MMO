using JKFrame;
using Cinemachine;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 客户端玩家与数据协调器：连接拥有者出生、输入权限、背包回包、NPC交易和任务UI。
/// </summary>
public class PlayerManager : SingletonMono<PlayerManager>
{
    [SerializeField]
    private CinemachineFreeLook cinemachine;
    public PlayerClientController localPlayer { get; private set; }

    //玩家是否可以控制角色 以后可能收到多个方面的影响 目前只和鼠标显示关联
    public bool playerControlEnable { get; private set; }

    public int UsedWeaponIndex => bagData == null ? -1 : bagData.usedWeaponIndex;
    private bool requestOpenBagWindow = false;
    private bool taskDataRequestPending;
    private bool bagDataRequestPending;
    public BagData bagData { get; private set; }

    public TaskDatas taskDatas { get; private set; }

    public string PlayerName => localPlayer == null ? string.Empty : localPlayer.mainController.playerName.Value.ToString();

    #region 场景初始化与事件生命周期

    public void Init()
    {
        taskDataRequestPending = false;
        bagDataRequestPending = false;
        taskDatas = null;
        bagData = null;
        localPlayer = null;
        PlayerController.SetGetWeaponFunc(GetWeapon);
        EventSystem.AddTypeEventListener<SpawnPlayerEvent>(OnSpawnPlayerEvent);
        EventSystem.AddTypeEventListener<MouseActiveStateChangedEvent>(OnMouseActiveStateChangedEvent);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_GetBagData, OnS_C_GetBagData);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_BagUpdateItem, OnS_C_UpdateItem);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_ShortcutBarUpdateItem, OnS_C_ShortcutBarUpdateItem);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_UpdateCoinCount, OnS_C_UpdateCoinCount);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_GetTaskDatas, OnS_C_GetTaskDatas);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_CompleteTask, OnS_C_CompleteTask);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_AddTask, OnS_C_AddTask);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_UpdateTask, OnS_C_UpdateTask);
        ClientGlobal.Instance.ActiveMouse = false;
        OnMouseActiveStateChangedEvent(new MouseActiveStateChangedEvent{activeState = ClientGlobal.Instance.ActiveMouse});
    }

    // 场景退出时撤销与Init对应的事件和消息回调，防止重进游戏后旧实例继续收包。
    private void OnDestroy()
    {
        EventSystem.RemoveTypeEventListener<SpawnPlayerEvent>(OnSpawnPlayerEvent);
        EventSystem.RemoveTypeEventListener<MouseActiveStateChangedEvent>(OnMouseActiveStateChangedEvent);
        if (NetMessageManager.Instance != null)
            NetMessageManager.Instance.UnRegisterMessageCallbacks(this);
    }

    private void OnSpawnPlayerEvent(SpawnPlayerEvent arg)
    {
        if (arg.newPlayer.IsOwner)
        {
            InitLocalPlayer((PlayerClientController)arg.newPlayer.sideController);
        }
    }

    #endregion

    #region 本地操作与背包全量请求

    private void OnMouseActiveStateChangedEvent(MouseActiveStateChangedEvent arg)
    {
        //目前只和鼠标显示有关
        playerControlEnable = !arg.activeState;
        if (CameraController.Instance != null)
            CameraController.Instance.SetControlState(playerControlEnable);
        if (localPlayer != null)
        {
            localPlayer.GetComponent<PlayerClientController>().canControl = playerControlEnable;
        }
    }

    private void Update()
    {
        if (localPlayer == null || !localPlayer.mainController.IsSpawned)
            return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (ClientUtility.GetWindowActiveState<UI_GamePopupWindow>(out UI_GamePopupWindow gamePopupWindow))
                UISystem.Close<UI_GamePopupWindow>();
            else
                UISystem.Show<UI_GamePopupWindow>();
        }

        if (Input.GetKeyDown(KeyCode.I))
        {
            if (!ClientUtility.GetWindowActiveState(out UI_BagWindow bagWindow))
            {
                OpenBagWindow();
            }
            else
                UISystem.Close<UI_BagWindow>();
        }
    }

    private void OpenBagWindow()
    {
        requestOpenBagWindow = true;
        RequestBagData();
    }

    private void RequestBagData(bool force = false)
    {
        if (bagDataRequestPending || localPlayer == null)
            return;
        bagDataRequestPending = true;
        int version = force || bagData == null ? -1 : bagData.dataVersion;
        NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_GetBagData, new C_S_GetBagData{dataVersion = version});
    }

    private void OnS_C_GetBagData(ulong serverId, INetworkSerializable serializable)
    {
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_GetBagData message))
            return;
        bagDataRequestPending = false;
        if (message.haveBagData)
        {
            if (!ValidBagSnapshot(message.bagData))
            {
                RequestBagData(true);
                return;
            }

            if (bagData == null || message.bagData.dataVersion >= bagData.dataVersion)
                bagData = message.bagData;
        }

        if (bagData == null)
        {
            RequestBagData(true);
            return;
        }

        RefreshBagWindows();
    }

    private static bool ValidBagSnapshot(BagData data)
    {
        if (data == null || data.itemList == null || data.itemList.Count != BagData.itemCount || data.shortcutBarIndes == null || data.shortcutBarIndes.Length != GlobalUtility.itemShortcutBarCount || data.coinCount < 0)
            return false;
        if (data.usedWeaponIndex != -1 && (!data.CheckBagIndexRange(data.usedWeaponIndex) || !(data.itemList[data.usedWeaponIndex] is WeaponData)))
            return false;
        foreach (int index in data.shortcutBarIndes)
            if (index != -1 && !data.CheckBagIndexRange(index))
                return false;
        return true;
    }

    private bool CanApplyBagDelta(int version)
    {
        if (bagData == null)
        {
            RequestBagData(true);
            return false;
        }

        if (version <= bagData.dataVersion)
            return false;
        if (version != bagData.dataVersion + 1)
        {
            RequestBagData(true);
            return false;
        }

        return true;
    }

    private void RefreshBagWindows()
    {
        if (requestOpenBagWindow)
        {
            UISystem.Show<UI_BagWindow>().Show(bagData);
            requestOpenBagWindow = false;
        }
        else if (ClientUtility.GetWindowActiveState<UI_BagWindow>(out UI_BagWindow bagWindow))
            bagWindow.Show(bagData);
        UI_ShortcutBarWindow shortcut = UISystem.GetWindow<UI_ShortcutBarWindow>();
        if (shortcut == null)
            shortcut = UISystem.Show<UI_ShortcutBarWindow>();
        shortcut.Show(bagData);
        if (ClientUtility.GetWindowActiveState<UI_CraftWindow>(out UI_CraftWindow craft))
            craft.UpdateCraftArea();
    }

    #endregion

    public bool IsLoadingCompleted()
    {
        return localPlayer != null;
    }

    private void InitLocalPlayer(PlayerClientController player)
    {
        localPlayer = player;
        CameraController.Instance.Init(localPlayer.cameraLookTarget, localPlayer.cameraFollowTarget);
        localPlayer.canControl = playerControlEnable;
        // 拥有者出生说明服务端已处理EnterGame，此时才发首个任务请求。
        RequestBagData(true);
        RequestTaskDatas(true);
    }

    #region 物品增量与武器表现

    public void UseItem(int slotIndex)
    {
        C_S_BagUseItem message = new C_S_BagUseItem()
        {bagIndex = slotIndex};
        NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_BagUseItem, message);
    }

    private void OnS_C_UpdateItem(ulong serverId, INetworkSerializable serializable)
    {
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_BagUpdateItem message) || !CanApplyBagDelta(message.bagDataVersion))
            return;
        if (!bagData.CheckBagIndexRange(message.itemIndex) || GlobalUtility.GetItemType(message.newItemData) != message.itemType || (message.usedWeapon && !(message.newItemData is WeaponData)))
        {
            RequestBagData(true);
            return;
        }

        ItemDataBase itemData = message.newItemData;
        bagData.itemList[message.itemIndex] = itemData;
        if (message.usedWeapon)
            bagData.usedWeaponIndex = message.itemIndex;
        else if (message.itemIndex == bagData.usedWeaponIndex && !(itemData is WeaponData))
            bagData.usedWeaponIndex = -1;
        bagData.dataVersion = message.bagDataVersion;
        if (ClientUtility.GetWindowActiveState<UI_BagWindow>(out UI_BagWindow bagWindow))
            bagWindow.UpdateItem(message.itemIndex, itemData);
        if (ClientUtility.GetWindowActiveState<UI_ShortcutBarWindow>(out UI_ShortcutBarWindow shortcutBarWindow))
            shortcutBarWindow.UpdateItemByBagIndex(message.itemIndex, itemData);
        if (ClientUtility.GetWindowActiveState<UI_CraftWindow>(out UI_CraftWindow craftWindow))
            craftWindow.UpdateCraftArea();
    }

    // 共享玩家实体通过委托取得客户端武器实例；这里统一处理对象池和资源配置。
    private GameObject GetWeapon(string weaponName)
    {
        GameObject weaponObj = PoolSystem.GetGameObject(weaponName);
        if (weaponObj == null)
        {
            WeaponConfig weaponConfig = ResSystem.LoadAsset<WeaponConfig>(weaponName);
            if (weaponConfig == null || weaponConfig.prefab == null)
                return null;
            weaponObj = Instantiate(weaponConfig.prefab);
            weaponObj.name = weaponName;
        }

        return weaponObj;
    }

    private void OnS_C_ShortcutBarUpdateItem(ulong serverId, INetworkSerializable serializable)
    {
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_ShortcutBarUpdateItem message) || !CanApplyBagDelta(message.bagDataVersion))
            return;
        if (!bagData.CheckShortcutBarIndexRange(message.shortcutBarIndex) || (message.bagIndex != -1 && !bagData.CheckBagIndexRange(message.bagIndex)))
        {
            RequestBagData(true);
            return;
        }

        bagData.UpdateShortcutBarItem(message.shortcutBarIndex, message.bagIndex);
        bagData.dataVersion = message.bagDataVersion;
        if (ClientUtility.GetWindowActiveState<UI_ShortcutBarWindow>(out UI_ShortcutBarWindow shortcutBarWindow))
            shortcutBarWindow.SetItem(message.shortcutBarIndex, message.bagIndex, bagData);
    }

    #endregion

    #region 商店、硬币与合成入口

    public void OpenShop(string merchantConfigName)
    {
        if (!ClientUtility.GetWindowActiveState(out UI_ShopWindow shopWindow))
        {
            UISystem.Show<UI_ShopWindow>().Show(ResSystem.LoadAsset<MerchantConfig>(merchantConfigName));
            if (!requestOpenBagWindow && !ClientUtility.GetWindowActiveState(out UI_BagWindow bagWindow))
            {
                OpenBagWindow();
            }
        }
    }

    public void ShopBuyItem(ItemConfigBase targetItemConfig, int bagIndex)
    {
        if (targetItemConfig == null || bagData == null || !bagData.CheckBagIndexRange(bagIndex))
            return;
        //金币是否足够
        if (targetItemConfig.price > bagData.coinCount)
        {
            UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey(ErrorCode.CoinsInsufficient.ToString(), Color.yellow);
            return;
        }

        //背包空间检测
        ItemDataBase existItemData = bagData.TryGetItem(targetItemConfig.name, out int existBagIndex);
        ItemDataBase targetSlotItemData = bagData.itemList[bagIndex];
        bool check;
        //堆叠物品可以是空位或者是同物品
        if (targetItemConfig.GetDefaultItemData() is StackableItemDataBase)
        {
            check = targetSlotItemData == null || existItemData != null;
            if (existItemData != null)
            {
                bagIndex = existBagIndex;
            }
        }
        //武器必须在空位
        else
        {
            check = targetSlotItemData == null;
        }

        if (!check)
        {
            UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey(ErrorCode.LackOfBagSpace.ToString(), Color.yellow);
            return;
        }

        //发送网络消息
        NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_ShopBuyItem, new C_S_ShopBuyItem{itemId = targetItemConfig.name, bagIndex = bagIndex});
    }

    private void OnS_C_UpdateCoinCount(ulong serverId, INetworkSerializable serializable)
    {
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_UpdateCoinCount message) || !CanApplyBagDelta(message.bagDataVersion))
            return;
        if (message.coinCount < 0)
        {
            RequestBagData(true);
            return;
        }

        bagData.dataVersion = message.bagDataVersion;
        bagData.coinCount = message.coinCount;
        if (ClientUtility.GetWindowActiveState<UI_BagWindow>(out UI_BagWindow bagWindow))
            bagWindow.UpdateCoin(bagData.coinCount);
    }

    public void OpenCraft(string configName)
    {
        if (!ClientUtility.GetWindowActiveState(out UI_CraftWindow craftWindow))
        {
            UISystem.Show<UI_CraftWindow>().Show(ResSystem.LoadAsset<CrafterConfig>(configName));
            if (!requestOpenBagWindow && !ClientUtility.GetWindowActiveState(out UI_BagWindow bagwindow))
            {
                OpenBagWindow();
            }
        }
    }

    #endregion

    #region 任务快照、增量与对话提交

    // pending合并重复请求；force使用-1要求完整快照，恢复任务版本连续性。
    private void RequestTaskDatas(bool force = false)
    {
        if (taskDataRequestPending)
            return;
        taskDataRequestPending = true;
        int version = force || taskDatas == null ? -1 : taskDatas.dataVersion;
        NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_GetTaskDatas, new C_S_GetTaskDatas{dataVersion = version});
    }

    private void OnS_C_GetTaskDatas(ulong serverId, INetworkSerializable serializable)
    {
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_GetTaskDatas message))
            return;
        taskDataRequestPending = false;
        if (message.haveData && message.taskDatas != null && message.taskDatas.tasks != null)
        {
            if (taskDatas != null && message.taskDatas.dataVersion < taskDatas.dataVersion)
                return;
            taskDatas = message.taskDatas;
        }

        if (taskDatas == null)
        {
            RequestTaskDatas(true);
            return;
        }

        RefreshTaskWindows();
    }

    // 只接受紧接本地版本的增量；旧包直接忽略，缺包或缓存未就绪则请求全量恢复。
    private bool CanApplyTaskDelta(int version)
    {
        if (taskDatas == null || taskDatas.tasks == null)
        {
            RequestTaskDatas(true);
            return false;
        }

        if (version <= taskDatas.dataVersion)
            return false;
        if (version != taskDatas.dataVersion + 1)
        {
            RequestTaskDatas(true);
            return false;
        }

        return true;
    }

    // 全量快照同时重建任务列表和指引，两者的索引必须始终对应同一份任务顺序。
    private void RefreshTaskWindows()
    {
        if (taskDatas == null)
            return;
        UI_TaskWindow taskWindow = UISystem.GetWindow<UI_TaskWindow>();
        if (taskWindow == null)
            taskWindow = UISystem.Show<UI_TaskWindow>();
        if (taskWindow != null)
            taskWindow.Show(taskDatas);
        UI_TaskGuiderWindow guider = UISystem.GetWindow<UI_TaskGuiderWindow>();
        if (guider == null)
            guider = UISystem.Show<UI_TaskGuiderWindow>();
        if (guider != null)
            guider.Show(taskDatas);
    }

    public void CompleteDialogTask(int taskIndex)
    {
        if (taskDatas == null || taskDatas.tasks == null || taskIndex < 0 || taskIndex >= taskDatas.tasks.Count)
            return;
        TaskData task = taskDatas.tasks[taskIndex];
        if (task == null)
            return;
        TaskConfig config = ResSystem.LoadAsset<TaskConfig>(task.taskConfigId);
        if (config != null && config.taskInfo is DialogTaskInfo dialog)
            CompleteDialogTask(taskIndex, task.taskConfigId, dialog.npcID);
    }

    public void CompleteDialogTask(int taskIndex, string taskConfigId, string npcId)
    {
        if (taskDatas == null || taskDatas.tasks == null || string.IsNullOrEmpty(taskConfigId) || string.IsNullOrEmpty(npcId))
            return;
        // 对话播放期间其它任务可能改变列表索引，提交前按任务ID重新定位。
        taskIndex = taskDatas.tasks.FindIndex(task => task != null && task.taskConfigId == taskConfigId);
        if (taskIndex < 0)
            return;
        NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_CompleteTaskDialogTask, new C_S_CompleteTaskDialogTask{taskIndex = taskIndex, taskConfigId = taskConfigId, npcId = npcId, dataVersion = taskDatas.dataVersion});
    }

    private void OnS_C_CompleteTask(ulong serverId, INetworkSerializable serializable)
    {
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_CompleteTask message) || !CanApplyTaskDelta(message.dataVersion))
            return;
        if (message.taskIndex < 0 || message.taskIndex >= taskDatas.tasks.Count || taskDatas.tasks[message.taskIndex] == null || taskDatas.tasks[message.taskIndex].taskConfigId != message.taskConfigId)
        {
            RequestTaskDatas(true);
            return;
        }

        taskDatas.tasks.RemoveAt(message.taskIndex);
        taskDatas.dataVersion = message.dataVersion;
        if (UISystem.TryGetWindow(nameof(UI_TaskWindow), out UI_TaskWindow taskWindow))
            taskWindow.RemoveTask(message.taskIndex);
        if (UISystem.TryGetWindow(nameof(UI_TaskGuiderWindow), out UI_TaskGuiderWindow guider))
            guider.RemoveItem(message.taskIndex);
        // 先应用服务端任务变更，再显示提示，避免提示资源缺失阻断模型同步。
        if (message.coinReward > 0)
        {
            LocalizationStringData text = LocalizationSystem.GetContent<LocalizationStringData>("完成任务,获得硬币:", LocalizationSystem.LanguageType);
            string content = (text == null ? "完成任务,获得硬币:" : text.content) + message.coinReward;
            UISystem.Show<UI_MessagePopupWindow>().ShowMessage(content, Color.green);
        }
    }

    private void OnS_C_AddTask(ulong serverId, INetworkSerializable serializable)
    {
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_AddTask message) || !CanApplyTaskDelta(message.dataVersion))
            return;
        if (message.taskData == null || string.IsNullOrEmpty(message.taskData.taskConfigId) || taskDatas.tasks.Exists(task => task != null && task.taskConfigId == message.taskData.taskConfigId))
        {
            RequestTaskDatas(true);
            return;
        }

        taskDatas.tasks.Add(message.taskData);
        taskDatas.dataVersion = message.dataVersion;
        if (UISystem.TryGetWindow(nameof(UI_TaskWindow), out UI_TaskWindow window))
            window.AddTask(message.taskData);
        if (UISystem.TryGetWindow(nameof(UI_TaskGuiderWindow), out UI_TaskGuiderWindow guider))
        {
            TaskConfig config = ResSystem.LoadAsset<TaskConfig>(message.taskData.taskConfigId);
            guider.AddTask(config);
        }
    }

    private void OnS_C_UpdateTask(ulong serverId, INetworkSerializable serializable)
    {
        if (serverId != NetManager.ServerClientId || !(serializable is S_C_UpdateTask message) || !CanApplyTaskDelta(message.dataVersion))
            return;
        if (message.taskData == null || message.taskIndex < 0 || message.taskIndex >= taskDatas.tasks.Count || taskDatas.tasks[message.taskIndex] == null || taskDatas.tasks[message.taskIndex].taskConfigId != message.taskData.taskConfigId)
        {
            RequestTaskDatas(true);
            return;
        }

        taskDatas.tasks[message.taskIndex] = message.taskData;
        taskDatas.dataVersion = message.dataVersion;
        if (UISystem.TryGetWindow(nameof(UI_TaskWindow), out UI_TaskWindow window))
            window.UpdateTask(message.taskIndex, message.taskData);
        if (UISystem.TryGetWindow(nameof(UI_TaskGuiderWindow), out UI_TaskGuiderWindow guider))
        {
            TaskConfig config = ResSystem.LoadAsset<TaskConfig>(message.taskData.taskConfigId);
            guider.UpdateTask(config, message.taskIndex);
        }
    }

    #endregion

}
