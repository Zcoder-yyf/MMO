using System;
using JKFrame;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

/// <summary>
/// 维护一组怪物槽位，校验网络预制体配置，并按计时补齐死亡后空出的槽位。
/// </summary>
public class MonsterSpawner : MonoBehaviour
{
    public GameObject[] monsterPrefab;
    public float patrolRange = 10;
    public float interval = 10;
    private float halfPatrolRange;
    private MonsterServerController[] monsters;
    private float[] respawnTimers;
    private bool initialized;

    #region 预制体校验与首次生成

    public void Init()
    {
        initialized = false;
        NetManager manager = NetManager.Instance;
        if (manager == null || !manager.IsServer)
            return;
        if (monsterPrefab == null)
        {
            Debug.LogError($"刷怪器 {name} 的 monsterPrefab 数组未配置，已停止初始化。", this);
            return;
        }

        // 初次生成前检查整组，避免一个空槽中断其他刷怪器的初始化。
        for (int i = 0; i < monsterPrefab.Length; i++)
        {
            GameObject prefab = monsterPrefab[i];
            if (prefab == null)
            {
                Debug.LogError($"刷怪器 {name} 的 monsterPrefab[{i}] 为空，已停止该刷怪器初始化。", this);
                return;
            }

            if (!prefab.TryGetComponent<NetworkObject>(out _) || !prefab.TryGetComponent<MonsterController>(out _))
            {
                Debug.LogError($"刷怪器 {name} 的 monsterPrefab[{i}] ({prefab.name}) 缺少 NetworkObject 或 MonsterController，已停止该刷怪器初始化。", this);
                return;
            }

            if (!manager.HasSpawnHandler(prefab))
            {
                Debug.LogError($"刷怪器 {name} 的 monsterPrefab[{i}] ({prefab.name}) 没有注册网络生成处理器，已停止该刷怪器初始化。", this);
                return;
            }
        }

        monsters = new MonsterServerController[monsterPrefab.Length];
        respawnTimers = new float[monsterPrefab.Length];
        halfPatrolRange = patrolRange / 2f;
        for (int i = 0; i < monsterPrefab.Length; i++)
        {
            Spawn(i);
        }

        initialized = true;
    }

    #endregion

    #region 空槽补刷与导航采样

    private void Update()
    {
        NetManager manager = NetManager.Instance;
        if (!initialized || manager == null || !manager.IsServer)
            return;
        for (int i = 0; i < monsters.Length; i++)
        {
            if (monsters[i] != null) continue;
            respawnTimers[i] -= Time.deltaTime;
            if (respawnTimers[i] <= 0) Spawn(i);
        }
    }

    private void Spawn(int index)
    {
        MonsterServerController serverController = NetManager.Instance.SpawnObject<MonsterServerController>(NetManager.ServerClientId, monsterPrefab[index], GetPatrolPoint(), Quaternion.identity);
        // 先绑定归属生成器和槽位，再发布网络出生，死亡时才能回收正确槽位。
        serverController.SetMonsterSpawner(this, index);
        serverController.mainController.NetworkObject.SpawnWithOwnership(NetManager.ServerClientId);
        monsters[index] = serverController;
    }

    public Vector3 GetPatrolPoint()
    {
        Vector3 point = transform.position + new Vector3(Random.Range(-halfPatrolRange, halfPatrolRange), 0, Random.Range(-halfPatrolRange, halfPatrolRange));
        if (NavMesh.SamplePosition(point, out NavMeshHit hitInfo, 10f, NavMesh.AllAreas))
        {
            return hitInfo.position;
        }
        else
        {
            return transform.position;
        }
    }

    public void OnMonsterDie(int index, MonsterServerController expectedMonster = null)
    {
        if (monsters == null || respawnTimers == null || index < 0 || index >= monsters.Length) return;
        if (monsters[index] == null || (expectedMonster != null && monsters[index] != expectedMonster)) return;
        monsters[index] = null;
        // 每只怪物从自己的死亡时刻等待同一个既有interval配置。
        respawnTimers[index] = interval;
    }

    #endregion

}
