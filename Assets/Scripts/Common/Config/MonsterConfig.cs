using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 怪物的静态属性与 AI 参数，由怪物表导入后供角色控制逻辑读取。
/// </summary>
[CreateAssetMenu(menuName = "Config/MonsterConfig")]
public class MonsterConfig : ConfigBase
{
    public Dictionary<LanguageType, string> nameDic;
    public float maxHp;
    public float attackValue;
    public float maxIdleTime;
    public float maxPatrolTime;
    public float searchPlayerRange;
    public float pursuitTime;
    public int audioGroupIndex;
    public float attackRange;
    public float attackCD;
}
