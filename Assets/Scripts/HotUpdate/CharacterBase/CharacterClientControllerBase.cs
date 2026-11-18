using JKFrame;
using UnityEngine;

/// <summary>
/// 角色客户端公共层：注入主控制器，管理血量与脚步监听，并播放技能表现。
/// </summary>
public abstract class CharacterClientControllerBase<M> : MonoBehaviour, ICharacterClientController where M : CharacterControllerBase
{
    public M mainController { get; private set; }

    protected SkillConfig currentSkillConfig;
    private bool listenersRegistered;
    private CharacterViewBase subscribedView;

    #region 引用注入与事件生命周期

    public virtual void FirstInit()
    {
        this.mainController = GetComponent<M>();
        mainController.SetSideController(this);
    }

    public abstract void Init();
    // 网络对象可能复用；同一轮生成只注册一次，退场时使用保存的View引用注销。
    public virtual void OnNetworkSpawn()
    {
        if (mainController == null || listenersRegistered)
            return;
        currentSkillConfig = null;
        mainController.currentHp.OnValueChanged += OnHpChanged;
        subscribedView = mainController.CharacterView;
        if (subscribedView != null)
            subscribedView.footStepAction += OnFootStep;
        listenersRegistered = true;
    }

    public virtual void OnNetworkDespawn()
    {
        UnregisterListeners();
        currentSkillConfig = null;
    }

    protected virtual void OnDestroy()
    {
        OnNetworkDespawn();
    }

    private void UnregisterListeners()
    {
        if (!listenersRegistered)
            return;
        if (mainController != null)
            mainController.currentHp.OnValueChanged -= OnHpChanged;
        if (subscribedView != null)
            subscribedView.footStepAction -= OnFootStep;
        subscribedView = null;
        listenersRegistered = false;
    }

    #endregion

    protected abstract void OnHpChanged(float previousValue, float newValue);
    protected virtual void OnFootStep()
    {
    }

    protected void PlayFootStep(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
            return;
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip != null)
            AudioSystem.PlayOneShot(clip, transform.position);
    }

    #region 战斗

    public void StartSkill(int skillIndex)
    {
        if (mainController == null || mainController.skillConfigList == null || skillIndex < 0 || skillIndex >= mainController.skillConfigList.Count)
        {
            currentSkillConfig = null;
            return;
        }

        currentSkillConfig = mainController.skillConfigList[skillIndex];
        if (currentSkillConfig != null)
            PlaySkillEffect(currentSkillConfig.releaseEffect);
    }

    public void StartSkillHit()
    {
        if (currentSkillConfig != null)
            PlaySkillEffect(currentSkillConfig.startHitEffect);
    }

    // 释放和起手特效使用角色View的局部偏移；命中特效另用服务端传来的世界坐标。
    protected void PlaySkillEffect(SkillEffect skillEffect)
    {
        if (skillEffect == null)
            return;
        if (skillEffect.audio != null)
            AudioSystem.PlayOneShot(skillEffect.audio, transform.position);
        if (skillEffect.prefab != null)
        {
            Transform viewTransform = mainController.CharacterView.transform;
            GameObject effectObj = GlobalUtility.GetOrInstancetiate(skillEffect.prefab, null);
            effectObj.transform.position = viewTransform.TransformPoint(skillEffect.offset);
            effectObj.transform.rotation = viewTransform.rotation * Quaternion.Euler(skillEffect.rotation);
            effectObj.transform.localScale = skillEffect.scale;
        }
    }

    public void PlaySkillHitEffect(Vector3 point)
    {
        if (currentSkillConfig == null)
            return;
        SkillEffect skillEffect = currentSkillConfig.hitEffect;
        if (skillEffect == null)
            return;
        if (skillEffect.audio != null)
            AudioSystem.PlayOneShot(skillEffect.audio, point);
        if (skillEffect.prefab != null)
        {
            GameObject effectObj = GlobalUtility.GetOrInstancetiate(skillEffect.prefab, null);
            effectObj.transform.position = point;
            effectObj.transform.localScale = skillEffect.scale;
        }
    }

    #endregion

}
