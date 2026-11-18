using System;
using System.Collections;
using System.Collections.Generic;
using JKFrame;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 合成窗口：展示工匠配方、目标物与材料缺口，预检背包后提交目标物品名。
/// </summary>
public class UI_CraftWindow : UI_CustomWindowBase, ItemWindow
{
    [SerializeField]
    private Button BtnClose;
    [SerializeField]
    private Transform itemRoot;
    [SerializeField]
    private Transform targetItemRoot;
    [SerializeField]
    private Transform craftItemRoot;
    [SerializeField]
    private Button craftBtnSubmit;
    public const int itemCount = 6;
    public const int craftItemCount = 4;
    private string emptySlotPath => ClientUtility.emptySlotPath;
    private List<UI_SlotBase> slotList = new List<UI_SlotBase>();
    private UI_SlotBase[] craftItems = new UI_SlotBase[craftItemCount];
    private CrafterConfig crafterConfig;
    private UI_SlotBase targetItemSlot;
    private ItemConfigBase targetItemConfig;

    #region 窗口生命周期与配方选择

    public override void Init()
    {
        BtnClose.onClick.AddListener(() =>
        {
            UISystem.Close<UI_CraftWindow>();
        });
        craftBtnSubmit.onClick.AddListener(() =>
        {
            BagData bag = PlayerManager.Instance == null ? null : PlayerManager.Instance.bagData;
            if (targetItemConfig == null || bag == null || !bag.CanCraft(targetItemConfig))
            {
                UpdateCraftArea();
                return;
            }
            NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_CraftItem, new C_S_CraftItem{targetItemName = targetItemConfig.name});
        });
    }

    public override void OnClose()
    {
        base.OnClose();
        DestroySlots();
        DestroyCraftArea();
        targetItemConfig = null;
        crafterConfig = null;
        craftBtnSubmit.interactable = false;
    }

    private void DestroySlots()
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null) slotList[i].Destroy();
        }

        slotList.Clear();
    }

    public void Show(CrafterConfig crafterConfig)
    {
        DestroySlots();
        targetItemConfig = null;
        this.crafterConfig = crafterConfig;
        if (crafterConfig == null || crafterConfig.items == null)
        {
            CreateDefaultCraftArea();
            return;
        }
        List<ItemConfigBase> items = crafterConfig.items;
        for (int i = 0; i < itemCount; i++)
        {
            if (i >= items.Count || items[i] == null)
                slotList.Add(CreateEmptySlot(i, itemRoot));
            else
            {
                ItemDataBase itemData = items[i].GetDefaultItemData();
                slotList.Add(CreateItemSlot(i, itemData, itemRoot, OnItemClick));
            }
        }

        CreateDefaultCraftArea();
    }

    private void OnItemClick(PointerEventData.InputButton button, int dataIndex)
    {
        if (button != PointerEventData.InputButton.Left || crafterConfig == null || crafterConfig.items == null
            || dataIndex < 0 || dataIndex >= crafterConfig.items.Count)
            return;
        targetItemConfig = crafterConfig.items[dataIndex];
        //创建合成区域
        CreateCraftArea(targetItemConfig);
    }

    #endregion

    #region 合成预览与材料校验

    private void CreateCraftArea(ItemConfigBase targetItem)
    {
        if (targetItem == null || targetItem.craftConfig == null || targetItem.craftConfig.itemDic == null
            || targetItem.craftConfig.itemDic.Count == 0)
        {
            CreateDefaultCraftArea();
            return;
        }
        targetItemConfig = targetItem;
        DestroyCraftArea();
        targetItemSlot = CreateItemSlot(0, targetItem.GetDefaultItemData(), targetItemRoot, null);
        targetItemSlot.SetCount("1", Color.white);
        //设置合成区域的格子状态与数量
        Dictionary<string, int> craftItemDic = targetItem.craftConfig.itemDic;
        int i = 0;
        //检测背包 当前是否满足这个条件
        BagData bagData = PlayerManager.Instance == null ? null : PlayerManager.Instance.bagData;
        if (craftItemDic.Count > craftItems.Length) Array.Resize(ref craftItems, craftItemDic.Count);
        foreach (KeyValuePair<string, int> item in craftItemDic)
        {
            ItemConfigBase itemConfig = ResSystem.LoadAsset<ItemConfigBase>(item.Key);
            UI_SlotBase slot = itemConfig == null ? CreateEmptySlot(i, craftItemRoot)
                : CreateItemSlot(i, itemConfig.GetDefaultItemData(), craftItemRoot, null);
            long curr = bagData == null ? 0L : bagData.GetItemCount(item.Key);
            Color color = itemConfig != null && curr >= item.Value && item.Value > 0 ? Color.white : Color.red;
            slot.SetFrameColor(color);
            slot.SetCount($"{curr}/{item.Value}", color);
            craftItems[i] = slot;
            i += 1;
        }

        for (; i < craftItems.Length; i++)
        {
            craftItems[i] = CreateEmptySlot(i, craftItemRoot);
        }

        // 与服务端共用跨槽材料、先扣料后空间和装备武器约束。
        craftBtnSubmit.interactable = bagData != null && bagData.CanCraft(targetItem);
    }

    private void CreateDefaultCraftArea()
    {
        //销毁已有的
        DestroyCraftArea();
        targetItemConfig = null;
        craftBtnSubmit.interactable = false;
        craftItems = new UI_SlotBase[craftItemCount];
        targetItemSlot = CreateEmptySlot(0, targetItemRoot);
        for (int i = 0; i < craftItems.Length; i++)
        {
            craftItems[i] = CreateEmptySlot(i, craftItemRoot);
        }
    }

    private void DestroyTargetItemSlot()
    {
        targetItemSlot?.Destroy();
        targetItemSlot = null;
    }

    private void DestroyCraftArea()
    {
        DestroyTargetItemSlot();
        for (int i = 0; i < craftItems.Length; i++)
        {
            craftItems[i]?.Destroy();
            craftItems[i] = null;
        }
    }

    #endregion

    private UI_SlotBase CreateEmptySlot(int index, Transform root)
    {
        UI_SlotBase slot = ResSystem.InstantiateGameObject<UI_SlotBase>(emptySlotPath, root);
        slot.Init(this, null, null, index, null, null, null);
        return slot;
    }

    //创建有东西的格子
    private UI_SlotBase CreateItemSlot(int index, ItemDataBase itemData, Transform root, Action<PointerEventData.InputButton, int> conClickAction)
    {
        //根据物品加载配置
        ItemConfigBase config = ResSystem.LoadAsset<ItemConfigBase>(itemData.id);
        if (config == null) return CreateEmptySlot(index, root);
        //根据配置加载格子
        UI_SlotBase slot = ResSystem.InstantiateGameObject<UI_SlotBase>(config.slotPrefabPath, root);
        //init
        slot.Init(this, itemData, config, index, null, null, conClickAction);
        return slot;
    }

    // 背包回包后重算当前配方的材料、空间和按钮状态，避免沿用上一次预览结果。
    public void UpdateCraftArea()
    {
        if (targetItemConfig != null)
        {
            CreateCraftArea(targetItemConfig);
        }
    }
}
