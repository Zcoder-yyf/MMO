using JKFrame;
using Unity.AI.Navigation;
using UnityEngine;

/// <summary>
/// 按配置范围实例化地图块，构建寻路网格，再初始化地图内的怪物生成器。
/// </summary>
public class ServerMapManager : SingletonMono<ServerMapManager>
{
    [SerializeField]
    private MapConfig mapConfig;
    [SerializeField]
    private NavMeshSurface navMeshSurface;
    int testRange = 36;
    private MonsterSpawner[] monsterSpawners;
    public void Init()
    {
        //一次性加载全部地图
        int width = (int)(mapConfig.mapSize.x / mapConfig.terrainSize);
        int height = (int)(mapConfig.mapSize.y / mapConfig.terrainSize);
        for (int x = testRange / 2; x < width - testRange / 2; x++)
        {
            for (int y = testRange / 2; y < height - testRange / 2; y++)
            {
                Vector2Int resCoord = new Vector2Int(x, y);
                Vector2Int terrainCoord = resCoord - mapConfig.terrainResKeyOffset;
                string resKey = $"{resCoord.x}_{resCoord.y}";
                float halfSize = mapConfig.terrainSize / 2f;
                Vector3 position = new Vector3(terrainCoord.x * mapConfig.terrainSize - halfSize, 0, terrainCoord.y * mapConfig.terrainSize - halfSize);
                ServerResSystem.InstantiateTerrain(resKey, transform, position);
            }
        }

        // 先让所有地块实例进入场景，再构建导航网格，供随后的刷怪采样使用。
        navMeshSurface.BuildNavMesh();
        monsterSpawners = GetComponentsInChildren<MonsterSpawner>();
        for (int i = 0; i < monsterSpawners.Length; i++)
        {
            monsterSpawners[i].Init();
        }
    }
}
