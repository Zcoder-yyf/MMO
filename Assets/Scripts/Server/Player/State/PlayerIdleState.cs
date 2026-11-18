#if UNITY_SERVER || UNITY_EDITOR
using UnityEngine;

/// <summary>
/// 地面待机状态：按攻击、跳跃、移动的输入优先级切换，并保持角色向下贴地。
/// </summary>
public class PlayerIdleState : PlayerStateBase
{
    public override void Enter()
    {
        serverController.PlayAnimation("Idle");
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

        if (serverController.inputData.moveDir != Vector3.zero)
        {
            serverController.ChangeState(PlayerState.Move);
            return;
        }

        if (!serverController.characterController.isGrounded)
        {
            serverController.characterController.Move(new Vector3(0, -9.8f * Time.deltaTime, 0));
        }
    }
}
#endif
