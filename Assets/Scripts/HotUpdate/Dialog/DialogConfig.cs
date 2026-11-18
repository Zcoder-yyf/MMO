using System.Collections.Generic;
using JKFrame;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 对话资源：按顺序保存说话方及各语言正文，供对话窗口逐句播放。
/// </summary>
[CreateAssetMenu(menuName = "Config/DialogConfig")]
public class DialogConfig : ConfigBase
{
    [ListDrawerSettings(ShowIndexLabels = true, ShowPaging = false)]
    public List<DialogStepConfig> stepList = new List<DialogStepConfig>();
}

/// <summary>
/// 一条对话步骤：player为真时使用玩家名，否则使用NPC的本地化名称。
/// </summary>
public class DialogStepConfig
{
    public bool player;
    public Dictionary<LanguageType, string> contentDic;
}
