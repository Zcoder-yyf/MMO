using UnityEngine;

/// <summary>
/// 下降阶段按空中输入移动，接地后播放落地动作，再恢复地面状态。
/// </summary>
public class PlayerAirDownState : PlayerStateBase
{
    private bool onEndAnimation;
    public override void Enter()
    {
        onEndAnimation = false;
        serverController.PlayAnimation("JumpLoop");
    }

    public override void Update()
    {
        // 落地动画已经开始后，等待该阶段结束再恢复地面输入状态。
        if (onEndAnimation)
        {
            if (serverController.CheckAnimationState("JumpEnd", out float time) && time >= 0.95f)
            {
                serverController.ChangeState(serverController.inputData.moveDir == Vector3.zero ? PlayerState.Idle : PlayerState.Move);
            }

            return;
        }
        else
        {
            Vector3 inputDir = serverController.inputData.moveDir.normalized * serverController.ariMoveSpeed;
            Vector3 deltaPosition = new Vector3(inputDir.x, serverController.gravity, inputDir.z);
            // 空中转向沿用玩家输入方向，位移仍由服务端角色控制器推进。
            if (inputDir != Vector3.zero)
            {
                mainController.View.transform.rotation = Quaternion.RotateTowards(mainController.View.transform.rotation, Quaternion.LookRotation(inputDir), serverController.rotateSpeed * Time.deltaTime);
            }

            serverController.characterController.Move(deltaPosition * Time.deltaTime);
            serverController.UpdateAOICoord();
            if (serverController.characterController.isGrounded)
            {
                serverController.PlayAnimation("JumpEnd");
                onEndAnimation = true;
            }
        }
    }
}
