using UnityEngine;

// Both builds retain this identity; the server does not depend on client NPC UI scripts.
/// <summary>
/// 双端保留的 NPC 身份与交互距离锚点，让服务端无需依赖客户端 NPC 界面脚本。
/// </summary>
public class TaskNpcAnchor : MonoBehaviour
{
    [SerializeField]
    private string npcId;
    [SerializeField]
    private float interactionDistance = 4f;
    public string NpcId => npcId;
    public bool IsInRange(Vector3 playerPosition)
    {
        float distance = Mathf.Max(0f, interactionDistance);
        // 用世界坐标的平方距离比较，避免每次交互校验开方。
        return (playerPosition - transform.position).sqrMagnitude <= distance * distance;
    }
}
