using JKFrame;
using MongoDB.Bson.Serialization.Attributes;
using UnityEngine;

/// <summary>
/// 以账号为MongoDB主键聚合角色、背包和任务数据，保存时写入同一玩家文档。
/// </summary>
public class PlayerData
{
    [BsonId]
    public string name;
    public string password;
    public CharacterData characterData = new CharacterData();
    public BagData bagData = new BagData();
    public TaskDatas taskDatas = new TaskDatas();
}

/// <summary>
/// 角色的持久化状态；存档前由服务端控制器回填当前位置、生命值和装备。
/// </summary>
public class CharacterData
{
    public Vector3 position;
    public float rotation_Y;
    public string usedWeaponName;
    public float hp;
}
