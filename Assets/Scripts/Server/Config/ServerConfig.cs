using System.Collections.Generic;
using JKFrame;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using System.IO;
using UnityEditor;

#endif
/// <summary>
/// 服务端场景与规则配置；编辑器按钮负责收集地形、物品和任务资源引用。
/// </summary>
[CreateAssetMenu(fileName = "ServerConfig", menuName = "MMORPG/ServerConfig")]
public class ServerConfig : ConfigBase
{
    #region 服务端运行时配置

    [Header("通用")]
    public GameObject NetworkManagerPrefab;
    public GameObject ServerOnGameScenePrefab;
    [Header("玩家")]
    public Vector3 playerDefaultPosition;
    public GameObject playerPrefab;
    public int playerDefaultCoinCount;
    public float rootMotionMoveSpeedMultiply;
    [FormerlySerializedAs("ariMoveSpeed")]
    public float PlayerAriMoveSpeed;
    public float playerRotateSpeed;
    public float playerGravity;
    public float playerMaxHp;
    public float playerJumpHeightMultiply;
    public float playerBeHitTime = 0.35f;
    public float playerDieTime = 3f;
    public float playerRespawnHp = 100f;
    [Header("地形")]
    public Dictionary<string, GameObject> terrainDic;
    [Header("物品配置")]
    public Dictionary<string, ItemConfigBase> itemConfigDic;
    [Header("任务配置")]
    public Dictionary<string, TaskConfig> taskConfigDic;

    #endregion

#if UNITY_EDITOR

    #region 编辑器资源引用收集

    [FolderPath]
    public string terrainFolderPath;
    [Button]
    public void SetTerrainDic()
    {
        if (terrainDic == null)
            terrainDic = new Dictionary<string, GameObject>();
        terrainDic.Clear();
        string[] files = Directory.GetFiles(terrainFolderPath, "*.prefab"); //包含.meta
        for (int i = 0; i < files.Length; i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(files[i]);
            terrainDic.Add(prefab.name, prefab);
        }
    }

    [Button]
    public void TestTerrainDic(MapConfig mapConfig)
    {
        //一次性加载全部地图
        int width = (int)(mapConfig.mapSize.x / mapConfig.terrainSize);
        int height = (int)(mapConfig.mapSize.y / mapConfig.terrainSize);
        int testRange = 36;
        Dictionary<string, GameObject> newTerrainDic = new Dictionary<string, GameObject>();
        for (int x = testRange / 2; x < width - testRange / 2; x++)
        {
            for (int y = testRange / 2; y < height - testRange / 2; y++)
            {
                string resKey = $"{x}_{y}";
                newTerrainDic.Add(resKey, terrainDic[resKey]);
            }
        }

        terrainDic = newTerrainDic;
    }

    [FolderPath]
    public string weaponConfigFolderPath;
    [FolderPath]
    public string consumableConfigFolderPath;
    [FolderPath]
    public string materialConfigFolderPath;
    [FolderPath]
    public string taskConfigFolderPath = "Assets/Config/Task";
    [Button]
    public void SetItemConfigDic()
    {
        if (itemConfigDic == null)
            itemConfigDic = new Dictionary<string, ItemConfigBase>();
        itemConfigDic.Clear();
        FindItems(weaponConfigFolderPath);
        FindItems(consumableConfigFolderPath);
        FindItems(materialConfigFolderPath);
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
    }

    [Button]
    public void SetTaskConfigDic()
    {
        if (!AssetDatabase.IsValidFolder(taskConfigFolderPath))
        {
            throw new DirectoryNotFoundException($"任务配置目录不存在：{taskConfigFolderPath}");
        }

        // 先完整收集新字典，再更新配置引用，避免扫描中途留下不完整登记结果。
        Dictionary<string, TaskConfig> configs = new Dictionary<string, TaskConfig>();
        foreach (string assetGuid in AssetDatabase.FindAssets("t:TaskConfig", new[]{taskConfigFolderPath}))
        {
            string path = AssetDatabase.GUIDToAssetPath(assetGuid);
            TaskConfig taskConfig = AssetDatabase.LoadAssetAtPath<TaskConfig>(path);
            if (taskConfig != null)
                configs.Add(taskConfig.name, taskConfig);
        }

        if (taskConfigDic == null)
            taskConfigDic = new Dictionary<string, TaskConfig>();
        taskConfigDic.Clear();
        foreach (KeyValuePair<string, TaskConfig> config in configs)
            taskConfigDic.Add(config.Key, config.Value);
        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssetIfDirty(this);
    }

    private void FindItems(string path)
    {
        string[] files = Directory.GetFiles(path); //包含.meta
        for (int i = 0; i < files.Length; i++)
        {
            if (!files[i].EndsWith(".meta"))
            {
                ItemConfigBase itemConfig = AssetDatabase.LoadAssetAtPath<ItemConfigBase>(files[i]);
                itemConfigDic.Add(itemConfig.name, itemConfig);
            }
        }
    }

    #endregion

#endif
}
