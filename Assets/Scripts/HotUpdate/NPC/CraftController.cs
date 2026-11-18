using JKFrame;
using UnityEngine;

/// <summary>
/// 工匠交互适配：把NPC的主交互转交给对应配置的合成窗口。
/// </summary>
public class CraftController : NPCControllerBase
{
    public override string nameKey => "工匠";
    protected override void MainInteraction()
    {
        PlayerManager.Instance.OpenCraft(configName);
    }
}
