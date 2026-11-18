using UnityEngine;

/// <summary>
/// 起跳动画驱动竖直根位移，叠加空中水平输入，动画阶段结束后转入下降。
/// </summary>
public class PlayerJumpState : PlayerStateBase
{
    public override void Enter()
    {
        serverController.inputData.jump = false;
        serverController.PlayAnimation("JumpStart");
        serverController.mainController.View.rootMotionAction += (OnRootMotion);
    }

    public override void Update()
    {
        if (serverController.CheckAnimationState("JumpStart", out float time) && time >= 0.95f)
        {
            serverController.ChangeState(PlayerState.AirDown);
        }
    }

    private void OnJumpStartEnd()
    {
        serverController.ChangeState(PlayerState.AirDown);
    }

    // 离开起跳阶段立即撤销根运动回调，避免下落状态继续叠加起跳位移。
    public override void Exit()
    {
        serverController.mainController.View.rootMotionAction -= (OnRootMotion);
    }

    private void OnRootMotion(Vector3 deltaPosition, Quaternion deltaQuaternion)
    {
        Vector3 moveDir = serverController.inputData.moveDir;
        moveDir.y = 0f;
        moveDir = moveDir.normalized;
        if (moveDir != Vector3.zero)
        {
            mainController.View.transform.rotation = Quaternion.RotateTowards(mainController.View.transform.rotation, Quaternion.LookRotation(moveDir), serverController.rotateSpeed * Time.deltaTime);
        }

        // 水平移动统一使用空中速度，竖直移动保留动画每帧的根位移。
        Vector3 horizontalStep = moveDir * serverController.ariMoveSpeed * Time.deltaTime;
        deltaPosition.x = horizontalStep.x;
        deltaPosition.z = horizontalStep.z;
        deltaPosition.y *= serverController.jumpHeightMultiply;
        serverController.characterController.Move(deltaPosition);
        serverController.UpdateAOICoord();
    }
}
