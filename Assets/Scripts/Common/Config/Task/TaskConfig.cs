using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 任务的静态配置，连接本地化文本、完成条件、奖励、后续任务与指引位置。
/// </summary>
[CreateAssetMenu(menuName = "Config/TaskConfig")]
public class TaskConfig : ConfigBase
{
    public Dictionary<LanguageType, string> nameDic;
    public Dictionary<LanguageType, string> descriptionDic;
    // 空值表示任务链结束；任务条件和奖励通过派生类型表达各自表格参数。
    public string nextTastId;
    public TaskInfoBase taskInfo;
    public TaskRewardBase taskReward;
    public Vector3 guildPosition;
}
