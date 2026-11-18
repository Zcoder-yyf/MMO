using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// 扩展 NGO 网络管理器，统一连接启动与使用对象池的网络预制体生成、回收。
/// </summary>
public class NetManager : NetworkManager
{
    //NetworkManager 负责管理网络连接、生成对象、消息路由等。这里把它包装一层，是为了方便扩展自己的方法。
    public static NetManager Instance { get; private set; }

    //UnityTransport 网络管理器 封装了IP 端口 连接管理
    public UnityTransport unityTransport { get; private set; }

    public NetMessageManager netMessageManager { get; private set; }

    //某个预制体 负责这个预制体的处理器
    private Dictionary<GameObject, NetworkPrefabInstanceHandler> prefabHandlerDic;

    #region 网络预制体处理器登记

    // 先注册项目网络预制体，再连接或生成对象；两端需使用一致的预制体注册资源。
    public void FirstInit()
    {
        if (prefabHandlerDic != null)
            return;
        Instance = this;
        NetworkVaribaleSerializationBinder.Init();
        unityTransport = GetComponent<UnityTransport>();
        netMessageManager = GetComponent<NetMessageManager>();
        prefabHandlerDic = new Dictionary<GameObject, NetworkPrefabInstanceHandler>(NetworkConfig.Prefabs.Prefabs.Count);
        foreach (NetworkPrefab item in NetworkConfig.Prefabs.Prefabs)
        {
            NetworkPrefabInstanceHandler handler = new NetworkPrefabInstanceHandler(item.Prefab);
            // 保存到我们自己的字典，方便后面主动调用
            prefabHandlerDic.Add(item.Prefab, handler);
            // 登记给 Netcode，让它使用这个处理器创建和回收实例
            PrefabHandler.AddHandler(item.Prefab, handler);
        }
    }

    #endregion

    #region 连接生命周期

    //启动客户端方法
    public bool InitClient()
    {
        if (IsListening)
            return IsClient;
        bool result = StartClient();
        if (result)
            netMessageManager.Init();
        return result;
    }

    public void StopClient()
    {
        netMessageManager.UnInit();
        Shutdown();
    }

    //启动服务端方法
    public void InitServer()
    {
        if (IsListening && IsServer)
            return;
        if (!StartServer())
            throw new System.InvalidOperationException("游戏服务端启动失败，请检查端口占用与配置。");
        netMessageManager.Init();
    }

    #endregion

    #region 网络对象取出与回收

    public bool HasSpawnHandler(GameObject prefab)
    {
        return prefab != null && prefabHandlerDic != null && prefabHandlerDic.ContainsKey(prefab);
    }

    //生成网络对象的方法
    public T SpawnObject<T>(ulong clientID, GameObject prefab, Vector3 positon, Quaternion rotation)
        where T : INetworkController
    {
        if (prefab == null)
            throw new System.ArgumentNullException(nameof(prefab), "SpawnObject 的网络预制体为空，请检查调用方的资源引用。");
        if (prefabHandlerDic == null)
            throw new System.InvalidOperationException("NetManager.FirstInit 尚未完成，无法生成网络对象。");
        if (!prefabHandlerDic.TryGetValue(prefab, out NetworkPrefabInstanceHandler handler))
            throw new System.InvalidOperationException($"网络预制体 {prefab.name} 没有注册生成处理器，请检查 NetworkManager 的预制体列表。");
        // 此处只取得并初始化实例；调用方填好业务数据后再执行相应的网络 Spawn。
        NetworkObject networkObject = handler.Instantiate(clientID, positon, rotation);
        T controller = networkObject.GetComponent<T>();
        networkObject.transform.position = positon;
        return controller;
    }

    public void DestroyObject(NetworkObject networkObject)
    {
        if (networkObject.IsSpawned)
        {
            networkObject.Despawn();
        }
        else
        {
            networkObject.GameObjectPushPool();
        }
    }

    #endregion

}
