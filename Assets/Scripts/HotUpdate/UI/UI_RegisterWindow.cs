using System.Collections;
using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 注册窗口：校验账号和两次输入，提交注册请求，并在显示期间监听服务端结果。
/// </summary>
public class UI_RegisterWindow : UI_CustomWindowBase
{
    [SerializeField]
    private Button BtnClose;
    [SerializeField]
    private Button BtnSubmit;
    [SerializeField]
    private Button BtnLogin;
    [SerializeField]
    private InputField nameInputField;
    [SerializeField]
    private InputField passwordInputField;
    [SerializeField]
    private InputField rePasswordInputField;
    private bool listenerRegistered;
    private bool submitPending;
    private float submitDeadline;
    private const float SubmitTimeout = 15f;
    // 实例初始化时绑定控件；请求发出后禁用提交，收到结果后恢复操作。
    public override void Init()
    {
        BtnClose.onClick.AddListener(() =>
        {
            UISystem.Close<UI_RegisterWindow>();
        });
        BtnSubmit.onClick.AddListener(() =>
        {
            if (submitPending || !BtnSubmit.interactable) return;
            if (NetManager.Instance == null || !NetManager.Instance.IsConnectedClient)
            {
                ShowRequestFailure();
                return;
            }
            submitPending = true;
            submitDeadline = Time.unscaledTime + SubmitTimeout;
            BtnSubmit.interactable = false;
            try
            {
                NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_Register, new C_S_Register{accountInfo = new AccountInfo{playerName = nameInputField.text, password = passwordInputField.text}});
            }
            catch (System.Exception)
            {
                submitPending = false;
                OnInputFieldValueChanged(null);
                ShowRequestFailure();
            }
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
        BtnSubmit.interactable = !submitPending && AccountFormatUtility.CheckName(nameInputField.text) && AccountFormatUtility.CheckPassword(passwordInputField.text) && passwordInputField.text == rePasswordInputField.text;
    }

    private void OnS_C_Register(ulong clientId, INetworkSerializable serializable)
    {
        if (clientId != NetManager.ServerClientId || !(serializable is S_C_Register netMessage)) return;
        submitPending = false;
        OnInputFieldValueChanged(null);
        if (netMessage.errorCode == ErrorCode.None)
        {
            UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey("注册已成功", Color.green);
        }
        else if (netMessage.errorCode == ErrorCode.ServerError)
        {
            ShowRequestFailure();
        }
        else
        {
            UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey(netMessage.errorCode.ToString(), Color.red);
        }

    }

    // 重新打开时清理输入状态，并按窗口显示周期注册、注销注册结果回调。
    public override void OnShow()
    {
        base.OnShow();
        if (listenerRegistered) return;
        submitPending = false;
        BtnSubmit.interactable = false;
        passwordInputField.text = "";
        rePasswordInputField.text = "";
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_Register, OnS_C_Register);
        listenerRegistered = true;
        OnInputFieldValueChanged(null);
    }

    public override void OnClose()
    {
        CleanupRequest();
        base.OnClose();
    }

    protected override void Update()
    {
        base.Update();
        if (!submitPending || Time.unscaledTime < submitDeadline) return;
        submitPending = false;
        OnInputFieldValueChanged(null);
        ShowRequestFailure(true);
    }

    protected override void OnDisable()
    {
        CleanupRequest();
        base.OnDisable();
    }

    protected override void OnDestroy()
    {
        CleanupRequest();
        base.OnDestroy();
    }

    private void CleanupRequest()
    {
        submitPending = false;
        if (!listenerRegistered) return;
        NetMessageManager.Instance.UnRegisterMessageCallback(MessageType.S_C_Register, OnS_C_Register);
        listenerRegistered = false;
    }
}
