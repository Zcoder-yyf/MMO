using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 工匠可提供的配方目标列表，合成所需材料由每个物品配置继续描述。
/// </summary>
[CreateAssetMenu(menuName = "Config/CrafterConfig")]
public class CrafterConfig : ConfigBase
{
    public List<ItemConfigBase> items = new List<ItemConfigBase>();
}
