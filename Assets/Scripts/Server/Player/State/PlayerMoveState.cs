#if UNITY_SERVER || UNITY_EDITOR
using UnityEngine;

/// <summary>
/// 地面移动状态：通过动画根运动推动角色控制器，并响应攻击与起跳。
/// </summary>
public class PlayerMoveState : PlayerStateBase
{
    public override void Enter()
    {
        serverController.PlayAnimation("Move");
        serverController.mainController.View.rootMotionAction += (OnRootMotion);
    }

    public override void Update()
    {
        if (serverController.inputData.attack)
        {
            serverController.ChangeState(PlayerState.Attack);
            return;
        }

        if (serverController.inputData.jump)
        {
            serverController.ChangeState(PlayerState.Jump);
            return;
        }

        if (serverController.inputData.moveDir == Vector3.zero)
        {
            serverController.ChangeState(PlayerState.Idle);
            return;
        }

        //旋转
        mainController.View.transform.rotation = Quaternion.RotateTowards(mainController.View.transform.rotation, Quaternion.LookRotation(serverController.inputData.moveDir), Time.deltaTime * serverController.rotateSpeed);
    }

    public override void Exit()
    {
        serverController.mainController.View.rootMotionAction -= (OnRootMotion);
    }

    private void OnRootMotion(Vector3 deltaPosition, Quaternion deltaRotation)
    {
        serverController.animator.speed = serverController.rootMotionMoveSpeedMultiply;
        deltaPosition.y -= 9.8f * Time.deltaTime; //模拟重力
        // 动画提供的每帧位移只在服务端应用，随后刷新跨格可见性。
        serverController.characterController.Move(deltaPosition);
        if (deltaPosition != Vector3.zero)
        {
            serverController.UpdateAOICoord();
        }
    }
}
#endif
