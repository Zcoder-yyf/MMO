using System.Collections;
using System.Collections.Generic;
using JKFrame;
using UnityEngine;
using UnityEngine.UI;

public class UI_GamePopupWindow : UI_CustomWindowBase
{
    [SerializeField] private Button BtnContinue;
    [SerializeField] private Button BtnSetting;
    [SerializeField] private Button BtnBack;
    [SerializeField] private Button BtnQuit;
    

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
            NetMessageManager.Instance.SendMessageToServer<C_S_Disconnet>(
                MessageType.C_S_Disconnet, default);
        });
        
        BtnQuit.onClick.AddListener(() =>
        {
            Application.Quit();
        });
    }
}
