using JKFrame;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 把 NGO 的预制体创建与销毁接入 JKFrame 对象池，并初始化当前端控制器。
/// </summary>
public class NetworkPrefabInstanceHandler : INetworkPrefabInstanceHandler
{
    private GameObject prefab;
    public NetworkPrefabInstanceHandler(GameObject prefab)
    {
        this.prefab = prefab;
    }

    // NGO 在双端通过同一处理器取实例；出池后重新设置位置、朝向和当前端运行状态。
    public NetworkObject Instantiate(ulong ownerClientId, Vector3 position, Quaternion rotation)
    {
        NetworkObject networkObject = PoolSystem.GetGameObject<NetworkObject>(prefab.name);
        if (networkObject == null)
        {
            networkObject = GameObject.Instantiate(prefab).GetComponent<NetworkObject>();
            networkObject.name = prefab.name;
        }

        networkObject.transform.position = position;
        networkObject.transform.rotation = rotation;
        if (networkObject.TryGetComponent(out NetworkEntityBase entity))
        {
            entity.Init();
        }

        return networkObject;
    }

    public void Destroy(NetworkObject networkObject)
    {
        //销毁就是放回对象池
        networkObject.GameObjectPushPool();
    }
}
