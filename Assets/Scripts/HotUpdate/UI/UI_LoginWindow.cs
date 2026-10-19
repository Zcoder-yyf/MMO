using JKFrame;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class UI_LoginWindow : UI_CustomWindowBase
{
    [SerializeField] private Button BtnClose;
    [SerializeField] private Button BtnSubmit;
    [SerializeField] private Button BtnRegister;

    [SerializeField] private InputField nameInputField;
    [SerializeField] private InputField passwordInputField;
    [SerializeField] private Toggle RememberAccountToggle;
    public override void Init()
    {
        BtnClose.onClick.AddListener(() =>
        {
            UISystem.Close<UI_LoginWindow>();
        });
        
        BtnRegister.onClick.AddListener(() =>
        {
            UISystem.Close<UI_LoginWindow>();
            UISystem.Show<UI_RegisterWindow>();
        });
        
        BtnSubmit.onClick.AddListener(() =>
        {
            if (RememberAccountToggle.isOn)
            {
                ClientGlobal.Instance.RememberAccount(nameInputField.text, passwordInputField.text);
            }
            
            NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_Login, new C_S_Login
            {
                accountInfo = new AccountInfo
                {
                    playerName = nameInputField.text,
                    password = passwordInputField.text
                }
            });
        });
        
        nameInputField.onValueChanged.AddListener(OnInputFieldValueChanged);
        passwordInputField.onValueChanged.AddListener(OnInputFieldValueChanged);
    }
    
    private void OnS_C_Login(ulong clientId, INetworkSerializable serializable)
    {
        BtnSubmit.interactable = true;
        S_C_Login netMessage = (S_C_Login)serializable;

        if (netMessage.errorCode == ErrorCode.None)
        {
            ClientGlobal.Instance.EnterGameScene();
        }
        else
        {
            UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey(netMessage.errorCode.ToString(), Color.red);
        }
    }
    
    private void OnInputFieldValueChanged(string arg0)
    {
        BtnSubmit.interactable = AccountFormatUtility.CheckName(nameInputField.text) &&
                                 AccountFormatUtility.CheckPassword(passwordInputField.text);
    }
    
    public override void OnShow()
    {
        base.OnShow();
        BtnSubmit.interactable = false;

        GameSetting gameSetting = ClientGlobal.Instance.gameSetting;
        nameInputField.text = gameSetting.rememberPlayerName != null ? gameSetting.rememberPlayerName : "";
        passwordInputField.text = gameSetting.rememberPassword != null ? gameSetting.rememberPassword : "";
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_Login, OnS_C_Login);
    
    }
    
    public override void OnClose()
    {
        base.OnClose();
        NetMessageManager.Instance.UnRegisterMessageCallback(MessageType.S_C_Login, OnS_C_Login);
    }
}
