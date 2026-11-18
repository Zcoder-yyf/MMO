using System.Collections.Generic;
using JKFrame;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 聊天业务分部：校验发送者与正文，将消息广播给正在游戏中的连接。
/// </summary>
public partial class ClientsManager : SingletonMono<ClientsManager>
{
    public void InitChatSystem()
    {
        NetMessageManager.Instance.RegisterMessageCallback(MessageType.C_S_ChatMessage, OnClientChatMessage);
    }

    private void OnClientChatMessage(ulong clientId, INetworkSerializable serializable)
    {
        if (!(serializable is C_S_ChatMessage request))
            return;
        string chatMessage = request.message;
        //如果正文是 null、空字符串，或者全是空格，就结束处理。
        if (string.IsNullOrWhiteSpace(chatMessage) || chatMessage.Length > 500)
            return;
        //找不到发送者的连接记录，或者发送者没有关联玩家数据，就结束处理。
        if (!clientIdDic.TryGetValue(clientId, out Client sourceClient) || sourceClient.playerData == null || sourceClient.clientState != ClientState.Gaming)
        {
            return;
        }

        //取出正在游戏中的玩家集合
        if (clientStateDic.TryGetValue(ClientState.Gaming, out HashSet<Client> clients))
        {
            //组装服务端发给客户端的消息
            S_C_ChatMessage message = new S_C_ChatMessage{playerName = sourceClient.playerData.name, message = chatMessage};
            //逐个发送
            foreach (Client client in clients)
            {
                NetMessageManager.Instance.SendMessageToClient(MessageType.S_C_ChatMessage, message, client.clientId);
            }
        }
    }
}
