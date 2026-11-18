using JKFrame;
using UnityEngine;
using UnityEngine.UI;
using Sirenix.OdinInspector;

/// <summary>
/// 短时消息提示：支持本地化键和直接文本，并由Popup动画结束事件关闭窗口。
/// </summary>
public class UI_MessagePopupWindow : UI_WindowBase
{
    [SerializeField]
    private Text messageText;
    [SerializeField]
    private Image bglineImage;
    [SerializeField]
    private Image iconImage;
    [SerializeField]
    private new Animation animation;
    public void ShowMessageByLocalzaionKey(string localzationKey, Color color)
    {
        LocalizationStringData data = LocalizationSystem.GetContent<LocalizationStringData>(localzationKey, LocalizationSystem.LanguageType);
        string message = data == null ? localzationKey : data.content;
        ShowMessage(message, color);
    }

    public void ShowMessage(string message, Color color)
    {
        messageText.text = message;
        messageText.color = color;
        bglineImage.color = color;
        iconImage.color = color;
        animation.Play("Popup");
    }

    #region 动画事件

    private void OnPopupEnd()
    {
        animation.Stop();
        UISystem.Close<UI_MessagePopupWindow>();
    }

    #endregion

}
