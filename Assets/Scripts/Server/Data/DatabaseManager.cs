using JKFrame;
using MongoDB.Driver;
using UnityEngine;

/// <summary>
/// 集中提供玩家档案的查询、初建与整份替换，供连接和任务业务调用。
/// </summary>
public class DatabaseManager : SingletonMono<DatabaseManager>
{
    [SerializeField]
    private string connstr = "mongodb://localhost:27017";
    private IMongoDatabase mmoDatabase;
    private IMongoCollection<PlayerData> playerDataCollection;
    public void Init()
    {
        //准备 MongoDB 访问对象
        MongoClient mongoClient = new MongoClient(connstr);
        //取得指定数据库
        mmoDatabase = mongoClient.GetDatabase("MMONetCode");
        //取得玩家数据集合
        playerDataCollection = mmoDatabase.GetCollection<PlayerData>("PlayerData");
    }

    /// <summary>
    /// 按账号查询玩家存档；未找到时返回空值。
    /// </summary>
    /// <param name = "playerName">玩家账号。</param>
    /// <returns></returns>
    public PlayerData GetPlayerData(string playerName)
    {
        //创建查询条件 -> 找到符合条件的第一个或者唯一一个
        PlayerData playerData = playerDataCollection.Find(Builders<PlayerData>.Filter.Eq(nameof(PlayerData.name), playerName)).FirstOrDefault();
        return playerData;
    }

    public void CreatePlayerData(PlayerData playerData)
    {
        if (playerData == null || string.IsNullOrWhiteSpace(playerData.name))
            throw new System.ArgumentException("玩家账号不能为空。", nameof(playerData));
        if (playerDataCollection == null)
            throw new System.InvalidOperationException("数据库尚未初始化。");
        playerDataCollection.InsertOne(playerData);
    }

    // 背包与任务属于同一玩家文档；调用方完成一次内存变更后统一保存。
    public void SavePlayerData(PlayerData newPlayerData)
    {
        if (newPlayerData == null || string.IsNullOrWhiteSpace(newPlayerData.name))
            throw new System.ArgumentException("玩家账号不能为空。", nameof(newPlayerData));
        if (playerDataCollection == null)
            throw new System.InvalidOperationException("数据库尚未初始化。");
        ReplaceOneResult result = playerDataCollection.ReplaceOne(Builders<PlayerData>.Filter.Eq(nameof(PlayerData.name), newPlayerData.name), newPlayerData);
        if (!result.IsAcknowledged || result.MatchedCount != 1)
            throw new System.InvalidOperationException("玩家存档未匹配到唯一账号，保存失败。");
    }
}
