using JKFrame;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 账号与角色会话分部：处理注册登录、同账号连接交接、角色入场及退出保存。
/// </summary>
public partial class ClientsManager : SingletonMono<ClientsManager>
{
    #region 消息注册与新账号建档

    public void InitLoginSystem()
    {
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_Register, OnClientRegister);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_Login, OnClientLogin);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_EnterGame, OnClientEnterGame);
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_Disconnet, OnClientDisConneted);
    }

    //申请注册
    private void OnClientRegister(ulong clientId, INetworkSerializable serializable)
    {
        if (clientIdDic == null || !clientIdDic.TryGetValue(clientId, out Client client) || client.clientState != ClientState.Connected || !(serializable is C_S_Register netMessage))
            return;
        AccountInfo accountInfo = netMessage.accountInfo;
        S_C_Register result = new S_C_Register()
        {errorCode = ErrorCode.None};
        //账号格式有误
        try
        {
            if (!AccountFormatUtility.CheckName(accountInfo.playerName) || !AccountFormatUtility.CheckPassword(accountInfo.password))
                result.errorCode = ErrorCode.AccountFormat;
            else if (DatabaseManager.Instance.GetPlayerData(accountInfo.playerName) != null)
                result.errorCode = ErrorCode.NameDuplication;
            else
                CreateDefaultPlayerData(accountInfo);
        }
        catch (MongoDB.Driver.MongoWriteException exception)when (exception.WriteError.Category == MongoDB.Driver.ServerErrorCategory.DuplicateKey)
        {
            result.errorCode = ErrorCode.NameDuplication;
        }
        catch (System.Exception exception)
        {
            Debug.LogError("注册未完成：" + exception.Message);
            result.errorCode = ErrorCode.ServerError;
        }

        //真正返回注册结果
        NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_Register, result, clientId);
    }

    public PlayerData CreateDefaultPlayerData(AccountInfo accountInfo)
    {
        PlayerData playerData = ResSystem.GetOrNew<PlayerData>();
        ServerConfig serverConfig = ServerResSystem.serverConfig;
        playerData.characterData = new CharacterData()
        {position = serverConfig.playerDefaultPosition, usedWeaponName = "Weapon_0", hp = serverConfig.playerMaxHp};
        playerData.name = accountInfo.playerName;
        playerData.password = PlayerPassword.Hash(accountInfo.password);
        // 新账号重新分配任务与背包容器，避免对象池复用带入上一份角色数据。
        playerData.taskDatas = new TaskDatas();
        playerData.bagData = new BagData();
        playerData.taskDatas.tasks.Add(new TaskData{taskConfigId = "Task_1"});
        playerData.taskDatas.tasks.Add(new TaskData{taskConfigId = "Task_6"});
        playerData.bagData.itemList[0] = new WeaponData{id = "Weapon_0"};
        playerData.bagData.itemList[1] = new ConsumableData{id = "Consumable_0", count = 2};
        playerData.bagData.itemList[2] = new MaterialData{id = "Material_0", count = 2};
        playerData.bagData.itemList[3] = new WeaponData{id = "Weapon_1"};
        playerData.bagData.shortcutBarIndes[0] = 0;
        playerData.bagData.coinCount = ServerResSystem.serverConfig.playerDefaultCoinCount;
        //正式插入数据库
        DatabaseManager.Instance.CreatePlayerData(playerData);
        return playerData;
    }

    #endregion

    #region 登录校验与同账号会话交接

    //申请登录
    private void OnClientLogin(ulong clientId, INetworkSerializable serializable)
    {
        if (clientIdDic == null || !clientIdDic.TryGetValue(clientId, out Client loginClient) || !(serializable is C_S_Login netMessage))
            return;
        AccountInfo accountInfo = netMessage.accountInfo;
        S_C_Login result = new S_C_Login()
        {errorCode = ErrorCode.None};
        try
        {
            if (loginClient.clientState != ClientState.Connected)
            {
                result.errorCode = ErrorCode.ServerError;
            }
            else if (!AccountFormatUtility.CheckName(accountInfo.playerName) || !AccountFormatUtility.CheckPassword(accountInfo.password))
            {
                result.errorCode = ErrorCode.AccountFormat;
            }
            else
            {
                //按账号查询玩家数据
                PlayerData playerData = DatabaseManager.Instance.GetPlayerData(accountInfo.playerName);
                //判断账号或密码是否错误
                if (playerData == null || !PlayerPassword.Verify(accountInfo.password, playerData.password, out _))
                {
                    //账号不存在，或者数据库中的密码和客户端发来的密码不一致。
                    result.errorCode = ErrorCode.NameOrPassword;
                }
                //检查这个账号是否已经登录
                else
                {
                    // 完成所有可能失败的存档准备后，才移交并清理旧连接。
                    Client previous = null;
                    if (accountDic.TryGetValue(accountInfo.playerName, out ulong previousId))
                        clientIdDic.TryGetValue(previousId, out previous);
                    if (previous != null && previous.playerData != null)
                    {
                        if (!SaveClientData(previous))
                            throw new System.InvalidOperationException("旧会话保存失败。");
                        playerData = previous.playerData;
                    }

                    NormalizePlayerData(playerData);
                    if (PlayerPassword.Verify(accountInfo.password, playerData.password, out bool upgrade) && upgrade)
                    {
                        string legacy = playerData.password;
                        playerData.password = PlayerPassword.Hash(accountInfo.password);
                        try
                        {
                            DatabaseManager.Instance.SavePlayerData(playerData);
                        }
                        catch
                        {
                            playerData.password = legacy;
                            throw;
                        }
                    }

                    //accountDic保存的是已经登录的用户名客户端
                    if (accountDic.TryGetValue(accountInfo.playerName, out ulong oldClientId))
                    {
                        NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_Disconnet, new S_C_Disconnet{errorCode = ErrorCode.AccountRepeatLogin}, oldClientId);
                        //取消旧客户端的登录状态
                        SetClientState(oldClientId, ClientState.Connected);
                        //找到旧客户端的完整记录
                        if (clientIdDic.TryGetValue(oldClientId, out Client oldClient))
                        {
                            // 先保留旧会话的最新内存状态，再把档案交给新的连接使用。
                            //清理旧角色
                            if (oldClient.playerController != null)
                            {
                                NetManager.Instance.DestroyObject(oldClient.playerController.mainController.NetworkObject);
                                oldClient.playerController = null;
                            }

                            //清空旧连接关联的玩家数据引用
                            oldClient.playerData = null;
                        }
                    }

                    accountDic[accountInfo.playerName] = clientId;
                    Client client = clientIdDic[clientId];
                    client.playerData = playerData;
                    if (client.playerData.bagData == null)
                    {
                        client.playerData.bagData = new BagData();
                    }

                    // 版本用于本次会话的缓存同步；重置版本不会清空已有物品或任务进度。
                    client.playerData.bagData.dataVersion = 0;
                    if (client.playerData.taskDatas == null)
                        client.playerData.taskDatas = new TaskDatas();
                    if (client.playerData.taskDatas.tasks == null)
                        client.playerData.taskDatas.tasks = new System.Collections.Generic.List<TaskData>();
                    client.playerData.taskDatas.dataVersion = 0;
                    SetClientState(clientId, ClientState.Logined);
                }
            }
        }
        catch (System.Exception exception)
        {
            Debug.LogError("登录未完成：" + exception.Message);
            result.errorCode = ErrorCode.ServerError;
        }

        NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_Login, result, clientId);
    }

    #endregion

    #region 角色入场、退出与复活位置

    //玩家进入游戏
    private void OnClientEnterGame(ulong clientID, INetworkSerializable arg2)
    {
        if (clientIdDic == null || !clientIdDic.TryGetValue(clientID, out Client client) || client.clientState != ClientState.Logined || client.playerData == null)
            return;
        PlayerServerController serverController = null;
        try
        {
            PlayerData playerData = client.playerData;
            NormalizePlayerData(playerData);
            CharacterData characterData = playerData.characterData;
            //生成角色网络对象
            serverController = NetManager.Instance.SpawnObject<PlayerServerController>(clientID, ServerResSystem.serverConfig.playerPrefab, characterData.position, Quaternion.Euler(0, characterData.rotation_Y, 0));
            serverController.mainController.playerName.Value = playerData.name;
            serverController.mainController.usedWeaponName.Value = playerData.characterData.usedWeaponName;
            serverController.mainController.currentHp.Value = playerData.characterData.hp;
            // 先建立角色关联，再检查现有背包是否已满足收集任务；存档时也需要该关联。
            client.playerController = serverController;
            SetClientState(clientID, ClientState.Gaming);
            serverController.mainController.NetworkObject.SpawnWithOwnership(clientID);
            if (!serverController.mainController.NetworkObject.IsNetworkVisibleTo(clientID))
                serverController.mainController.NetworkObject.NetworkShow(clientID);
            CheckAllCollectItemTask(client);
        }
        catch (System.Exception exception)
        {
            Debug.LogError("角色入场失败：" + exception.Message);
            if (serverController != null)
                NetManager.Instance.DestroyObject(serverController.mainController.NetworkObject);
            client.playerController = null;
            SetClientState(clientID, ClientState.Connected);
            RemoveAccountOwner(client.playerData.name, clientID);
            client.playerData = null;
            NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_Disconnet, new S_C_Disconnet{errorCode = ErrorCode.ServerError}, clientID);
        }
    }

    //客户端退出到开始场景
    private void OnClientDisConneted(ulong clientId, INetworkSerializable serializable)
    {
        if (!clientIdDic.TryGetValue(clientId, out Client client))
            return;
        if (client.playerData != null && !SaveClientData(client))
        {
            NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_Disconnet, new S_C_Disconnet{errorCode = ErrorCode.ServerError}, clientId);
            return;
        }

        SetClientState(clientId, ClientState.Connected);
        if (client.playerController != null)
        {
            NetManager.Instance.DestroyObject(client.playerController.mainController.NetworkObject);
            client.playerController = null;
        }

        if (client.playerData != null)
        {
            RemoveAccountOwner(client.playerData.name, clientId);
            client.playerData = null;
        }

        NetMessageManager.Instance.SendMessageToClient<S_C_Disconnet>(MessageType.S_C_Disconnet, default, clientId);
    }

    public void OnPlayerDie(PlayerServerController player)
    {
        ServerConfig config = ServerResSystem.serverConfig;
        player.mainController.currentHp.Value = Mathf.Clamp(config.playerRespawnHp, 1f, Mathf.Max(1f, config.playerMaxHp));
        player.inputData.moveDir = Vector3.zero;
        player.inputData.jump = false;
        player.inputData.attack = false;
        bool enabled = player.characterController.enabled;
        player.characterController.enabled = false;
        player.transform.position = config.playerDefaultPosition;
        player.characterController.enabled = enabled;
        Unity.Netcode.Components.NetworkTransform networkTransform = player.GetComponent<Unity.Netcode.Components.NetworkTransform>();
        if (networkTransform != null && player.mainController.IsSpawned)
            networkTransform.Teleport(player.transform.position, player.transform.rotation, player.transform.localScale);
        player.UpdateAOICoord();
    }

    private static void NormalizePlayerData(PlayerData data)
    {
        ServerConfig config = ServerResSystem.serverConfig;
        if (data.characterData == null)
            data.characterData = new CharacterData{position = config.playerDefaultPosition, hp = config.playerMaxHp};
        Vector3 position = data.characterData.position;
        if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z))
            data.characterData.position = config.playerDefaultPosition;
        if (!IsFinite(data.characterData.rotation_Y))
            data.characterData.rotation_Y = 0;
        if (float.IsNaN(data.characterData.hp) || float.IsInfinity(data.characterData.hp) || data.characterData.hp <= 0)
        {
            data.characterData.hp = Mathf.Clamp(config.playerRespawnHp, 1f, Mathf.Max(1f, config.playerMaxHp));
            data.characterData.position = config.playerDefaultPosition;
        }

        data.characterData.hp = Mathf.Min(data.characterData.hp, config.playerMaxHp);
        if (data.bagData == null)
            data.bagData = new BagData();
        BagData bag = data.bagData;
        if (bag.itemList == null)
            bag.itemList = new System.Collections.Generic.List<ItemDataBase>();
        while (bag.itemList.Count < BagData.itemCount)
            bag.itemList.Add(null);
        if (bag.itemList.Count > BagData.itemCount)
            throw new System.InvalidOperationException("背包格数异常，未改写原存档。");
        for (int i = 0; i < bag.itemList.Count; i++)
            if (bag.itemList[i] is StackableItemDataBase stack && stack.count <= 0)
                bag.itemList[i] = null;
        if (bag.shortcutBarIndes == null || bag.shortcutBarIndes.Length != GlobalUtility.itemShortcutBarCount)
        {
            int[] old = bag.shortcutBarIndes;
            bag.shortcutBarIndes = new int[GlobalUtility.itemShortcutBarCount];
            for (int i = 0; i < bag.shortcutBarIndes.Length; i++)
                bag.shortcutBarIndes[i] = old != null && i < old.Length ? old[i] : -1;
        }

        for (int i = 0; i < bag.shortcutBarIndes.Length; i++)
            if (!bag.CheckBagIndexRange(bag.shortcutBarIndes[i]) || bag.itemList[bag.shortcutBarIndes[i]] == null)
                bag.shortcutBarIndes[i] = -1;
        if (!bag.CheckBagIndexRange(bag.usedWeaponIndex) || !(bag.itemList[bag.usedWeaponIndex] is WeaponData))
            bag.usedWeaponIndex = -1;
        if (bag.usedWeaponIndex >= 0)
            data.characterData.usedWeaponName = bag.itemList[bag.usedWeaponIndex].id;
        else
            data.characterData.usedWeaponName = string.Empty;
        bag.coinCount = Mathf.Max(0, bag.coinCount);
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    #endregion

}
