using JKFrame;
using UnityEngine;

/// <summary>
/// 需要鼠标交互的窗口公共层：按窗口生命周期向全局层登记、释放鼠标状态请求。
/// </summary>
public class UI_CustomWindowBase : UI_WindowBase
{
    [SerializeField]
    private bool activeMouse = true;
    [SerializeField]
    private bool activeMouseConstraint = false;
    private bool mouseRequestRegistered;
    /// <summary>
    /// 全局层统一处理嵌套窗口、手动切换和强制请求；重复显示不会重复占用。
    /// </summary>
    public override void OnShow()
    {
        base.OnShow();
        if (ClientGlobal.Instance == null) return;
        ClientGlobal.Instance.SetWindowMouseRequest(this, activeMouse, activeMouseConstraint);
        mouseRequestRegistered = true;
    }

    protected virtual void Update()
    {
    }

    /// <summary>
    /// 仅释放自己的请求，实际状态由其它有效窗口和手动状态共同决定。
    /// </summary>
    public override void OnClose()
    {
        ReleaseMouseRequest();
        base.OnClose();
    }

    protected virtual void OnDisable()
    {
        ReleaseMouseRequest();
    }

    protected virtual void OnDestroy()
    {
        ReleaseMouseRequest();
        LocalizationSystem.UnregisterLanguageEvent(UpdateLanguageGeneralLogic);
    }

    private void ReleaseMouseRequest()
    {
        if (!mouseRequestRegistered) return;
        mouseRequestRegistered = false;
        if (ClientGlobal.Instance != null) ClientGlobal.Instance.RemoveWindowMouseRequest(this);
    }

    protected void ShowRequestFailure(bool timedOut = false)
    {
        bool chinese = LocalizationSystem.LanguageType == LanguageType.SimplifiedChinese;
        string message = timedOut
            ? (chinese ? "请求超时，请稍后重试。" : "Request timed out. Please try again.")
            : (chinese ? "服务暂不可用，请稍后重试。" : "Service is temporarily unavailable. Please try again later.");
        UISystem.Show<UI_MessagePopupWindow>().ShowMessage(message, Color.red);
    }
}
