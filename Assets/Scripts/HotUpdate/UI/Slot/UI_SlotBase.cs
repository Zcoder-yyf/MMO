using JKFrame;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public abstract class UI_SlotBase : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] protected Image frameImage;
    [SerializeField] protected Sprite normalFrame;
    [SerializeField] protected Sprite selectedFrame;

    public virtual void Init()
    {
        OnPointerExit(null);
    }
    public virtual void OnPointerEnter(PointerEventData eventData)
    {
        frameImage.sprite = normalFrame;
    }

    public virtual void OnPointerExit(PointerEventData eventData)
    {
        frameImage.sprite = selectedFrame;
    }

    public virtual void Destroy()
    {
        this.GameObjectPushPool();
    }
}

public abstract class UI_SlotBase<D, C> : UI_SlotBase where D : ItemDataBase where C : ItemConfigBase
{
    [SerializeField] protected Image iconImage;
    protected D itemData;
    protected C itemConfig;

    public virtual void Init(ItemDataBase data, ItemConfigBase config)
    {
        base.Init();
        this.itemData = (D)data;
        this.itemConfig = (C)config;
    }

    public override void Destroy()
    {
        base.Destroy();
        itemData = null;
        itemConfig = null;
    }
}
