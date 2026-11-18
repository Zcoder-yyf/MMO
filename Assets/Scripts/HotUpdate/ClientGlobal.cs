using System;
using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AddressableAssets;

/// <summary>
/// 跨场景的客户端入口：加载本地设置，注册窗口与表现控制器，并协调登录和游戏场景。
/// </summary>
public class ClientGlobal : SingletonMono<ClientGlobal>
{
    [SerializeField]
    private ClientGlobalConfig config;
    public ClientGlobalConfig Config => config;
    public GameSetting gameSetting { get; private set; }

    public GameBasicSetting basicSetting { get; private set; }

    public static Vector2 canvasSize = new Vector2(Screen.width, Screen.height);
    private bool activeMouse;
    private bool manualMouseState;
    private bool mouseStateBeforeWindows;
    private bool manualMouseOverride;
    private bool enteringLoginScene;
    private readonly List<WindowMouseRequest> windowMouseRequests = new List<WindowMouseRequest>();
    public string RememberedPassword { get; private set; }

    private sealed class WindowMouseRequest
    {
        public UnityEngine.Object owner;
        public bool active;
        public bool constrain;
    }

    // 鼠标状态变化同时通知本地玩家和相机，用于切换界面操作与角色控制。
    public bool ActiveMouse
    {
        get => activeMouse;
        set
        {
            manualMouseState = value;
            manualMouseOverride = true;
            ResolveMouseState();
        }
    }

    public void SetWindowMouseRequest(UnityEngine.Object owner, bool active, bool constrain)
    {
        if (owner == null)
            return;
        // 常驻聊天等被动窗口不占用鼠标；强制为 false 的窗口仍参与仲裁。
        if (!active && !constrain)
        {
            RemoveWindowMouseRequest(owner);
            return;
        }

        WindowMouseRequest existing = windowMouseRequests.Find(request => request.owner == owner);
        if (existing != null && existing.active == active && existing.constrain == constrain)
            return;
        if (windowMouseRequests.Count == 0)
            mouseStateBeforeWindows = manualMouseState;
        if (existing != null)
            windowMouseRequests.Remove(existing);
        windowMouseRequests.Add(new WindowMouseRequest{owner = owner, active = active, constrain = constrain});
        manualMouseOverride = false;
        ResolveMouseState();
    }

    public void RemoveWindowMouseRequest(UnityEngine.Object owner)
    {
        int removed = windowMouseRequests.RemoveAll(request => ReferenceEquals(request.owner, owner) || request.owner == null);
        if (removed == 0)
            return;
        manualMouseOverride = false;
        if (windowMouseRequests.Count == 0)
            manualMouseState = mouseStateBeforeWindows;
        ResolveMouseState();
    }

    private void ResolveMouseState()
    {
        bool resolved = manualMouseState;
        WindowMouseRequest forced = windowMouseRequests.FindLast(request => request.owner != null && request.constrain);
        if (forced != null)
            resolved = forced.active;
        else if (!manualMouseOverride && windowMouseRequests.Count > 0)
            resolved = windowMouseRequests[windowMouseRequests.Count - 1].active;
        bool changed = activeMouse != resolved;
        activeMouse = resolved;
        Cursor.lockState = resolved ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = resolved;
        if (changed)
            EventSystem.TypeEventTrigger(new MouseActiveStateChangedEvent{activeState = resolved});
    }

    private void ResetWindowMouseRequests(bool active)
    {
        windowMouseRequests.Clear();
        manualMouseState = active;
        manualMouseOverride = false;
        ResolveMouseState();
    }

    #region 启动、窗口与实体表现注册

