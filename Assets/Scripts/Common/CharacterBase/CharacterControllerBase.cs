using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

#if UNITY_EDITOR
#endif
/// <summary>
/// 角色共享网络数据的基类，提供技能列表、同步血量和表现层入口。
/// </summary>
public abstract class CharacterControllerBase : NetworkEntityBase
{
    public List<SkillConfig> skillConfigList = new List<SkillConfig>();
    public NetVarible<float> currentHp = new NetVarible<float>();
    public abstract CharacterViewBase CharacterView { get; }
}

/// <summary>
/// 以接口隔离双端控制器，通过面板绑定具体 View，并提供客户端技能表现 RPC。
/// </summary>
public abstract partial class CharacterControllerBase<V, C, S> : CharacterControllerBase where V : CharacterViewBase where C : ICharacterClientController where S : ICharacterServerController
{
    // View 由预制体面板绑定，避免初始化阶段猜测模型层级。
    [SerializeField]
    protected V view;
    public V View => view;
    public override CharacterViewBase CharacterView => view;

    #region ClientRpc

    [ClientRpc]
    public void StartSkillClientRpc(int skillIndex)
    {
#if !UNITY_SERVER || UNITY_EDITOR
        clientController.StartSkill(skillIndex);
#endif
    }

    [ClientRpc]
    public void StartSkillHitClientRpc()
    {
#if !UNITY_SERVER || UNITY_EDITOR
        clientController.StartSkillHit();
#endif
    }

    [ClientRpc]
    public void PlaySkillHitEffectClientRpc(Vector3 point)
    {
#if !UNITY_SERVER || UNITY_EDITOR
        clientController.PlaySkillHitEffect(point);
#endif
    }

    #endregion

}

// 编辑器同时编译双端入口；正式包按构建端保留对应实现，Common 只依赖接口。
#if !UNITY_SERVER || UNITY_EDITOR
public abstract partial class CharacterControllerBase<V, C, S>
{
    protected C clientController => (C)sideController;
}

#endif
#if UNITY_SERVER || UNITY_EDITOR
public abstract partial class CharacterControllerBase<V, C, S>
{
    protected S serverController => (S)sideController;
}
#endif
