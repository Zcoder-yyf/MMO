#if !UNITY_SERVER || UNITY_EDITOR
using System;
using UnityEngine;

/// <summary>
/// 商人交互适配：根据NPC配置名打开对应的商店。
/// </summary>
public class MerchantController : NPCControllerBase
{
    public override string nameKey => "商人";
    protected override void MainInteraction()
    {
        PlayerManager.Instance.OpenShop(configName);
    }
}
#endif
