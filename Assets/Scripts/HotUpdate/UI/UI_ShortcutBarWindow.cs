using System;
using JKFrame;
using UnityEngine;

/// <summary>
/// 快捷栏展示与操作：把快捷格映射到背包索引，响应数字键，并同步物品和装备提示。
/// </summary>
public class UI_ShortcutBarWindow : UI_WindowBase, ItemWindow
{
    [SerializeField]
    private Transform itemRoot;
    private UI_SlotBase[] slots = new UI_SlotBase[GlobalUtility.itemShortcutBarCount];
    private KeyCode[] shortcurKeycode = new KeyCode[GlobalUtility.itemShortcutBarCount];
    private string emptySlotPath => ClientUtility.emptySlotPath;
    private int usedWeaponIndex; //本地的索引

    #region 快捷栏快照、按键与关闭

    public void Show(BagData bagData)
    {
        ClearSlots();
        if (bagData == null || bagData.itemList == null) return;
        usedWeaponIndex = -1; //玩家使用的武器并不在快捷栏中
        for (int i = 0; i < GlobalUtility.itemShortcutBarCount; i++)
        {
            int bagIndex = bagData.shortcutBarIndes != null && i < bagData.shortcutBarIndes.Length
                ? bagData.shortcutBarIndes[i] : -1;
            UI_SlotBase slot;
            if (bagIndex < 0 || bagIndex >= bagData.itemList.Count || bagData.itemList[bagIndex] == null)
                slot = CreateEmptySlot(-1, i + 1);
            else
                slot = CreateItemSlot(bagIndex, bagData.itemList[bagIndex], i + 1);
            slots[i] = slot;
        }

        RefreshWeaponState(bagData);
        for (int i = 0; i < shortcurKeycode.Length; i++)
        {
            shortcurKeycode[i] = Enum.Parse<KeyCode>($"Alpha{i + 1}");
        }
    }

    private void Update()
    {
        if (PlayerManager.Instance != null && PlayerManager.Instance.localPlayer != null && PlayerManager.Instance.playerControlEnable && Input.anyKeyDown)
        {
            for (int i = 0; i < shortcurKeycode.Length; i++)
            {
                if (Input.GetKeyDown(shortcurKeycode[i]))
                {
                    if (slots[i] != null) slots[i].Use();
                }
            }
        }
    }

    public override void OnClose()
    {
        ClearSlots();
        base.OnClose();
    }

    private void ClearSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null) slots[i].Destroy();
            slots[i] = null;
        }
        usedWeaponIndex = -1;
    }

    #endregion

    #region 格子创建与背包增量同步

    private UI_SlotBase CreateItemSlot(int bagIndex, ItemDataBase itemData, int keyCode)
    {
        ItemConfigBase config = ResSystem.LoadAsset<ItemConfigBase>(itemData.id);
        if (config == null) return CreateEmptySlot(-1, keyCode);
        UI_SlotBase slot = ResSystem.InstantiateGameObject<UI_SlotBase>(config.slotPrefabPath, itemRoot);
        slot.Init(this, itemData, config, bagIndex, OnUseItem, OnInteriorDragItem, null);
        slot.SetShortcutKeyCode(keyCode);
        return slot;
    }

    private UI_SlotBase CreateEmptySlot(int bagIndex, int keyCode)
    {
        UI_SlotBase slot = ResSystem.InstantiateGameObject<UI_SlotBase>(emptySlotPath, itemRoot);
        slot.Init(this, null, null, bagIndex, null, null, null);
        slot.SetShortcutKeyCode(keyCode);
        return slot;
    }

    private void OnUseItem(int bagIndex)
    {
        if (PlayerManager.Instance != null && bagIndex >= 0) PlayerManager.Instance.UseItem(bagIndex);
    }

    // 多个快捷格可能引用同一背包位置，因此物品回包要扫描全部映射，而不是只改一个格子。
    public void UpdateItemByBagIndex(int bagIndex, ItemDataBase newData)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            UI_SlotBase slot = slots[i];
            if (slot == null)
                continue;
            // 更新这个背包位置对应的快捷格
            if (slot.dataIndex == bagIndex)
            {
                slot.Destroy();
                int keyCode = i + 1;
                if (newData != null)
                    slot = CreateItemSlot(bagIndex, newData, keyCode);
                else
                    slot = CreateEmptySlot(bagIndex, keyCode);
                slot.transform.SetSiblingIndex(i);
                slots[i] = slot;
            }

        }
        RefreshWeaponState(PlayerManager.Instance == null ? null : PlayerManager.Instance.bagData);
    }

    private void RefreshWeaponState(BagData bagData)
    {
        usedWeaponIndex = -1;
        for (int i = 0; i < slots.Length; i++)
        {
            bool used = usedWeaponIndex == -1 && bagData != null && slots[i] is UI_WeaponSlot
                && slots[i].dataIndex == bagData.usedWeaponIndex;
            UpdateWeaponUsedState(i, used);
            if (used) usedWeaponIndex = i;
        }
    }

    private void UpdateWeaponUsedState(int index, bool state)
    {
        if (index < 0 || index >= slots.Length)
            return;
        if (slots[index] is UI_WeaponSlot weaponSlot)
        {
            weaponSlot.SetUseState(state);
        }
    }

    #endregion

    #region 映射设置与窗口间拖拽

    public void SetItem(int shortcutBarIndex, int bagIndex, BagData bagData)
    {
        if (shortcutBarIndex < 0 || shortcutBarIndex >= slots.Length || bagData == null || bagData.itemList == null) return;
        if (slots[shortcutBarIndex] != null)
            slots[shortcutBarIndex].Destroy();
        UI_SlotBase slot;
        int keyCode = shortcutBarIndex + 1;
        if (bagIndex < 0 || bagIndex >= bagData.itemList.Count || bagData.itemList[bagIndex] == null)
            slot = CreateEmptySlot(-1, keyCode);
        else
            slot = CreateItemSlot(bagIndex, bagData.itemList[bagIndex], keyCode);
        slots[shortcutBarIndex] = slot;
        slot.transform.SetSiblingIndex(shortcutBarIndex);
        RefreshWeaponState(bagData);
    }

    public int GetItemIndex(UI_SlotBase slotB)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == slotB)
            {
                return i;
            }
        }

        return -1;
    }

    private void OnInteriorDragItem(UI_SlotBase slotA, UI_SlotBase slotB)
    {
        if (slotA == null || slotB == null) return;
        if (slotB.ownerWindow == this)
        {
            int indexA = GetItemIndex(slotA);
            int indexB = GetItemIndex(slotB);
            if (indexA < 0 || indexB < 0) return;
            NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_ShortcutBarSwapItem, new C_S_ShortcutBarSwapItem{shortcutBarIndexA = indexA, shortcutBarIndexB = indexB, });
        }
        //快捷栏中的格子一刀背包中意味着取消这个快捷栏
        else if (slotB.ownerWindow is UI_BagWindow)
        {
            int indexA = GetItemIndex(slotA);
            if (indexA < 0) return;
            NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_ShortcutBarSetItem, new C_S_ShortcutBarSetItem{shortcutBarIndex = indexA, bagIndex = -1});
        }
    }

    #endregion

}
