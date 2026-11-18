using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 连接管理分部：维护会话索引、切换连接阶段，并负责存档与断线清理。
/// </summary>
public partial class ClientsManager : SingletonMono<ClientsManager>
{
    #region 连接索引与业务初始化

    //客户端状态字典
    public Dictionary<ClientState, HashSet<Client>> clientStateDic;
    //按连接编号找到客户端记录
    public Dictionary<ulong, Client> clientIdDic;
    //按账号找到当前登录的连接
    private Dictionary<string, ulong> accountDic;
    private bool initialized;
    public void Init()
    {
        if (initialized)
            return;
        initialized = true;
        clientStateDic = new Dictionary<ClientState, HashSet<Client>>()
        {{ClientState.Connected, new HashSet<Client>(100)}, {ClientState.Logined, new HashSet<Client>(100)}, {ClientState.Gaming, new HashSet<Client>(100)}, };
        clientIdDic = new Dictionary<ulong, Client>(100);
        accountDic = new Dictionary<string, ulong>(100);
        //登记连接成功后的处理方法
        NetManager.Instance.OnClientConnectedCallback += OnClientConneted;
        //登记连接断开后的处理方法
        NetManager.Instance.OnClientDisconnectCallback += OnClientNetCodeDisconneted;
        InitLoginSystem();
        InitChatSystem();
        InitItemSystem();
        InitTaskSystem();
    }

    #endregion

    #region 会话状态迁移与连接登记

    private void SetClientState(ulong clientId, ClientState newState)
    {
        if (clientIdDic.TryGetValue(clientId, out Client client))
        {
            clientStateDic[client.clientState].Remove(client);
            clientStateDic[newState].Add(client);
            client.clientState = newState;
        }
    }

    //连接成功
    private void OnClientConneted(ulong clientId)
    {
        if (clientIdDic.ContainsKey(clientId))
            return;
        Client client = ResSystem.GetOrNew<Client>();
        client.clientId = clientId;
        client.playerData = null;
        client.playerController = null;
        client.clientState = ClientState.Connected;
        clientIdDic.Add(clientId, client);
        SetClientState(clientId, ClientState.Connected);
    }

    #endregion

    #region 角色快照保存与断线收尾

    //客户端退出
    public bool SaveClientData(Client client)
    {
        if (client == null || client.playerData == null)
            return false;
        try
        {
            // 角色仍存在时，先把运行时状态回填到玩家档案，再保存整份玩家文档。
            if (client.playerController != null)
            {
                CharacterData character = client.playerData.characterData;
                if (character == null)
                    client.playerData.characterData = character = new CharacterData();
                character.position = client.playerController.transform.position;
                character.rotation_Y = client.playerController.transform.eulerAngles.y;
                character.hp = client.playerController.mainController.currentHp.Value;
                BagData bag = client.playerData.bagData;
                character.usedWeaponName = bag != null && bag.CheckBagIndexRange(bag.usedWeaponIndex) && bag.itemList[bag.usedWeaponIndex] is WeaponData weapon ? weapon.id : string.Empty;
            }

            DatabaseManager.Instance.SavePlayerData(client.playerData);
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("保存玩家数据失败：" + exception.Message);
            return false;
        }
    }

    private void OnClientNetCodeDisconneted(ulong clientId)
    {
        if (clientIdDic.Remove(clientId, out Client client))
        {
            // 释放角色和清空引用前尝试保存，保证仍能读取角色当前位置与生命值。
            SaveClientData(client);
            clientStateDic[client.clientState].Remove(client);
            if (client.playerData != null)
                RemoveAccountOwner(client.playerData.name, clientId);
            if (client.playerController != null)
                NetManager.Instance.DestroyObject(client.playerController.mainController.NetworkObject);
            client.playerData = null;
            client.playerController = null;
            client.OnDestroy();
        }
    }

    private void RemoveAccountOwner(string name, ulong clientId)
    {
        if (!string.IsNullOrEmpty(name) && accountDic.TryGetValue(name, out ulong owner) && owner == clientId)
            accountDic.Remove(name);
    }

    private void OnDestroy()
    {
        if (!initialized)
            return;
        if (NetManager.Instance != null)
        {
            NetManager.Instance.OnClientConnectedCallback -= OnClientConneted;
            NetManager.Instance.OnClientDisconnectCallback -= OnClientNetCodeDisconneted;
        }

        if (NetMessageManager.Instance != null)
            NetMessageManager.Instance.UnRegisterMessageCallbacks(this);
    }

    private void OnApplicationQuit()
    {
        if (clientIdDic == null)
            return;
        foreach (Client client in clientIdDic.Values)
            if (client.playerData != null)
                SaveClientData(client);
    }

    #endregion

}
