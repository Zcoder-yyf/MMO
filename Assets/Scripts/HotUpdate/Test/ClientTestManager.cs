using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 客户端调试叠加层：显示延迟、玩家坐标以及按网络所有权统计的对象数量。
/// </summary>
[DefaultExecutionOrder(100)]
public class ClientTestManager : MonoBehaviour
{
    public GameObject serverTestObjectPrefab;
    public NetworkObject testInstance;
    private void OnGUI()
    {
        if (PlayerManager.Instance != null && PlayerManager.Instance.localPlayer != null && NetManager.Instance.IsConnectedClient)
        {
            //延迟
            GUILayout.Label("Delay" + ClientRTTInfo.Instance.rttMs);
            //当前坐标
            GUILayout.Label("Positon" + PlayerManager.Instance.localPlayer.transform.position);
            if (NetManager.Instance.SpawnManager.OwnershipToObjectsTable.TryGetValue(NetManager.ServerClientId, out Dictionary<ulong, NetworkObject> temp))
            {
                //服务端对象数量
                GUILayout.Label("ServerObjects" + temp.Count);
            }

            //其他客户端对象数量
            int clientObjects = 0;
            foreach (KeyValuePair<ulong, Dictionary<ulong, NetworkObject>> item in NetManager.Instance.SpawnManager.OwnershipToObjectsTable)
            {
                if (item.Key != NetManager.ServerClientId && item.Key != NetManager.Instance.LocalClientId)
                {
                    clientObjects += item.Value.Count;
                }
            }

            GUILayout.Label("OtherClientObjects" + clientObjects);
        }
    }
}