    protected override void Awake()
    {
        base.Awake();
        DontDestroyOnLoad(gameObject);
        LoadGameSetting();
        // 在创建网络管理器前准备自定义网络变量的序列化与相等性委托。
        NetworkVaribaleSerializationBinder.Init();
        InitWindowData();
        InitNetworkSideControllerType();
        LocalizationSystem.GlobalConfig = ResSystem.LoadAsset<LocalizationConfig>("GlobalLocalizationConfig");
        ResSystem.InstantiateGameObject<NetManager>("NetworkManager").FirstInit();
        NetManager.Instance.OnClientDisconnectCallback += OnNetworkDisconnected;
        EventSystem.AddTypeEventListener<GameSceneLaunchEvent>(OnGameSceneLaunchEvent);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.S_C_Disconnet, OnDisconnet);
        JKLog.Succeed("InitClient");
        EnterLoginScene();
    }

    private void Update()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "GameScene" || PlayerManager.Instance.localPlayer == null)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ActiveMouse = !ActiveMouse;
            if (!ActiveMouse)
            {
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            }
        }
    }

    private void InitWindowData()
    {
        UISystem.AddUIWindowData<UI_MainMenuWindow>(new UIWindowData(false, nameof(UI_MainMenuWindow), 0));
        UISystem.AddUIWindowData<UI_MessagePopupWindow>(new UIWindowData(true, nameof(UI_MessagePopupWindow), 4));
        UISystem.AddUIWindowData<UI_RegisterWindow>(new UIWindowData(false, nameof(UI_RegisterWindow), 1));
        UISystem.AddUIWindowData<UI_LoginWindow>(new UIWindowData(false, nameof(UI_LoginWindow), 1));
        UISystem.AddUIWindowData<UI_GamePopupWindow>(new UIWindowData(false, nameof(UI_GamePopupWindow), 3));
        UISystem.AddUIWindowData<UI_GameSettingsWindow>(new UIWindowData(false, nameof(UI_GameSettingsWindow), 3));
        UISystem.AddUIWindowData<UI_ChatWindow>(new UIWindowData(false, nameof(UI_ChatWindow), 2));
        UISystem.AddUIWindowData<UI_BagWindow>(new UIWindowData(true, nameof(UI_BagWindow), 2));
        UISystem.AddUIWindowData<UI_ItemInfoPopupWindow>(new UIWindowData(true, nameof(UI_ItemInfoPopupWindow), 2));
        UISystem.AddUIWindowData<UI_ShortcutBarWindow>(new UIWindowData(false, nameof(UI_ShortcutBarWindow), 2));
        UISystem.AddUIWindowData<UI_ShopWindow>(new UIWindowData(true, nameof(UI_ShopWindow), 2));
        UISystem.AddUIWindowData<UI_CraftWindow>(new UIWindowData(true, nameof(UI_CraftWindow), 2));
        UISystem.AddUIWindowData<UI_PlayerInfoWindow>(new UIWindowData(true, nameof(UI_PlayerInfoWindow), 1));
        UISystem.AddUIWindowData<UI_InterationMenuWindow>(new UIWindowData(true, nameof(UI_InterationMenuWindow), 2));
        UISystem.AddUIWindowData<UI_DialogWindow>(new UIWindowData(false, nameof(UI_DialogWindow), 3));
        UISystem.AddUIWindowData<UI_TaskWindow>(new UIWindowData(false, nameof(UI_TaskWindow), 2));
        UISystem.AddUIWindowData<UI_TaskGuiderWindow>(new UIWindowData(false, nameof(UI_TaskGuiderWindow), 2));
    }

    // 公共实体只认识接口；这里为客户端注入具体的玩家、怪物和子弹表现类型。
    private void InitNetworkSideControllerType()
    {
        NetworkEntityBase.sideControllerTypeDic = new Dictionary<Type, Type>()
        {{typeof(PlayerController), typeof(PlayerClientController)}, {typeof(MonsterController), typeof(MonsterClientController)}, {typeof(BulletController), typeof(BulletClientController)}, };
    }

    private void OnGameSceneLaunchEvent(GameSceneLaunchEvent @event)
    {
        ResSystem.InstantiateGameObject("ClientOnGameScene");
    }

    #endregion

    #region 本地设置的加载与保存

    public void SaveGameSetting()
    {
        // 不再把明文密码写入本地设置；同一进程内回填由独立内存属性提供。
        gameSetting.rememberPassword = string.Empty;
        SaveSystem.SaveSetting(gameSetting);
    }

    private void LoadGameSetting()
    {
        gameSetting = SaveSystem.LoadSetting<GameSetting>();
        basicSetting = SaveSystem.LoadSetting<GameBasicSetting>();
        if (gameSetting == null)
        {
            gameSetting = new GameSetting();
            SaveGameSetting();
        }

        if (basicSetting == null)
        {
            basicSetting = new GameBasicSetting();
            //根据设备的系统语言，选择游戏的默认语言
            basicSetting.languageType = Application.systemLanguage == SystemLanguage.ChineseSimplified ? LanguageType.SimplifiedChinese : LanguageType.English;
        }

        //应用语言
        LocalizationSystem.LanguageType = basicSetting.languageType;
        ClientGlobal.Instance.basicSetting.languageType = LocalizationSystem.LanguageType;
        //应用音乐音效设置
        AudioSystem.BGVolume = gameSetting.musicVolume;
        AudioSystem.EffectVolume = gameSetting.soundEffectVolume;
        SaveGameSetting();
    }

    public void SaveGameBasicSetting()
    {
        SaveSystem.SaveSetting(basicSetting);
    }

    // 记住账号选项写入本地设置，登录认证仍通过网络请求交由服务端处理。
    public void RememberAccount(string name, string password)
    {
        gameSetting.rememberPlayerName = name;
        RememberedPassword = password;
        SaveGameSetting();
    }

    public void ForgetAccount()
    {
        gameSetting.rememberPlayerName = string.Empty;
        RememberedPassword = string.Empty;
        SaveGameSetting();
    }

    #endregion

    #region 场景切换与断线回包

    public void EnterLoginScene()
    {
        if (enteringLoginScene || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "LoginScene")
            return;
        enteringLoginScene = true;
        try
        {
            UISystem.CloseAllWindow();
            ResetWindowMouseRequests(true);
            Addressables.LoadSceneAsync("LoginScene").WaitForCompletion();
        }
        finally
        {
            enteringLoginScene = false;
        }
    }

    public void EnterGameScene()
    {
        UISystem.CloseAllWindow();
        ResetWindowMouseRequests(false);
        SceneSystem.LoadScene("GameScene");
    }

    private void OnDisconnet(ulong clientId, INetworkSerializable serializable)
    {
        if (clientId != NetManager.ServerClientId || !(serializable is S_C_Disconnet message))
            return;
        if (message.errorCode != ErrorCode.None)
        {
            if (message.errorCode == ErrorCode.ServerError)
                UISystem.Show<UI_MessagePopupWindow>().ShowMessage(LocalizationSystem.LanguageType == LanguageType.SimplifiedChinese ? "服务暂不可用，请稍后重试。" : "Service is temporarily unavailable. Please try again later.", Color.red);
            else
                UISystem.Show<UI_MessagePopupWindow>().ShowMessageByLocalzaionKey(message.errorCode.ToString(), Color.red);
            bool hasLocalPlayer = PlayerManager.Instance != null && PlayerManager.Instance.localPlayer != null && PlayerManager.Instance.localPlayer.mainController.IsSpawned;
            if (message.errorCode == ErrorCode.AccountRepeatLogin || (message.errorCode == ErrorCode.ServerError && !hasLocalPlayer))
            {
                Invoke(nameof(EnterLoginScene), 1);
            }
        }
        else
        {
            EnterLoginScene();
        }
    }

    private void OnNetworkDisconnected(ulong clientId)
    {
        if (NetManager.Instance != null && !NetManager.Instance.IsServer && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "GameScene")
            EnterLoginScene();
    }

    private void OnDestroy()
    {
        CancelInvoke();
        EventSystem.RemoveTypeEventListener<GameSceneLaunchEvent>(OnGameSceneLaunchEvent);
        if (NetManager.Instance != null)
            NetManager.Instance.OnClientDisconnectCallback -= OnNetworkDisconnected;
        if (NetMessageManager.Instance != null)
            NetMessageManager.Instance.UnRegisterMessageCallbacks(this);
    }

    #endregion

}
