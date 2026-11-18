using JKFrame;
using UnityEngine;

/// <summary>
/// 子弹的静态配置：移动速度、存续时间，以及发射和命中时的表现资源。
/// </summary>
[CreateAssetMenu(menuName = "Config/BulletConfig")]
public class BulletConfig : ConfigBase
{
    public float moveSpeed;
    public float time;
    public SkillEffect releaseEffect;
    public SkillEffect hitEffect;
}
