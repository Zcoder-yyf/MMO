using JKFrame;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 游戏内暂停菜单入口：继续游戏、打开设置、返回登录场景或退出程序。
/// </summary>
public class UI_GamePopupWindow : UI_CustomWindowBase
{
    [SerializeField]
    private Button BtnContinue;
    [SerializeField]
    private Button BtnSetting;
    [SerializeField]
    private Button BtnBack;
    [SerializeField]
    private Button BtnQuit;
    public override void Init()
    {
        base.Init();
        BtnContinue.onClick.AddListener(() =>
        {
            UISystem.Close<UI_GamePopupWindow>();
        });
        BtnSetting.onClick.AddListener(() =>
        {
            UISystem.Show<UI_GameSettingsWindow>();
        });
        BtnBack.onClick.AddListener(() =>
        {
            NetManager.Instance.StopClient();
            ClientGlobal.Instance.EnterLoginScene();
        });
        BtnQuit.onClick.AddListener(() =>
        {
            Application.Quit();
        });
    }
}
