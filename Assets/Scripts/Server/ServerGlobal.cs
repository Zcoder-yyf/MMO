using System;
using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 常驻服务端上下文：保存配置与实体控制器映射，在游戏场景就绪后创建服务端场景管理对象。
/// </summary>
public class ServerGlobal : SingletonMono<ServerGlobal>
{
    [SerializeField]
    private ServerConfig serverConfig;
    public ServerConfig ServerConfig { get => serverConfig; }

    public LayerMask PlayerLayerMask { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        // 先绑定实体的服务端控制器类型，后续生成网络实体时才能注入正确一侧。
        InitNetworkSideControllerType();
        PlayerLayerMask = LayerMask.GetMask("Player");
        DontDestroyOnLoad(gameObject);
        EventSystem.AddTypeEventListener<GameSceneLaunchEvent>(OnGameSceneLaunchEvent);
    }

    private void OnGameSceneLaunchEvent(GameSceneLaunchEvent @event)
    {
        ServerResSystem.InstantiateServerOnGameScene();
    }

    private void InitNetworkSideControllerType()
    {
        NetworkEntityBase.sideControllerTypeDic = new Dictionary<Type, Type>()
        {{typeof(PlayerController), typeof(PlayerServerController)}, {typeof(MonsterController), typeof(MonsterServerController)}, {typeof(BulletController), typeof(BulletServerController)}, };
    }
}
