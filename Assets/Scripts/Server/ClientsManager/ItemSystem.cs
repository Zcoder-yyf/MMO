using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Assertions.Must;

/// <summary>
/// 背包业务分部：服务端校验并原子保存物品变化，成功后再发送增量与角色表现。
/// </summary>
public partial class ClientsManager : SingletonMono<ClientsManager>
{
    #region 消息注册与背包快照

    public void InitItemSystem()
    {
        PlayerController.SetGetWeaponFunc(GetWeapon);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_GetBagData, OnClientGetBagData);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_BagUseItem, OnClientBagUseItem);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_BagSwapItem, OnClientBagSwapItem);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_ShortcutBarSetItem, OnClientSetShortcutBarItem);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_ShortcutBarSwapItem, OnClientShortcutBarSwapItem);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_ShopBuyItem, OnShopClientShopBuyItem);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_BagSellItem, OnShopClientSellItem);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_CraftItem, OnClientCraftItem);
    }

    private bool TryGetInventoryClient(ulong clientId, out Client client, bool requireGaming = true)
    {
        return clientIdDic.TryGetValue(clientId, out client) && client != null &&
               (client.clientState == ClientState.Gaming || (!requireGaming && client.clientState == ClientState.Logined)) &&
               (!requireGaming || (client.playerController != null && client.playerController.mainController != null && client.playerController.Living)) &&
               client.playerData != null && client.playerData.bagData != null &&
               client.playerData.bagData.itemList != null && client.playerData.bagData.itemList.Count == BagData.itemCount &&
               client.playerData.bagData.shortcutBarIndes != null && client.playerData.bagData.shortcutBarIndes.Length == GlobalUtility.itemShortcutBarCount;
    }

    private void OnClientGetBagData(ulong clientId, INetworkSerializable serializable)
    {
        // 加载游戏场景时可先请求背包，此时拥有者角色可能还没 Spawn；读取不开放物品写入权限。
        if (!(serializable is C_S_GetBagData message) || !TryGetInventoryClient(clientId, out Client client, false)) return;
        BagData bag = client.playerData.bagData;
        bool needFullBag = message.dataVersion < 0 || message.dataVersion != bag.dataVersion;
        NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_GetBagData,
            new S_C_GetBagData { haveBagData = needFullBag, bagData = needFullBag ? bag : null }, clientId);
    }

    // 每条增量独占一个递增版本；消息保存独立物品副本，避免随后任务扣料改变已排队的载荷。
    private void QueueInventorySlot(TaskChange change, Client client, int index, bool addVersion = true)
    {
        BagData bag = client.playerData.bagData;
        if (addVersion) bag.AddDataVersion();
        ItemDataBase item = bag.itemList[index];
        QueueTaskMessage(change, client, MessageType.S_C_BagUpdateItem, new S_C_BagUpdateItem
        {
            itemIndex = index,
            bagDataVersion = bag.dataVersion,
            newItemData = item == null ? null : item.Copy(),
            itemType = GlobalUtility.GetItemType(item),
            usedWeapon = index == bag.usedWeaponIndex && item is WeaponData
        });
    }

    private void QueueInventoryShortcutChanges(TaskChange change, Client client, int[] before)
    {
        BagData bag = client.playerData.bagData;
        for (int i = 0; i < bag.shortcutBarIndes.Length; i++)
        {
            if (before[i] == bag.shortcutBarIndes[i]) continue;
            bag.AddDataVersion();
            QueueTaskMessage(change, client, MessageType.S_C_ShortcutBarUpdateItem,
                new S_C_ShortcutBarUpdateItem { shortcutBarIndex = i, bagIndex = bag.shortcutBarIndes[i], bagDataVersion = bag.dataVersion });
        }
    }

    private void QueueInventoryCoins(TaskChange change, Client client)
    {
        BagData bag = client.playerData.bagData;
        bag.AddDataVersion();
        QueueTaskMessage(change, client, MessageType.S_C_UpdateCoinCount,
            new S_C_UpdateCoinCount { bagDataVersion = bag.dataVersion, coinCount = bag.coinCount });
    }

    private void QueueInventoryWeapon(TaskChange change, Client client)
    {
        // 等数据库提交成功后再变更网络武器，失败回滚时不产生换装表现。
        change.notifications.Add(() =>
        {
            BagData bag = client.playerData.bagData;
            if (client.playerController == null || client.playerController.mainController == null) return;
            string weaponId = bag.CheckBagIndexRange(bag.usedWeaponIndex) && bag.itemList[bag.usedWeaponIndex] is WeaponData weapon ? weapon.id : string.Empty;
            client.playerController.mainController.UpdateWeaponNetVar(weaponId);
        });
    }

    #endregion

    #region 装备和消耗品

    private void OnClientBagUseItem(ulong clientId, INetworkSerializable serializable)
    {
        if (!(serializable is C_S_BagUseItem message) || !TryGetInventoryClient(clientId, out Client client) ||
            client.playerController == null || client.playerController.mainController == null) return;
        BagData bag = client.playerData.bagData;
        if (!bag.CheckBagIndexRange(message.bagIndex)) return;
        ItemDataBase original = bag.itemList[message.bagIndex];
        if (original == null || string.IsNullOrWhiteSpace(original.id)) return;
        ItemConfigBase config = ServerResSystem.GetItemConfig<ItemConfigBase>(original.id);
        if (config == null) return;
        bool isWeapon = original is WeaponData && config is WeaponConfig weaponConfig && weaponConfig.prefab != null;
        ConsumableConfig consumable = config as ConsumableConfig;
        bool isConsumable = original is ConsumableData stack && stack.count > 0 && consumable != null &&
                            !float.IsNaN(consumable.HPRegeneration) && !float.IsInfinity(consumable.HPRegeneration) && consumable.HPRegeneration >= 0;
        // 材料不能使用；不能把 TryUseItem 的 null 失败结果当成“消耗到空格”。
        if (!isWeapon && !isConsumable) return;
        RunTaskChange(client, change =>
        {
            int[] oldShortcuts = (int[])bag.shortcutBarIndes.Clone();
            bag.TryUseItem(message.bagIndex);
            QueueInventorySlot(change, client, message.bagIndex, false);
            QueueInventoryShortcutChanges(change, client, oldShortcuts);
            if (isWeapon) QueueInventoryWeapon(change, client);
            else client.playerController.AddHp(consumable.HPRegeneration);
            CheckAllCollectItemTask(change, client);
        });
    }

    private GameObject GetWeapon(string weaponName)
    {
        if (string.IsNullOrWhiteSpace(weaponName)) return null;
        GameObject weaponObj = PoolSystem.GetGameObject(weaponName);
        if (weaponObj == null)
        {
            WeaponConfig weaponConfig = ServerResSystem.GetItemConfig<ItemConfigBase>(weaponName) as WeaponConfig;
            if (weaponConfig == null || weaponConfig.prefab == null) return null;
            weaponObj = Instantiate(weaponConfig.prefab);
            weaponObj.name = weaponName;
        }
        return weaponObj;
    }

    #endregion

    #region 背包换位与快捷栏映射

    private void OnClientBagSwapItem(ulong clientId, INetworkSerializable serializable)
    {
        if (!(serializable is C_S_BagSwapItem message) || !TryGetInventoryClient(clientId, out Client client)) return;
        BagData bag = client.playerData.bagData;
        if (!bag.CheckBagIndexRange(message.bagIndexA) || !bag.CheckBagIndexRange(message.bagIndexB) || message.bagIndexA == message.bagIndexB) return;
        RunTaskChange(client, change =>
        {
            int[] oldShortcuts = (int[])bag.shortcutBarIndes.Clone();
            bag.SwapItem(message.bagIndexA, message.bagIndexB);
            QueueInventorySlot(change, client, message.bagIndexA, false);
            QueueInventorySlot(change, client, message.bagIndexB);
            QueueInventoryShortcutChanges(change, client, oldShortcuts);
        });
    }

    private void OnClientSetShortcutBarItem(ulong clientId, INetworkSerializable serializable)
    {
        if (!(serializable is C_S_ShortcutBarSetItem message) || !TryGetInventoryClient(clientId, out Client client)) return;
        BagData bag = client.playerData.bagData;
        if (!bag.CheckShortcutBarIndexRange(message.shortcutBarIndex) ||
            (message.bagIndex != -1 && (!bag.CheckBagIndexRange(message.bagIndex) || bag.itemList[message.bagIndex] == null))) return;
        RunTaskChange(client, change =>
        {
            int[] oldShortcuts = (int[])bag.shortcutBarIndes.Clone();
            if (message.bagIndex != -1)
                for (int i = 0; i < bag.shortcutBarIndes.Length; i++)
                    if (i != message.shortcutBarIndex && bag.shortcutBarIndes[i] == message.bagIndex) bag.RemoveShortcutBarItem(i);
            bag.UpdateShortcutBarItem(message.shortcutBarIndex, message.bagIndex);
            QueueInventoryShortcutChanges(change, client, oldShortcuts);
        });
    }

    private void OnClientShortcutBarSwapItem(ulong clientId, INetworkSerializable serializable)
    {
        if (!(serializable is C_S_ShortcutBarSwapItem message) || !TryGetInventoryClient(clientId, out Client client)) return;
        BagData bag = client.playerData.bagData;
        if (!bag.CheckShortcutBarIndexRange(message.shortcutBarIndexA) || !bag.CheckShortcutBarIndexRange(message.shortcutBarIndexB) ||
            message.shortcutBarIndexA == message.shortcutBarIndexB) return;
        RunTaskChange(client, change =>
        {
            int[] oldShortcuts = (int[])bag.shortcutBarIndes.Clone();
            bag.SwapShortcutBarItem(message.shortcutBarIndexA, message.shortcutBarIndexB);
            QueueInventoryShortcutChanges(change, client, oldShortcuts);
        });
    }

    #endregion

    #region 商店购买与出售

    private void OnShopClientShopBuyItem(ulong clientId, INetworkSerializable serializable)
    {
        if (!(serializable is C_S_ShopBuyItem message) || !TryGetInventoryClient(clientId, out Client client) || string.IsNullOrWhiteSpace(message.itemId)) return;
        BagData bag = client.playerData.bagData;
        if (!bag.CheckBagIndexRange(message.bagIndex)) return;
        ItemConfigBase itemConfig = ServerResSystem.GetItemConfig<ItemConfigBase>(message.itemId);
        if (itemConfig == null || itemConfig.name != message.itemId || itemConfig.price < 0 || bag.coinCount < 0 || bag.coinCount < itemConfig.price ||
            (itemConfig is WeaponConfig weapon && weapon.prefab == null)) return;
        RunTaskChange(client, change =>
        {
            if (!bag.TryAddItem(itemConfig, 1, message.bagIndex)) return;
            bag.coinCount -= itemConfig.price;
            QueueInventorySlot(change, client, message.bagIndex);
            QueueInventoryCoins(change, client);
            CheckAllCollectItemTask(change, client);
        });
    }

    public void OnShopClientSellItem(ulong clientId, INetworkSerializable serializable)
    {
        if (!(serializable is C_S_BagSellItem message) || !TryGetInventoryClient(clientId, out Client client)) return;
        BagData bag = client.playerData.bagData;
        if (!bag.CheckBagIndexRange(message.bagIndex)) return;
        ItemDataBase itemData = bag.itemList[message.bagIndex];
        if (itemData == null || string.IsNullOrWhiteSpace(itemData.id) || (itemData is WeaponData && message.bagIndex == bag.usedWeaponIndex)) return;
        ItemConfigBase itemConfig = ServerResSystem.GetItemConfig<ItemConfigBase>(itemData.id);
        if (itemConfig == null || itemConfig.price < 0 || bag.coinCount < 0) return;
        ItemDataBase prototype = itemConfig.GetDefaultItemData();
        if (prototype == null || prototype.GetType() != itemData.GetType()) return;
        int quantity = itemData is StackableItemDataBase stack ? stack.count : 1;
        if (quantity <= 0) return;
        // 用 long 计算整组售价，校验完成后才能删除物品，避免溢出或缺配置时吞物品。
        long coinsAfterSale = (long)bag.coinCount + (long)(itemConfig.price / 2) * quantity;
        if (coinsAfterSale > int.MaxValue) return;
        RunTaskChange(client, change =>
        {
            int[] oldShortcuts = (int[])bag.shortcutBarIndes.Clone();
            bag.RemoveItem(message.bagIndex);
            bag.coinCount = (int)coinsAfterSale;
            QueueInventorySlot(change, client, message.bagIndex);
            QueueInventoryShortcutChanges(change, client, oldShortcuts);
            QueueInventoryCoins(change, client);
            CheckAllCollectItemTask(change, client);
        });
    }

    #endregion

    #region 合成与任务进度重算

    private void OnClientCraftItem(ulong clientId, INetworkSerializable serializable)
    {
        if (!(serializable is C_S_CraftItem message) || !TryGetInventoryClient(clientId, out Client client) || string.IsNullOrWhiteSpace(message.targetItemName)) return;
        ItemConfigBase target = ServerResSystem.GetItemConfig<ItemConfigBase>(message.targetItemName);
        BagData bag = client.playerData.bagData;
        if (target == null || target.name != message.targetItemName || (target is WeaponConfig resultWeapon && resultWeapon.prefab == null) || !bag.CanCraft(target)) return;
        if (bag.CheckCraft(target, out bool containsWeapon) && containsWeapon &&
            (client.playerController == null || client.playerController.mainController == null || !(target is WeaponConfig weapon) || weapon.prefab == null)) return;
        RunTaskChange(client, change =>
        {
            int[] oldShortcuts = (int[])bag.shortcutBarIndes.Clone();
            if (!bag.TryCraftItem(target, out int resultIndex, out List<int> changedIndices, out bool replacedWeapon)) return;
            // 原料槽先同步，产物最后同步；升级装备时最后一条消息会标记新装备。
            foreach (int index in changedIndices)
                if (index != resultIndex) QueueInventorySlot(change, client, index);
            QueueInventorySlot(change, client, resultIndex);
            QueueInventoryShortcutChanges(change, client, oldShortcuts);
            if (replacedWeapon) QueueInventoryWeapon(change, client);
            CheckAllCollectItemTask(change, client);
        });
    }

    #endregion
}
