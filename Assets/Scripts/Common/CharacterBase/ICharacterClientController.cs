using UnityEngine;

/// <summary>
/// 约定角色客户端的技能表现入口，供共享网络层通过接口调用。
/// </summary>
public interface ICharacterClientController : INetworkController
{
    public void StartSkill(int skillIndex);
    public void StartSkillHit();
    public void PlaySkillHitEffect(Vector3 point);
}
