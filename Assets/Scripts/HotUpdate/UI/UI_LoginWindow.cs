using JKFrame;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 登录窗口：绑定输入与提交操作，回填记住的账号，并在显示期间接收登录结果。
/// </summary>
public class UI_LoginWindow : UI_CustomWindowBase
{
    [SerializeField]
    private Button BtnClose;
    [SerializeField]
    private Button BtnSubmit;
    [SerializeField]
    private Button BtnRegister;
    [SerializeField]
    private InputField nameInputField;
    [SerializeField]
    private InputField passwordInputField;
    [SerializeField]
    private Toggle RememberAccountToggle;
    private bool listenerRegistered;
    private bool submitPending;
    private float submitDeadline;
    private const float SubmitTimeout = 15f;
    // 按钮和输入框监听随窗口实例初始化一次；网络回调则按显示与关闭成对管理。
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
            if (submitPending || !BtnSubmit.interactable) return;
            if (NetManager.Instance == null || !NetManager.Instance.IsConnectedClient)
            {
                ShowRequestFailure();
                return;
            }
            if (RememberAccountToggle.isOn)
            {
                ClientGlobal.Instance.RememberAccount(nameInputField.text, passwordInputField.text);
            }
            else ClientGlobal.Instance.ForgetAccount();
            submitPending = true;
            submitDeadline = Time.unscaledTime + SubmitTimeout;
            OnInputFieldValueChanged(null);
            try
            {
                NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_Login, new C_S_Login{accountInfo = new AccountInfo{playerName = nameInputField.text, password = passwordInputField.text}});
            }
            catch (System.Exception)
            {
                submitPending = false;
                OnInputFieldValueChanged(null);
                ShowRequestFailure();
            }
        });
        nameInputField.onValueChanged.AddListener(OnInputFieldValueChanged);
        passwordInputField.onValueChanged.AddListener(OnInputFieldValueChanged);
    }

    private void OnS_C_Login(ulong clientId, INetworkSerializable serializable)
    {
        if (clientId != NetManager.ServerClientId || !(serializable is S_C_Login netMessage)) return;
        submitPending = false;
        OnInputFieldValueChanged(null);
        if (netMessage.errorCode == ErrorCode.None)
        {
            ClientGlobal.Instance.EnterGameScene();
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

    private void OnInputFieldValueChanged(string arg0)
    {
        BtnSubmit.interactable = !submitPending && AccountFormatUtility.CheckName(nameInputField.text) && AccountFormatUtility.CheckPassword(passwordInputField.text);
    }

    public override void OnShow()
    {
        base.OnShow();
        if (listenerRegistered) return;
        submitPending = false;
        BtnSubmit.interactable = false;
        GameSetting gameSetting = ClientGlobal.Instance.gameSetting;
        nameInputField.text = gameSetting.rememberPlayerName != null ? gameSetting.rememberPlayerName : "";
        passwordInputField.text = ClientGlobal.Instance.RememberedPassword ?? "";
        RememberAccountToggle.SetIsOnWithoutNotify(!string.IsNullOrEmpty(gameSetting.rememberPlayerName));
        // 仅当前打开的登录窗口处理登录回包，关闭时对应注销。
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_Login, OnS_C_Login);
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
        NetMessageManager.Instance.UnRegisterMessageCallback(MessageType.S_C_Login, OnS_C_Login);
        listenerRegistered = false;
    }
}
