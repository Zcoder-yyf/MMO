using System.Collections.Generic;
using MongoDB.Bson.Serialization.Attributes;
using Unity.Netcode;

/// <summary>
/// 保存固定格子背包、装备和快捷栏索引，并提供网络快照与物品操作。
/// </summary>
public class BagData : INetworkSerializable
{
    #region 固定格子与初始数据

    // 格子索引是装备、快捷栏和网络增量共同引用的标识；空位保留为 null，不压缩列表。
    public const int itemCount = 30;
    public List<ItemDataBase> itemList = new List<ItemDataBase>(itemCount);
    [BsonIgnore] // 避免保存到数据库
    public int dataVersion;
    public int usedWeaponIndex; //正在使用的武器格子索引
    // 快捷栏保存背包索引而非物品副本，-1 表示未绑定。
    public int[] shortcutBarIndes = new int[GlobalUtility.itemShortcutBarCount];
    public int coinCount;
    public BagData()
    {
        for (int i = 0; i < itemCount; i++)
        {
            itemList.Add(null);
        }

        for (int i = 0; i < GlobalUtility.itemShortcutBarCount; i++)
        {
            shortcutBarIndes[i] = -1; //-1代表默认是空格子
        }
    }

    #endregion

    #region 背包快照序列化

    // 双端按相同顺序处理头部字段，再逐格写入类型标记和对应派生数据。
    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref usedWeaponIndex);
        serializer.SerializeValue(ref shortcutBarIndes);
        serializer.SerializeValue(ref coinCount);
        //同步背包的版本号
        serializer.SerializeValue(ref dataVersion);
        for (int i = 0; i < itemCount; i++)
        {
            if (serializer.IsWriter)
            {
                FastBufferWriter writer = serializer.GetFastBufferWriter();
                ItemDataBase itemData = itemList[i];
                if (itemData == null)
                {
                    writer.WriteValueSafe(ItemType.Empty);
                }
                else
                {
                    writer.WriteValueSafe(itemData.GetItemType());
                    itemData.NetworkSerialize(serializer);
                }
            }
            else
            {
                //读取类型 创建对象 再读取物品数据
                FastBufferReader reader = serializer.GetFastBufferReader();
                reader.ReadValueSafe(out ItemType itemType);
                ItemDataBase itemData = null;
                switch (itemType)
                {
                    case ItemType.Weapon:
                        itemData = new WeaponData();
                        break;
                    case ItemType.Consumable:
                        itemData = new ConsumableData();
                        break;
                    case ItemType.Material:
                        itemData = new MaterialData();
                        break;
                }

                if (itemData != null)
                {
                    itemData.NetworkSerialize(serializer);
                }

                itemList[i] = itemData;
            }
        }
    }

    #endregion

    #region 索引检查与物品使用

    public bool CheckBagIndexRange(int index)
    {
        return itemList != null && index >= 0 && index < itemCount && index < itemList.Count;
    }

    public bool CheckShortcutBarIndexRange(int index)
    {
        return shortcutBarIndes != null && index >= 0 && index < shortcutBarIndes.Length;
    }

    public ItemDataBase TryUseItem(int index)
    {
        if (!CheckBagIndexRange(index)) return null;
        ItemDataBase itemData = itemList[index];
        if (itemData is WeaponData)
        {
            AddDataVersion();
            usedWeaponIndex = index;
            return itemData;
        }
        if (itemData is ConsumableData consumableData && consumableData.count > 0)
        {
            AddDataVersion();
            consumableData.count -= 1;
            if (consumableData.count == 0)
            {
                RemoveItem(index);
                return null;
            }
            return consumableData;
        }
        return null;
    }

    #endregion

    #region 添加与查找物品

    //添加一把武器
    public bool TryAddWeapon(string id, out int index)
    {
        index = -1;
        if (string.IsNullOrWhiteSpace(id) || !TryGetFirstEmptyIndex(out index)) return false;
        itemList[index] = new WeaponData { id = id };
        AddDataVersion();
        return true;
    }

    //添加可堆叠物品
    public bool TryAddStackableItem<T>(string id, int count, out int index)
        where T : StackableItemDataBase, new()
    {
        index = -1;
        if (string.IsNullOrWhiteSpace(id) || count <= 0 || itemList == null) return false;
        for (int i = 0; i < itemList.Count && i < itemCount; i++)
            if (itemList[i] != null && itemList[i].id == id && itemList[i].GetType() != typeof(T)) return false;
        for (int i = 0; i < itemList.Count && i < itemCount; i++)
        {
            if (itemList[i] is T stack && stack.id == id && stack.count > 0 && stack.count <= int.MaxValue - count)
            {
                stack.count += count;
                index = i;
                AddDataVersion();
                return true;
            }
        }
        if (!TryGetFirstEmptyIndex(out index)) return false;
        itemList[index] = new T { id = id, count = count };
        AddDataVersion();
        return true;
    }

    //按照物品id查找
    public ItemDataBase TryGetItem(string id, out int index)
    {
        index = -1;
        if (string.IsNullOrWhiteSpace(id) || itemList == null) return null;
        for (int i = 0; i < itemList.Count && i < itemCount; i++)
        {
            ItemDataBase itemData = itemList[i];
            if (itemData != null && itemData.id == id)
            {
                index = i;
                return itemData;
            }
        }
        return null;
    }

    // 同一材料可以占多个格子，统计时不可只读取第一个匹配格。
    public long GetItemCount(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || itemList == null) return 0;
        long count = 0;
        for (int i = 0; i < itemList.Count && i < itemCount; i++)
        {
            ItemDataBase item = itemList[i];
            if (item == null || item.id != id) continue;
            count += item is StackableItemDataBase stack ? System.Math.Max(0, stack.count) : 1;
        }
        return count;
    }

    ////从第一个格子开始寻找空位
    public bool TryGetFirstEmptyIndex(out int index)
    {
        index = -1;
        if (itemList == null) return false;
        for (int i = 0; i < itemList.Count && i < itemCount; i++)
        {
            if (itemList[i] == null)
            {
                index = i;
                return true;
            }
        }
        return false;
    }

    #endregion

    #region 格子交换与快捷栏绑定

    // 装备状态引用格子，交换物品时需要让装备索引跟随原来的武器。
    public void SwapItem(int itemIndexA, int itemIndexB)
    {
        if (!CheckBagIndexRange(itemIndexA) || !CheckBagIndexRange(itemIndexB) || itemIndexA == itemIndexB) return;
        if (usedWeaponIndex == itemIndexA) usedWeaponIndex = itemIndexB;
        else if (usedWeaponIndex == itemIndexB) usedWeaponIndex = itemIndexA;
        ItemDataBase temp = itemList[itemIndexA];
        itemList[itemIndexA] = itemList[itemIndexB];
        itemList[itemIndexB] = temp;
        // 快捷栏跟随原物品，包含旧数据中可能存在的多个绑定。
        if (shortcutBarIndes != null)
        {
            for (int i = 0; i < shortcutBarIndes.Length; i++)
            {
                if (shortcutBarIndes[i] == itemIndexA) shortcutBarIndes[i] = itemIndexB;
                else if (shortcutBarIndes[i] == itemIndexB) shortcutBarIndes[i] = itemIndexA;
            }
        }
        AddDataVersion();
    }

    // 版本号用于同步一致性；复合业务需按其调用流程决定何时递增。
    public void AddDataVersion()
    {
        dataVersion += 1;
    }

    public bool TryGetShortcutBarIndex(int bagIndex, out int shortcutBarIndex)
    {
        shortcutBarIndex = -1;
        if (!CheckBagIndexRange(bagIndex) || shortcutBarIndes == null) return false;
        for (int i = 0; i < shortcutBarIndes.Length; i++)
        {
            if (shortcutBarIndes[i] == bagIndex)
            {
                shortcutBarIndex = i;
                return true;
            }
        }
        return false;
    }

    public void UpdateShortcutBarItem(int shortcutIndex, int bagIndex)
    {
        if (!CheckShortcutBarIndexRange(shortcutIndex) || (bagIndex != -1 && !CheckBagIndexRange(bagIndex))) return;
        shortcutBarIndes[shortcutIndex] = bagIndex;
    }

    public void RemoveShortcutBarItem(int shortcutIndex)
    {
        UpdateShortcutBarItem(shortcutIndex, -1);
    }

    public void SwapShortcutBarItem(int shortcutIndexA, int shortcutBarIndexB)
    {
        if (!CheckShortcutBarIndexRange(shortcutIndexA) || !CheckShortcutBarIndexRange(shortcutBarIndexB) || shortcutIndexA == shortcutBarIndexB) return;
        int temp = shortcutBarIndes[shortcutIndexA];
        shortcutBarIndes[shortcutIndexA] = shortcutBarIndes[shortcutBarIndexB];
        shortcutBarIndes[shortcutBarIndexB] = temp;
    }

    #endregion

    #region 配置物品入包与合成检查

    // 默认数据是配置缓存的原型，放入背包前 Copy，避免运行时数量反写到配置。
    //尝试添加物品，指定位置
    public bool TryAddItem(ItemConfigBase targetItemConfig, int stackableCount, int targetIndex)
    {
        if (targetItemConfig == null || string.IsNullOrWhiteSpace(targetItemConfig.name) || stackableCount <= 0 || !CheckBagIndexRange(targetIndex)) return false;
        ItemDataBase prototype = targetItemConfig.GetDefaultItemData();
        if (prototype == null) return false;
        ItemDataBase current = itemList[targetIndex];
        if (prototype is StackableItemDataBase)
        {
            if (current == null)
            {
                StackableItemDataBase newData = prototype.Copy() as StackableItemDataBase;
                if (newData == null) return false;
                newData.id = targetItemConfig.name;
                newData.count = stackableCount;
                itemList[targetIndex] = newData;
                return true;
            }
            if (current.GetType() != prototype.GetType() || current.id != targetItemConfig.name || !(current is StackableItemDataBase stack) || stack.count <= 0 || stack.count > int.MaxValue - stackableCount) return false;
            stack.count += stackableCount;
            return true;
        }
        // 独立物品一次只写入一格，不静默丢弃请求的额外数量。
        if (stackableCount != 1 || current != null) return false;
        ItemDataBase copy = prototype.Copy();
        if (copy == null) return false;
        copy.id = targetItemConfig.name;
        itemList[targetIndex] = copy;
        return true;
    }

    //尝试添加物品，不指定位置
    public bool TryAddItem(ItemConfigBase targetItemConfig, int stackableCount, out int itemIndex)
    {
        itemIndex = -1;
        if (targetItemConfig == null || stackableCount <= 0 || itemList == null) return false;
        ItemDataBase prototype = targetItemConfig.GetDefaultItemData();
        if (prototype == null || (!(prototype is StackableItemDataBase) && stackableCount != 1)) return false;
        if (prototype is StackableItemDataBase)
        {
            for (int i = 0; i < itemList.Count && i < itemCount; i++)
            {
                if (itemList[i] != null && itemList[i].id == targetItemConfig.name && TryAddItem(targetItemConfig, stackableCount, i))
                {
                    itemIndex = i;
                    return true;
                }
            }
        }
        if (!TryGetFirstEmptyIndex(out int emptyIndex) || !TryAddItem(targetItemConfig, stackableCount, emptyIndex)) return false;
        itemIndex = emptyIndex;
        return true;
    }

    //检查合成
    public bool CheckCraft(ItemConfigBase targetItem, out bool containUsedWeapon)
    {
        return TryGetCraftPlan(targetItem, out _, out containUsedWeapon);
    }

    private bool TryGetCraftPlan(ItemConfigBase targetItem, out int[] removals, out bool containUsedWeapon)
    {
        removals = new int[itemCount];
        containUsedWeapon = false;
        if (targetItem == null || targetItem.craftConfig == null || targetItem.craftConfig.itemDic == null || targetItem.craftConfig.itemDic.Count == 0 || itemList == null || itemList.Count != itemCount) return false;
        foreach (KeyValuePair<string, int> ingredient in targetItem.craftConfig.itemDic)
        {
            if (string.IsNullOrWhiteSpace(ingredient.Key) || ingredient.Value <= 0) return false;
            int remaining = ingredient.Value;
            // 先消耗未装备物品，确实不足时才考虑装备中的同类武器。
            for (int pass = 0; pass < 2 && remaining > 0; pass++)
            {
                for (int i = 0; i < itemCount && remaining > 0; i++)
                {
                    bool equipped = i == usedWeaponIndex && itemList[i] is WeaponData;
                    if (equipped != (pass == 1)) continue;
                    ItemDataBase item = itemList[i];
                    if (item == null || item.id != ingredient.Key) continue;
                    int available = item is StackableItemDataBase stack ? System.Math.Max(0, stack.count) : 1;
                    int take = System.Math.Min(available, remaining);
                    removals[i] = take;
                    remaining -= take;
                    if (equipped && take > 0) containUsedWeapon = true;
                }
            }
            if (remaining > 0) return false;
        }
        return true;
    }

    // UI 与服务端共用同一份合成空间判定：先扣材料，再寻找产物位置。
    public bool CanCraft(ItemConfigBase targetItemConfig)
    {
        return TryCreateCraftResult(targetItemConfig, out _, out _, out _, out _);
    }

    public bool TryCraftItem(ItemConfigBase targetItemConfig, out int resultIndex, out List<int> changedIndices, out bool replacedUsedWeapon)
    {
        if (!TryCreateCraftResult(targetItemConfig, out BagData result, out resultIndex, out changedIndices, out replacedUsedWeapon)) return false;
        itemList = result.itemList;
        usedWeaponIndex = result.usedWeaponIndex;
        shortcutBarIndes = result.shortcutBarIndes;
        return true;
    }

    private bool TryCreateCraftResult(ItemConfigBase targetItemConfig, out BagData result, out int resultIndex, out List<int> changedIndices, out bool replacedUsedWeapon)
    {
        result = null;
        resultIndex = -1;
        changedIndices = new List<int>();
        replacedUsedWeapon = false;
        if (!TryGetCraftPlan(targetItemConfig, out int[] removals, out bool containsWeapon) || (containsWeapon && !(targetItemConfig is WeaponConfig))) return false;
        // 在副本上完成全部操作，防止扣了一半材料后才发现无法放入产物。
        BagData candidate = new BagData { usedWeaponIndex = usedWeaponIndex, coinCount = coinCount, dataVersion = dataVersion };
        candidate.shortcutBarIndes = shortcutBarIndes == null ? null : (int[])shortcutBarIndes.Clone();
        for (int i = 0; i < itemCount; i++) candidate.itemList[i] = itemList[i] == null ? null : itemList[i].Copy();
        for (int i = 0; i < itemCount; i++)
        {
            if (removals[i] <= 0) continue;
            candidate.RemoveItem(i, removals[i]);
            changedIndices.Add(i);
        }
        if (containsWeapon)
        {
            resultIndex = usedWeaponIndex;
            if (!candidate.TryAddItem(targetItemConfig, 1, resultIndex)) return false;
            candidate.usedWeaponIndex = resultIndex;
            // 升级武器仍在原装备格，原有快捷键继续指向升级后的武器。
            if (shortcutBarIndes != null)
                for (int i = 0; i < shortcutBarIndes.Length; i++)
                    if (shortcutBarIndes[i] == resultIndex) candidate.shortcutBarIndes[i] = resultIndex;
            replacedUsedWeapon = true;
        }
        else if (!candidate.TryAddItem(targetItemConfig, 1, out resultIndex)) return false;
        if (!changedIndices.Contains(resultIndex)) changedIndices.Add(resultIndex);
        result = candidate;
        return true;
    }

    #endregion

    #region 移除物品与容量检查

    //移除一个格子的物品
    public void RemoveItem(int index)
    {
        if (!CheckBagIndexRange(index)) return;
        itemList[index] = null;
        if (usedWeaponIndex == index) usedWeaponIndex = -1;
        if (shortcutBarIndes != null)
            for (int i = 0; i < shortcutBarIndes.Length; i++)
                if (shortcutBarIndes[i] == index) shortcutBarIndes[i] = -1;
    }

    //按数量移除一个格子中的物品
    public void RemoveItem(int itemIndex, int count)
    {
        if (!CheckBagIndexRange(itemIndex) || count <= 0) return;
        ItemDataBase itemData = itemList[itemIndex];
        if (itemData is StackableItemDataBase stack)
        {
            if (stack.count < count) return;
            stack.count -= count;
            if (stack.count == 0) RemoveItem(itemIndex);
        }
        else if (itemData != null && count == 1) RemoveItem(itemIndex);
    }

    //检查能否添加物品
    public bool CheckAddItem(ItemConfigBase targetItemConfig)
    {
        if (targetItemConfig == null || string.IsNullOrWhiteSpace(targetItemConfig.name) || itemList == null) return false;
        ItemDataBase prototype = targetItemConfig.GetDefaultItemData();
        if (prototype == null) return false;
        if (prototype is StackableItemDataBase)
        {
            for (int i = 0; i < itemList.Count && i < itemCount; i++)
                if (itemList[i] is StackableItemDataBase stack && stack.GetType() == prototype.GetType() && stack.id == targetItemConfig.name && stack.count > 0 && stack.count < int.MaxValue) return true;
        }
        return TryGetFirstEmptyIndex(out _);
    }

    #endregion

}
