using System;
using Sirenix.OdinInspector;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor.Animations;

#endif
/// <summary>
/// 接收角色动画事件与根运动，再通过事件交给当前端的控制逻辑。
/// </summary>
public abstract class CharacterViewBase : SerializedMonoBehaviour
{
    #region 服务端根运动转发

#if UNITY_SERVER || UNITY_EDITOR
    [SerializeField]
    private Animator animator;
    public event Action<Vector3, Quaternion> rootMotionAction;
    protected virtual void OnAnimatorMove()
    {
        rootMotionAction?.Invoke(animator.deltaPosition, animator.deltaRotation);
    }

#endif

    #endregion

    #region 动画事件转发

    // 方法名与 AnimationClip 事件绑定；View 只转发，移动、命中与发射由订阅者处理。
    public event Action footStepAction;
    public event Action startSkillHitAction;
    public event Action stopSkillHitAction;
    public event Action shootAction;
    protected void FootStep()
    {
        footStepAction?.Invoke();
    }

    protected void StartSkillHit()
    {
        startSkillHitAction?.Invoke();
    }

    protected void StopSkillHit()
    {
        stopSkillHitAction?.Invoke();
    }

    protected void Shoot()
    {
        shootAction?.Invoke();
    }

    #endregion

    #region 编辑器动画配置

#if UNITY_EDITOR
    [Button("Set Animator Setting")]
    [ContextMenu(nameof(SetAnimatorSettings))]
    public void SetAnimatorSettings()
    {
        AnimatorController animatorController = (AnimatorController)GetComponentInChildren<Animator>().runtimeAnimatorController;
        // 以状态名生成 Trigger，并重建 Any State 入口；这是会写回 Controller 资源的编辑器操作。
        animatorController.parameters = null;
        AnimatorStateMachine stateMachine = animatorController.layers[0].stateMachine;
        stateMachine.anyStateTransitions = null;
        foreach (ChildAnimatorState state in stateMachine.states)
        {
            string triggerName = state.state.name;
            AnimatorControllerParameter parameter = new AnimatorControllerParameter{name = triggerName, type = AnimatorControllerParameterType.Trigger};
            animatorController.AddParameter(parameter);
            AnimatorStateTransition transition = stateMachine.AddAnyStateTransition(state.state);
            transition.AddCondition(AnimatorConditionMode.If, 0.0f, triggerName);
        }

        UnityEditor.EditorUtility.SetDirty(animatorController);
        UnityEditor.AssetDatabase.SaveAssetIfDirty(animatorController);
    }
#endif

    #endregion

}
