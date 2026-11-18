using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 商人出售的物品配置列表，供客户端商店生成展示格子。
/// </summary>
[CreateAssetMenu(menuName = "Config/MerchantConfig")]
public class MerchantConfig : ConfigBase
{
    public List<ItemConfigBase> items = new List<ItemConfigBase>();
}
