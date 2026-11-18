using System.Collections;
using JKFrame;
using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// 玩家和怪物共用的服务端角色基类，统一组件引用、状态机生命周期、AOI登记与动画入口。
/// </summary>
public abstract class CharacterServerControllerBase<M> : MonoBehaviour, ICharacterServerController, IStateMachineOwner where M : CharacterControllerBase
{
    #region 组件引用与网络生命周期

    public M mainController { get; private set; }

    public Animator animator { get; private set; }

    public NetworkAnimator networkAnimator { get; private set; }

    public Vector2Int currentAOICoord { get; protected set; }

    public WeaponController weapon { get; protected set; }

    protected StateMachine stateMachine;
    private Coroutine aoiInitCoroutine;
    private bool aoiInitialized;
    public int skillConfigIndex { get; set; }

    public SkillConfig skillConfig { get => mainController.skillConfigList[skillConfigIndex]; }

    public virtual void FirstInit()
    {
        this.mainController = GetComponent<M>();
        animator = mainController.CharacterView.GetComponent<Animator>();
        // 服务端即使没有可见相机，也需要动画时间和事件继续推进状态逻辑。
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        networkAnimator = animator.GetComponent<NetworkAnimator>();
        stateMachine = new StateMachine();
        mainController.SetSideController(this);
    }

    public virtual void Init()
    {
        stateMachine ??= ResSystem.GetOrNew<StateMachine>();
        // 池中角色可能仍停在死亡或攻击姿态；重绑默认状态后再开始新一轮网络生成。
        if (animator != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        // 保留初始动画缓存，避免出生阶段重复触发尚在初始化的子NetworkAnimator。
        currentAnimation = "Idle";
    }

    public virtual void OnNetworkSpawn()
    {
        stateMachine.Init(this);
        aoiInitCoroutine = StartCoroutine(DoInitAOI());
    }

    public virtual void OnNetworkDespawn()
    {
        if (aoiInitCoroutine != null)
        {
            StopCoroutine(aoiInitCoroutine);
            aoiInitCoroutine = null;
        }

        // 先取消延迟登记，再按是否真正登记决定移除，避免对象池复用留下幽灵AOI。
        bool removeAOI = aoiInitialized;
        aoiInitialized = false;
        stateMachine?.Destroy();
        stateMachine = null;
        if (removeAOI)
            OnRemoveAOI();
    }

    #endregion

    #region AOI生命周期

    private IEnumerator DoInitAOI()
    {
        // 延后一帧读取生成后的真实位置，保证初次登记使用最新坐标。
        yield return null;
        aoiInitCoroutine = null;
        currentAOICoord = AOIManager.Instance.GetCoordByWorldPosition(transform.position);
        OnInitAOI();
        aoiInitialized = true;
    }

    public void UpdateAOICoord()
    {
        if (!aoiInitialized)
            return;
        Vector2Int newCoord = AOIManager.Instance.GetCoordByWorldPosition(transform.position);
        if (newCoord == currentAOICoord)
            return;
        // 回调读取旧坐标，完成 AOI 迁移后再保存新坐标。
        OnUpdateAOI(newCoord);
        currentAOICoord = newCoord;
    }

    protected abstract void OnInitAOI();
    protected abstract void OnRemoveAOI();
    protected abstract void OnUpdateAOI(Vector2Int newCoord);

    #endregion

    #region 动画

    private string currentAnimation;
    public void PlayAnimation(string animationName)
    {
        if (currentAnimation == animationName)
            return;
        currentAnimation = animationName;
        networkAnimator.SetTrigger(animationName);
    }

    public bool CheckAnimationState(string stateName, out float normalizedTime)
    {
        // 过渡期间优先读取目标状态，避免把上一动画的进度当作当前阶段。
        AnimatorStateInfo nextInfo = animator.GetNextAnimatorStateInfo(0);
        if (nextInfo.IsName(stateName))
        {
            normalizedTime = nextInfo.normalizedTime;
            return true;
        }

        AnimatorStateInfo currentInfo = animator.GetCurrentAnimatorStateInfo(0);
        normalizedTime = currentInfo.normalizedTime;
        return currentInfo.IsName(stateName);
    }

    #endregion

}
