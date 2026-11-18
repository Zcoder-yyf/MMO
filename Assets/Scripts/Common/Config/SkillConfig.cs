using JKFrame;
using UnityEngine;

/// <summary>
/// 描述技能动画、攻击倍率、阶段时间和表现资源，不保存一次攻击的运行状态。
/// </summary>
[CreateAssetMenu(menuName = "Config/Skill")]
public class SkillConfig : ConfigBase
{
    public string animationName;
    public float attackValueMultiple;
    // 这些时间按动画归一化进度配置，不是秒数。
    public float rotateNormalizedTime = 0.2f;
    public float endNormalizedTime = 0.9f;
    public float switchNormalizedTime = 0.5f;
    // 表现按释放、开始命中检测、实际命中三个时机分别配置。
    public SkillEffect releaseEffect;
    public SkillEffect startHitEffect;
    public float repelDistance;
    public float repelTime;
    public SkillEffect hitEffect;
    public SkillBullet SkillBullet;
}

/// <summary>
/// 一次技能表现的音效、特效预制体与局部变换参数。
/// </summary>
public class SkillEffect
{
    public AudioClip audio;
    public GameObject prefab;
    public Vector3 offset;
    public Vector3 rotation;
    public Vector3 scale;
}

/// <summary>
/// 技能关联的子弹预制体及相对发射偏移。
/// </summary>
public class SkillBullet
{
    public GameObject prefab;
    public Vector3 offset;
}
