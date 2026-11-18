using System;
using JKFrame;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 所有格子共有的功能
/// 边框 鼠标移入和移出
/// </summary>
public abstract class UI_SlotBase : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField]
    protected Image frameImage;
    [SerializeField]
    protected Sprite normalFrame;
    [SerializeField]
    protected Sprite selectedFrame;
    [SerializeField]
    protected Text keyCodeText; //快捷窗口中显示快捷键的
    public int dataIndex { get; private set; }

    protected Action<int> onUseAction;
    protected Action<PointerEventData.InputButton, int> onClickAction;
    protected static UI_SlotBase enteredSlot; //目前鼠标进入的格子
    protected Action<UI_SlotBase, UI_SlotBase> onDragToNewSlotAction; //从A拖拽到B
    public ItemWindow ownerWindow { get; private set; }

    public virtual void Init(ItemWindow ownerWindow, ItemDataBase data, ItemConfigBase config, int index, Action<int> onUseAction, Action<UI_SlotBase, UI_SlotBase> onDragToNewSlotAction, Action<PointerEventData.InputButton, int> onClickAction)
    {
        this.ownerWindow = ownerWindow;
        this.dataIndex = index;
        this.onUseAction = onUseAction; //保存“使用这个格子里的物品时，要执行什么方法”。这里先记下来，右键点击时再调用。
        this.onClickAction = onClickAction;
        this.onDragToNewSlotAction = onDragToNewSlotAction;
        SetFrameColor(Color.white);
        if (keyCodeText != null)
            keyCodeText.gameObject.SetActive(false);
        OnPointerExit(null);
        OnInit();
    }

    public virtual void OnInit()
    {
    }

    public virtual void SetShortcutKeyCode(int num)
    {
        keyCodeText.gameObject.SetActive(true);
        keyCodeText.text = num.ToString();
    }

    public virtual void OnPointerEnter(PointerEventData eventData)
    {
        frameImage.sprite = selectedFrame;
        enteredSlot = this;
    }

    public virtual void OnPointerExit(PointerEventData eventData)
    {
        if (frameImage != null) frameImage.sprite = normalFrame;
        if (enteredSlot == this) enteredSlot = null;
    }

    protected virtual void OnDisable()
    {
        if (enteredSlot == this) OnPointerExit(null);
    }

    public virtual void Destroy()
    {
        if (enteredSlot == this)
            enteredSlot = null;
        onUseAction = null;
        onClickAction = null;
        onDragToNewSlotAction = null;
        ownerWindow = null;
        dataIndex = -1;
        this.GameObjectPushPool();
    }

    public virtual void OnPointerClick(PointerEventData eventData)
    {
        onClickAction?.Invoke(eventData.button, dataIndex);
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            Use();
        }
    }

    public void Use()
    {
        onUseAction?.Invoke(dataIndex);
    }

    public void SetFrameColor(Color color)
    {
        frameImage.color = color;
    }

    public virtual void SetCount(string countString, Color color)
    {
    }
}

/// <summary>
/// 保存这个格子对应的物品数据和配置
/// </summary>
/// <typeparam name = "D"></typeparam>
/// <typeparam name = "C"></typeparam>
public abstract class UI_SlotBase<D, C> : UI_SlotBase, IBeginDragHandler, IDragHandler, IEndDragHandler where D : ItemDataBase where C : ItemConfigBase
{
    [SerializeField]
    protected Image iconImage;
    protected D itemData;
    protected C itemConfig;
    public override void Init(ItemWindow ownerWindow, ItemDataBase data, ItemConfigBase config, int dataIndex, Action<int> onUseAction, Action<UI_SlotBase, UI_SlotBase> onDragToNewSlotAction, Action<PointerEventData.InputButton, int> onClickAction)
    {
        itemData = (D)data;
        itemConfig = (C)config;
        base.Init(ownerWindow, data, config, dataIndex, onUseAction, onDragToNewSlotAction, onClickAction);
    }

    public override void OnInit()
    {
        iconImage.sprite = itemConfig.icon;
    }

    public override void Destroy()
    {
        // 先处理悬停和被临时移到DragLayer的图标，再让格子回池。
        OnPointerExit(null);
        RestoreIcon();
        itemData = null;
        itemConfig = null;
        base.Destroy();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        RestoreIcon();
    }

    private void RestoreIcon()
    {
        if (iconImage == null) return;
        iconImage.transform.SetParent(transform);
        iconImage.transform.SetAsFirstSibling();
        iconImage.transform.localPosition = Vector3.zero;
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (itemConfig != null)
        {
            RectTransform slotRect = (RectTransform)transform;
            float topOffset = slotRect.rect.height / 2f;
            UI_ItemInfoPopupWindow popup = UISystem.Show<UI_ItemInfoPopupWindow>();
            popup.Show(transform.position, topOffset, itemConfig);
        }
    }

    public override void OnPointerExit(PointerEventData eventData)
    {
        if (itemConfig != null && enteredSlot == this)
        {
            UISystem.Close<UI_ItemInfoPopupWindow>();
        }

        base.OnPointerExit(eventData);
    }

    #region 拖拽图标与窗口间交接

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (onDragToNewSlotAction == null)
            return;
        iconImage.transform.SetParent(UISystem.DragLayer);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (onDragToNewSlotAction == null)
            return;
        iconImage.transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (onDragToNewSlotAction == null)
            return;
        // 先恢复图标层级与位置，再由所属窗口决定这次拖拽是否需要发送网络请求。
        iconImage.transform.SetParent(transform);
        iconImage.transform.SetAsFirstSibling();
        iconImage.transform.localPosition = Vector3.zero;
        //对方格子是有意义的 而且不是自己
        if (enteredSlot != null && enteredSlot != this)
        {
            onDragToNewSlotAction?.Invoke(this, enteredSlot);
        }
    }

    #endregion

}
