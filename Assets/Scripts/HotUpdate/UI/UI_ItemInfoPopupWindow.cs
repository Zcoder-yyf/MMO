using JKFrame;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 物品悬停详情：把提示窗约束在Canvas范围内，并从配置展示名称、类型、描述和价格。
/// </summary>
public class UI_ItemInfoPopupWindow : UI_WindowBase
{
    [SerializeField]
    private Image iconImage;
    [SerializeField]
    private Text nameText;
    [SerializeField]
    private Text typeText;
    [SerializeField]
    private Text descriptionText;
    [SerializeField]
    private Text priceText;
    private ItemConfigBase currentItemConfig;
    private RectTransform rectTransform => ((RectTransform)transform);
    public override void Init()
    {
        base.Init();
    }

    public void Show(Vector3 uiWorldPosition, float topOffset, ItemConfigBase itemConfig)
    {
        currentItemConfig = itemConfig;
        // 位置计算
        Vector2 windowSize = rectTransform.rect.size;
        transform.position = uiWorldPosition;
        Vector3 uiPos = rectTransform.anchoredPosition;
        uiPos.y += topOffset;
        RectTransform parentRect = transform.parent as RectTransform;
        Vector2 canvasSize = parentRect != null ? parentRect.rect.size : ClientGlobal.canvasSize;
        Vector2 posXRange = new Vector2(canvasSize.x / -2 + windowSize.x / 2, canvasSize.x / 2 - windowSize.x / 2);
        Vector2 posYRange = new Vector2(canvasSize.y / -2 + windowSize.y / 2, canvasSize.y / 2 - windowSize.y / 2);
        uiPos.x = Mathf.Clamp(uiPos.x, posXRange.x, posXRange.y);
        uiPos.y = Mathf.Clamp(uiPos.y, posYRange.x, posYRange.y);
        rectTransform.anchoredPosition = uiPos;
        OnUpdateLanguage(LocalizationSystem.LanguageType);
    }

    protected override void OnUpdateLanguage(LanguageType languageType)
    {
        if (currentItemConfig == null) return;
        iconImage.sprite = currentItemConfig.icon;
        nameText.text = currentItemConfig.GetName(languageType);
        typeText.text = currentItemConfig.GetType(languageType);
        descriptionText.text = currentItemConfig.GetDescription(languageType);
        priceText.text = currentItemConfig.price.ToString();
    }

    public override void OnClose()
    {
        currentItemConfig = null;
        base.OnClose();
    }
}
