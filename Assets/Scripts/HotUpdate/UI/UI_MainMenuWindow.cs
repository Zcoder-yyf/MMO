using JKFrame;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 登录场景主菜单：连接网络并进入登录、注册窗口，同时提供设置与退出入口。
/// </summary>
public class UI_MainMenuWindow : UI_CustomWindowBase
{
    [SerializeField]
    private Button BtnLogin;
    [SerializeField]
    private Button BtnRegister;
    [SerializeField]
    private Button BtnQuit;
    [SerializeField]
    private Button BtnSettings;
    public override void Init()
    {
        BtnLogin.onClick.AddListener(() =>
        {
            if (NetManager.Instance.IsConnectedClient || NetManager.Instance.InitClient())
            {
                UISystem.Show<UI_LoginWindow>();
            }
            else
            {
                UISystem.Show<UI_MessagePopupWindow>().ShowMessage("Net error", Color.red);
            }
        });
        BtnRegister.onClick.AddListener(() =>
        {
            if (NetManager.Instance.IsConnectedClient || NetManager.Instance.InitClient())
            {
                UISystem.Show<UI_RegisterWindow>();
            }
            else
            {
                UISystem.Show<UI_MessagePopupWindow>().ShowMessage("Net error", Color.red);
            }
        });
        BtnQuit.onClick.AddListener(() =>
        {
            Application.Quit();
        });
        BtnSettings.onClick.AddListener(() =>
        {
            UISystem.Show<UI_GameSettingsWindow>();
        });
    }
}
