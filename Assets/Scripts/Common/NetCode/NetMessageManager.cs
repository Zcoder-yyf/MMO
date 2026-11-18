using System;
using Unity.Collections;
using Unity.Netcode;
using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 封装 NGO 自定义消息：写入消息类型和载荷，接收后按类型分发业务回调。
/// </summary>
public class NetMessageManager : SingletonMono<NetMessageManager>
{
    //得到当前运行的网络管理器,取得它提供的 CustomMessagingManager
    private CustomMessagingManager messagingManager => NetManager.Instance.CustomMessagingManager;
    //消息处理方法登记表
    //可以接收客户端编号和消息数据、没有返回值的处理方法
    private Dictionary<MessageType, Action<ulong, INetworkSerializable>> receiveMessageCallbackDic = new Dictionary<MessageType, Action<ulong, INetworkSerializable>>();
    private CustomMessagingManager subscribedManager;

    #region 接收订阅与业务回调登记

    public void Init()
    {
        CustomMessagingManager current = messagingManager;
        if (current == null)
            throw new InvalidOperationException("网络消息服务尚未就绪。");
        if (ReferenceEquals(current, subscribedManager))
            return;
        UnInit();
        subscribedManager = current;
        subscribedManager.OnUnnamedMessage += ReceiveMessage;
    }

    public void UnInit()
    {
        if (subscribedManager != null)
            subscribedManager.OnUnnamedMessage -= ReceiveMessage;
        subscribedManager = null;
    }

    private void OnDestroy()
    {
        UnInit();
        receiveMessageCallbackDic.Clear();
    }

    /// <summary>
    /// 收到某种消息，应该调用哪个方法处理
    /// </summary>
    /// <param name = "messageType"></param>
    /// <param name = "callback"></param>
    public void RegisterMessageCallback(MessageType messageType, Action<ulong, INetworkSerializable> callback)
    {
        if (receiveMessageCallbackDic.ContainsKey(messageType))
        {
            // 同一实例重复显示/初始化时只保留一份监听，其他订阅者不受影响。
            receiveMessageCallbackDic[messageType] -= callback;
            receiveMessageCallbackDic[messageType] += callback;
        }
        else
        {
            receiveMessageCallbackDic.Add(messageType, callback);
        }
    }

    public void UnRegisterMessageCallbacks(object owner)
    {
        foreach (MessageType type in new List<MessageType>(receiveMessageCallbackDic.Keys))
        {
            Action<ulong, INetworkSerializable> listeners = receiveMessageCallbackDic[type];
            if (listeners == null)
                continue;
            foreach (Action<ulong, INetworkSerializable> listener in listeners.GetInvocationList())
                if (ReferenceEquals(listener.Target, owner))
                    listeners -= listener;
            if (listeners == null)
                receiveMessageCallbackDic.Remove(type);
            else
                receiveMessageCallbackDic[type] = listeners;
        }
    }

    /// <summary>
    /// 取消消息处理方法的登记
    /// </summary>
    /// <param name = "messageType"></param>
    /// <param name = "callback"></param>
    public void UnRegisterMessageCallback(MessageType messageType, Action<ulong, INetworkSerializable> callback)
    {
        if (receiveMessageCallbackDic.ContainsKey(messageType))
        {
            receiveMessageCallbackDic[messageType] -= callback;
        }
    }

    /// <summary>
    /// 按消息类型查字典，再执行对应方法
    /// </summary>
    /// <param name = "messageType"></param>
    /// <param name = "clientId"></param>
    /// <param name = "data"></param>
    public void TriggerMessageCallback(MessageType messageType, ulong clientId, INetworkSerializable data)
    {
        if (receiveMessageCallbackDic.TryGetValue(messageType, out Action<ulong, INetworkSerializable> callback))
        {
            callback?.Invoke(clientId, data);
        }
    }

    #endregion

    #region 消息封包

    /// <summary>
    /// 把消息写进缓冲区
    /// </summary>
    /// <param name = "messageType"></param>
    /// <param name = "data"></param>
    /// <typeparam name = "T"></typeparam>
    /// <returns></returns>
    private FastBufferWriter WriteData<T>(MessageType messageType, T data)
        where T : INetworkSerializable
    {
        //当不足是会自动扩容到10240
        FastBufferWriter writer = new FastBufferWriter(1024, Allocator.Temp, 10240);
        writer.WriteValueSafe(messageType); //先写消息类型
        writer.WriteValueSafe(data); //再写消息内容
        //返回写好的缓冲区
        return writer;
    }

    #endregion

    #region 按目标发送消息

