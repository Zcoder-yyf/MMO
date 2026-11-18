using Cinemachine;
using JKFrame;
using UnityEngine;

/// <summary>
/// 本机Cinemachine相机控制入口：绑定观察和跟随目标，并切换鼠标轴输入。
/// </summary>
public class CameraController : SingletonMono<CameraController>
{
    [SerializeField]
    private CinemachineFreeLook cinemachine;
    private string xInputAxisName = "Mouse X";
    private string yInputAxisName = "Mouse Y";
    public void Init(Transform cameraLookTarget, Transform cameraFollowTarget)
    {
        cinemachine.LookAt = cameraLookTarget;
        cinemachine.Follow = cameraFollowTarget;
        SetControlState(true);
    }

    public void SetControlState(bool control)
    {
        cinemachine.m_XAxis.m_InputAxisName = control ? xInputAxisName : "";
        cinemachine.m_YAxis.m_InputAxisName = control ? yInputAxisName : "";
        // 关闭输入轴时清掉残留轴值，避免UI打开后相机继续沿上一帧方向转动。
        if (!control)
        {
            cinemachine.m_XAxis.m_InputAxisValue = 0;
            cinemachine.m_YAxis.m_InputAxisValue = 0;
        }

        ImmediatelyPosition();
    }

    public void ImmediatelyPosition()
    {
        if (cinemachine.Follow != null)
        {
            cinemachine.transform.position = cinemachine.Follow.transform.position;
        }
    }
}
