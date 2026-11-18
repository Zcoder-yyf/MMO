using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 材料格子表现：显示图标和堆叠数量，也用于合成区域展示材料满足情况。
/// </summary>
public class UI_MaterialSlot : UI_SlotBase<MaterialData, MaterialConfig>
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