    /// <summary>
    /// 客户端 → SendMessageToServer → 服务端
    /// </summary>
    /// <param name = "messageType"></param>
    /// <param name = "data"></param>
    /// <typeparam name = "T"></typeparam>
    public void SendMessageToServer<T>(MessageType messageType, T data)
        where T : INetworkSerializable
    {
        //把传进来的消息类型和消息内容交给 WriteData，拿到写好的二进制缓冲区 writer。
        using (FastBufferWriter writer = WriteData(messageType, data))
        {
            messagingManager.SendUnnamedMessage(NetManager.ServerClientId, writer);
        }
    }

    /// <summary>
    /// 服务端 → SendMessageToClient → 指定客户端
    /// </summary>
    /// <param name = "messageType"></param>
    /// <param name = "data"></param>
    /// <param name = "clientId"></param>
    /// <typeparam name = "T"></typeparam>
    public void SendMessageToClient<T>(MessageType messageType, T data, ulong clientId)
        where T : INetworkSerializable
    {
        using (FastBufferWriter writer = WriteData(messageType, data))
        {
            messagingManager.SendUnnamedMessage(clientId, writer);
        }
    }

    /// <summary>
    /// 服务端 → SendMessageToClient → 指定部分客户端
    /// </summary>
    /// <param name = "messageType"></param>
    /// <param name = "data"></param>
    /// <param name = "clientId"></param>
    /// <typeparam name = "T"></typeparam>
    public void SendMessageToClients<T>(MessageType messageType, T data, IReadOnlyList<ulong> clientIds)
        where T : INetworkSerializable
    {
        using (FastBufferWriter writer = WriteData(messageType, data))
        {
            messagingManager.SendUnnamedMessage(clientIds, writer);
        }
    }

    public void SendMessageToAllClients<T>(MessageType messageType, T data, IReadOnlyList<ulong> clientIds)
        where T : INetworkSerializable
    {
        using (FastBufferWriter writer = WriteData(messageType, data))
        {
            messagingManager.SendUnnamedMessageToAll(writer);
        }
    }

    #endregion

    #region 消息解包与业务分发

