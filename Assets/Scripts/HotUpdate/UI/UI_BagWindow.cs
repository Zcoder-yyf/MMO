using System.Collections.Generic;
using JKFrame;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 背包展示与拖拽入口：用格子映射背包索引，展示硬币和装备状态，并把操作转为请求。
/// </summary>
public class UI_BagWindow : UI_CustomWindowBase, ItemWindow
{
    [SerializeField]
    private Button BtnClose;
    [SerializeField]
    private Transform itemRoot;
    [SerializeField]
    private Text coinText;
    private string emptySlotPath => ClientUtility.emptySlotPath;
    private List<UI_SlotBase> slotList = new List<UI_SlotBase>();
    private BagData bagData;

    #region 窗口生命周期与背包快照

    public override void Init()
    {
        base.Init();
        BtnClose.onClick.AddListener(() =>
        {
            UISystem.Close<UI_BagWindow>();
        });
    }

    // 窗口会被缓存，但格子回对象池并清掉背包引用，下一次Show重新绑定当前快照。
    public override void OnClose()
    {
        UISystem.TryClose<UI_ItemInfoPopupWindow>();
        ClearSlots();
        bagData = null;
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

    public void Show(BagData bagData)
    {
        ClearSlots();
        this.bagData = bagData;
        if (bagData == null || bagData.itemList == null)
        {
            UpdateCoin(0);
            return;
        }
        UpdateCoin(bagData.coinCount);
        for (int i = 0; i < bagData.itemList.Count; i++)
        {
            ItemDataBase itemData = bagData.itemList[i];
            if (itemData != null)
                slotList.Add(CreateItemSlot(i, itemData));
            else
                slotList.Add(CreateEmptySlot(i));
        }

        RefreshWeaponState();
    }

    #endregion

    #region 格子创建与增量展示

    //创建空格子
    private UI_SlotBase CreateEmptySlot(int index)
    {
        UI_SlotBase slot = ResSystem.InstantiateGameObject<UI_SlotBase>(emptySlotPath, itemRoot);
        slot.Init(this, null, null, index, null, null, null);
        return slot;
    }

    //创建有东西的格子
    private UI_SlotBase CreateItemSlot(int index, ItemDataBase itemData)
    {
#if !UNITY_SERVER || UNITY_EDITOR
        //根据物品加载配置
        ItemConfigBase config = ResSystem.LoadAsset<ItemConfigBase>(itemData.id);
        if (config == null) return CreateEmptySlot(index);
        //根据配置加载格子
        UI_SlotBase slot = ResSystem.InstantiateGameObject<UI_SlotBase>(config.slotPrefabPath, itemRoot);
        //init
        slot.Init(this, itemData, config, index, OnUseItem, OnInteriorDragItem, null);
        return slot;
#else
        return null;
#endif
    }

    private void OnUseItem(int slotIndex)
    {
        if (PlayerManager.Instance != null) PlayerManager.Instance.UseItem(slotIndex);
    }

    public void UpdateCoin(int value)
    {
        coinText.text = value.ToString();
    }

    public void UpdateItem(int index, ItemDataBase itemData)
    {
        if (index < 0 || index >= slotList.Count) return;
        if (slotList[index] != null) slotList[index].Destroy();
        UI_SlotBase newSlot;
        if (itemData != null)
            newSlot = CreateItemSlot(index, itemData);
        else
            newSlot = CreateEmptySlot(index);
        newSlot.transform.SetSiblingIndex(index);
        slotList[index] = newSlot;
        RefreshWeaponState();
    }

    private void RefreshWeaponState()
    {
        for (int i = 0; i < slotList.Count; i++)
        {
            if (!(slotList[i] is UI_WeaponSlot weaponSlot)) continue;
            bool used = bagData != null && i == bagData.usedWeaponIndex;
            weaponSlot.SetUseState(used);
        }
    }

    #endregion

    //A一定是自身 B不一定
    // 拖拽只组织背包交换、快捷栏设置或出售请求，数据和UI由后续回包更新。
    private void OnInteriorDragItem(UI_SlotBase slotA, UI_SlotBase slotB)
    {
        if (slotA == null || slotB == null || bagData == null) return;
        //内部交换
        if (slotB.ownerWindow == this)
        {
            NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_BagSwapItem, new C_S_BagSwapItem{bagIndexA = slotA.dataIndex, bagIndexB = slotB.dataIndex});
        }
        //设置这个格子到快捷栏
        else if (slotB.ownerWindow is UI_ShortcutBarWindow)
        {
            int shortcutBarIndex = UISystem.GetWindow<UI_ShortcutBarWindow>().GetItemIndex(slotB);
            if (shortcutBarIndex != -1)
            {
                NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_ShortcutBarSetItem, new C_S_ShortcutBarSetItem()
                {shortcutBarIndex = shortcutBarIndex, bagIndex = slotA.dataIndex});
            }
        }
        else if (slotB.ownerWindow is UI_ShopWindow)
        {
            if (slotA.dataIndex == PlayerManager.Instance.bagData.usedWeaponIndex)
            {
                UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey(ErrorCode.UsedWeaponCannotSell.ToString(), Color.yellow);
                return;
            }

            NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_BagSellItem, new C_S_BagSellItem()
            {bagIndex = slotA.dataIndex});
        }
    }
}
