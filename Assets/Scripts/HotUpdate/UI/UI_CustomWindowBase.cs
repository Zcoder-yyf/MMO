using JKFrame;
using UnityEngine;

public class UI_CustomWindowBase : UI_WindowBase
{
    [SerializeField] private bool activeMouse = true;
    private static bool oldMouseLockState;

    /// <summary>
    /// 打开窗口时，先记住鼠标原来的状态，
    /// 再把鼠标调整成能操作窗口的状态。
    /// </summary>
    public override void OnShow()
    {
        base.OnShow();
        oldMouseLockState = ClientGlobal.Instance.ActiveMouse;
        ClientGlobal.Instance.ActiveMouse = activeMouse;
    }

    /// <summary>
    /// 退出的时候恢复旧状态
    /// </summary>
    public override void OnClose()
    {
        base.OnClose();
        ClientGlobal.Instance.ActiveMouse = oldMouseLockState;
    }
}