    // 先读消息编号，再用对应具体结构解包；必须与发送端的载荷类型和字段顺序一致。
    // clientId 来自 NGO 接收上下文，服务端据此识别请求来源。
    private void ReceiveMessage(ulong clientId, FastBufferReader reader)
    {
        try
        {
            reader.ReadValueSafe(out MessageType message);
            switch (message)
            {
                case MessageType.C_S_Register:
                    reader.ReadValueSafe(out C_S_Register C_S_Register);
                    TriggerMessageCallback(MessageType.C_S_Register, clientId, C_S_Register);
                    break;
                case MessageType.S_C_Register:
                    reader.ReadValueSafe(out S_C_Register S_C_Register);
                    TriggerMessageCallback(MessageType.S_C_Register, clientId, S_C_Register);
                    break;
                case MessageType.C_S_Login:
                    reader.ReadValueSafe(out C_S_Login C_S_Login);
                    TriggerMessageCallback(MessageType.C_S_Login, clientId, C_S_Login);
                    break;
                case MessageType.S_C_Login:
                    reader.ReadValueSafe(out S_C_Login S_C_Login);
                    TriggerMessageCallback(MessageType.S_C_Login, clientId, S_C_Login);
                    break;
                case MessageType.C_S_EnterGame:
                    reader.ReadValueSafe(out C_S_EnterGame C_S_EnterGame);
                    TriggerMessageCallback(MessageType.C_S_EnterGame, clientId, C_S_EnterGame);
                    break;
                case MessageType.S_C_Disconnet:
                    reader.ReadValueSafe(out S_C_Disconnet S_C_Disconnet);
                    TriggerMessageCallback(MessageType.S_C_Disconnet, clientId, S_C_Disconnet);
                    break;
                case MessageType.C_S_Disconnet:
                    reader.ReadValueSafe(out C_S_Disconnet C_S_Disconnet);
                    TriggerMessageCallback(MessageType.C_S_Disconnet, clientId, C_S_Disconnet);
                    break;
                case MessageType.C_S_ChatMessage:
                    reader.ReadValueSafe(out C_S_ChatMessage C_S_ChatMessage);
                    TriggerMessageCallback(MessageType.C_S_ChatMessage, clientId, C_S_ChatMessage);
                    break;
                case MessageType.S_C_ChatMessage:
                    reader.ReadValueSafe(out S_C_ChatMessage S_C_ChatMessage);
                    TriggerMessageCallback(MessageType.S_C_ChatMessage, clientId, S_C_ChatMessage);
                    break;
                case MessageType.S_C_GetBagData:
                    reader.ReadValueSafe(out S_C_GetBagData S_C_GetBagData);
                    TriggerMessageCallback(MessageType.S_C_GetBagData, clientId, S_C_GetBagData);
                    break;
                case MessageType.C_S_GetBagData:
                    reader.ReadValueSafe(out C_S_GetBagData C_S_GetBagData);
                    TriggerMessageCallback(MessageType.C_S_GetBagData, clientId, C_S_GetBagData);
                    break;
                case MessageType.C_S_BagUseItem:
                    reader.ReadValueSafe(out C_S_BagUseItem C_S_UseItem);
                    TriggerMessageCallback(MessageType.C_S_BagUseItem, clientId, C_S_UseItem);
                    break;
                case MessageType.S_C_BagUpdateItem:
                    reader.ReadValueSafe(out S_C_BagUpdateItem S_C_BagUpdateItem);
                    TriggerMessageCallback(MessageType.S_C_BagUpdateItem, clientId, S_C_BagUpdateItem);
                    break;
                case MessageType.C_S_BagSwapItem:
                    reader.ReadValueSafe(out C_S_BagSwapItem C_S_BagSwapItem);
                    TriggerMessageCallback(MessageType.C_S_BagSwapItem, clientId, C_S_BagSwapItem);
                    break;
                case MessageType.S_C_ShortcutBarUpdateItem:
                    reader.ReadValueSafe(out S_C_ShortcutBarUpdateItem S_C_ShortcutBarUpdateItem);
                    TriggerMessageCallback(MessageType.S_C_ShortcutBarUpdateItem, clientId, S_C_ShortcutBarUpdateItem);
                    break;
                case MessageType.C_S_ShortcutBarSetItem:
                    reader.ReadValueSafe(out C_S_ShortcutBarSetItem C_S_SetShortcutBarItem);
                    TriggerMessageCallback(MessageType.C_S_ShortcutBarSetItem, clientId, C_S_SetShortcutBarItem);
                    break;
                case MessageType.C_S_ShortcutBarSwapItem:
                    reader.ReadValueSafe(out C_S_ShortcutBarSwapItem C_S_ShortcutBarSwapItem);
                    TriggerMessageCallback(MessageType.C_S_ShortcutBarSwapItem, clientId, C_S_ShortcutBarSwapItem);
                    break;
                case MessageType.C_S_ShopBuyItem:
                    reader.ReadValueSafe(out C_S_ShopBuyItem C_S_ShopBuyItem);
                    TriggerMessageCallback(MessageType.C_S_ShopBuyItem, clientId, C_S_ShopBuyItem);
                    break;
                case MessageType.S_C_UpdateCoinCount:
                    reader.ReadValueSafe(out S_C_UpdateCoinCount S_C_UpdateCoinCount);
                    TriggerMessageCallback(MessageType.S_C_UpdateCoinCount, clientId, S_C_UpdateCoinCount);
                    break;
                case MessageType.C_S_BagSellItem:
                    reader.ReadValueSafe(out C_S_BagSellItem C_S_BagSellItem);
                    TriggerMessageCallback(MessageType.C_S_BagSellItem, clientId, C_S_BagSellItem);
                    break;
                case MessageType.C_S_CraftItem:
                    reader.ReadValueSafe(out C_S_CraftItem C_S_CraftItem);
                    TriggerMessageCallback(MessageType.C_S_CraftItem, clientId, C_S_CraftItem);
                    break;
                case MessageType.C_S_GetTaskDatas:
                    reader.ReadValueSafe(out C_S_GetTaskDatas C_S_GetTaskDatas);
                    TriggerMessageCallback(MessageType.C_S_GetTaskDatas, clientId, C_S_GetTaskDatas);
                    break;
                case MessageType.S_C_GetTaskDatas:
                    reader.ReadValueSafe(out S_C_GetTaskDatas S_C_GetTaskDatas);
                    TriggerMessageCallback(MessageType.S_C_GetTaskDatas, clientId, S_C_GetTaskDatas);
                    break;
                case MessageType.C_S_CompleteTaskDialogTask:
                    reader.ReadValueSafe(out C_S_CompleteTaskDialogTask C_S_CompleteTaskDialogTask);
                    TriggerMessageCallback(MessageType.C_S_CompleteTaskDialogTask, clientId, C_S_CompleteTaskDialogTask);
                    break;
                case MessageType.S_C_CompleteTask:
                    reader.ReadValueSafe(out S_C_CompleteTask S_C_CompleteTask);
                    TriggerMessageCallback(MessageType.S_C_CompleteTask, clientId, S_C_CompleteTask);
                    break;
                case MessageType.S_C_AddTask:
                    reader.ReadValueSafe(out S_C_AddTask S_C_AddTask);
                    TriggerMessageCallback(MessageType.S_C_AddTask, clientId, S_C_AddTask);
                    break;
                case MessageType.S_C_UpdateTask:
                    reader.ReadValueSafe(out S_C_UpdateTask S_C_UpdateTask);
                    TriggerMessageCallback(MessageType.S_C_UpdateTask, clientId, S_C_UpdateTask);
                    break;
            }
        }
        catch (Exception e)
        {
            Debug.Log(e);
        }
    }

    #endregion

}
