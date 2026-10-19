using System.Collections;
using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class UI_RegisterWindow : UI_CustomWindowBase
{
   [SerializeField] private Button BtnClose;
   [SerializeField] private Button BtnSubmit;
   [SerializeField] private Button BtnLogin;

   [SerializeField] private InputField nameInputField;
   [SerializeField] private InputField passwordInputField;
   [SerializeField] private InputField rePasswordInputField;


   public override void Init()
   {
       BtnClose.onClick.AddListener(() =>
       {
           UISystem.Close<UI_RegisterWindow>();
       });
       
       BtnSubmit.onClick.AddListener(() =>
       {
           BtnSubmit.interactable = false;

           NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_Register, 
               new C_S_Register
           {
               accountInfo = new AccountInfo
               {
                   playerName = nameInputField.text,
                   password = passwordInputField.text
               }
           });

       });
       
       BtnLogin.onClick.AddListener(() =>
       {
           UISystem.Close<UI_RegisterWindow>();
           UISystem.Show<UI_LoginWindow>();
       });
       
       
       nameInputField.onValueChanged.AddListener(OnInputFieldValueChanged);
       passwordInputField.onValueChanged.AddListener(OnInputFieldValueChanged);
       rePasswordInputField.onValueChanged.AddListener(OnInputFieldValueChanged);
   }

   private void OnInputFieldValueChanged(string arg0)
   {
       BtnSubmit.interactable = AccountFormatUtility.CheckName(nameInputField.text) &&
                                AccountFormatUtility.CheckPassword(passwordInputField.text) &&
                                passwordInputField.text == rePasswordInputField.text;
       
       
   }
   
   

   private void OnS_C_Register(ulong clientId, INetworkSerializable serializable)
   {
       S_C_Register netMessage = (S_C_Register)serializable;
       if (netMessage.errorCode == ErrorCode.None)
       {
           UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey("注册已成功", Color.green);
       }
       else
       {
           UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey(netMessage.errorCode.ToString(), Color.red);
       }

       BtnSubmit.interactable = true;
   }

   public override void OnShow()
   {
       base.OnShow();
       BtnSubmit.interactable = false;
       passwordInputField.text = "";
       rePasswordInputField.text = "";
       NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_Register, OnS_C_Register);
   }
   
   public override void OnClose()
   {
       base.OnClose();
       NetMessageManager.Instance.UnRegisterMessageCallback(MessageType.S_C_Register, OnS_C_Register);
   }
   
   
}
