using JKFrame;
using UnityEngine;

/// <summary>
/// 登录场景就绪后展示主菜单，后续登录、注册和设置由各窗口接管。
/// </summary>
public class LoginSceneManager : MonoBehaviour
{
    void Start()
    {
        UISystem.Show<UI_MainMenuWindow>();
    }
}
