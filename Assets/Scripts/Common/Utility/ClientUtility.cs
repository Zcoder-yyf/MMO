using JKFrame;
using UnityEngine;

/// <summary>
/// 客户端界面的小型查询工具，统一空格子资源键和窗口激活状态判断。
/// </summary>
public static class ClientUtility
{
    public const string emptySlotPath = "UI_EmptySlot";
    public static bool GetWindowActiveState<T>(out T window)
        where T : UI_WindowBase
    {
        window = UISystem.GetWindow<T>();
        return !(window == null || !window.gameObject.activeInHierarchy);
    }
}
