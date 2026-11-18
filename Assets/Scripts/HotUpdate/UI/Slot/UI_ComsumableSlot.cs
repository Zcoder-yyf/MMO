using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 消耗品格子表现：沿用通用图标和交互逻辑，补充可变颜色的堆叠数量。
/// </summary>
public class UI_ComsumableSlot : UI_SlotBase<ConsumableData, ConsumableConfig>
{
    [SerializeField]
    private Text countText;
    public override void OnInit()
    {
        base.OnInit();
        SetCount();
    }

    public void SetCount()
    {
        countText.text = itemData.count.ToString();
        SetCount(itemData.count.ToString(), Color.white);
    }

    public override void SetCount(string countString, Color color)
    {
        countText.text = countString;
        countText.color = color;
    }
}
