using System.Collections;
using System.Collections.Generic;
using JetBrains.Annotations;
using JKFrame;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 商店展示与购买入口：按商人配置生成商品格子，拖到背包时交由PlayerManager组织购买请求。
/// </summary>
public class UI_ShopWindow : UI_CustomWindowBase, ItemWindow
{
    [SerializeField]
    private Button BtnClose;
    [SerializeField]
    private Transform itemRoot;
    private string emptySlotPath => ClientUtility.emptySlotPath;
    private List<UI_SlotBase> slotList = new List<UI_SlotBase>();
    private MerchantConfig merchantConfig;
    public override void Init()
    {
        BtnClose.onClick.AddListener(() =>
        {
            UISystem.Close<UI_ShopWindow>();
        });
    }

    // 缓存窗口关闭时回收商品格子，下一次Show按当前商人配置重新创建。
    public override void OnClose()
    {
        UISystem.TryClose<UI_ItemInfoPopupWindow>();
        ClearSlots();
        merchantConfig = null;
        base.OnClose();
    }

    private void ClearSlots()
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            if (slotList[i] != null) slotList[i].Destroy();
        }

        slotList.Clear();
    }

    public void Show(MerchantConfig merchantConfig)
    {
        ClearSlots();
        this.merchantConfig = merchantConfig;
        if (merchantConfig == null || merchantConfig.items == null) return;
        List<ItemConfigBase> items = merchantConfig.items;
        for (int i = 0; i < BagData.itemCount; i++)
        {
            if (i >= items.Count || items[i] == null)
                slotList.Add(CreateEmptySlot(i));
            else
            {
                ItemDataBase itemData = items[i].GetDefaultItemData();
                slotList.Add(CreateItemSlot(i, itemData));
            }
        }
    }

    private UI_SlotBase CreateEmptySlot(int index)
    {
        UI_SlotBase slot = ResSystem.InstantiateGameObject<UI_SlotBase>(emptySlotPath, itemRoot);
        slot.Init(this, null, null, index, null, null, null);
        return slot;
    }

    //创建有东西的格子
    private UI_SlotBase CreateItemSlot(int index, ItemDataBase itemData)
    {
        //根据物品加载配置
        ItemConfigBase config = ResSystem.LoadAsset<ItemConfigBase>(itemData.id);
        if (config == null) return CreateEmptySlot(index);
        //根据配置加载格子
        UI_SlotBase slot = ResSystem.InstantiateGameObject<UI_SlotBase>(config.slotPrefabPath, itemRoot);
        //init
        slot.Init(this, itemData, config, index, null, OnInteriorDragItem, null);
        return slot;
    }

    //A一定是自身 B不一定
    private void OnInteriorDragItem(UI_SlotBase slotA, UI_SlotBase slotB)
    {
        if (slotA == null || slotB == null || merchantConfig == null || merchantConfig.items == null
            || slotA.dataIndex < 0 || slotA.dataIndex >= merchantConfig.items.Count || PlayerManager.Instance == null) return;
        if (slotB.ownerWindow is UI_BagWindow)
        {
            PlayerManager.Instance.ShopBuyItem(merchantConfig.items[slotA.dataIndex], slotB.dataIndex);
        }
    }
}
