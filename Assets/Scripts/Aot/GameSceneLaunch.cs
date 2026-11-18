using System.Collections;
using JKFrame;
using Unity.Netcode;
using UnityEngine;

/// <summary>场景加载桥接点：网络管理器就绪后通知对应端初始化游戏场景。</summary>
public class GameSceneLaunch : MonoBehaviour
{
    IEnumerator Start()
    {
        while (NetworkManager.Singleton == null)
        {
            yield return CoroutineTool.WaitForFrame();
        }

        EventSystem.TypeEventTrigger<GameSceneLaunchEvent>(default);
        // 事件分发后销毁一次性入口；具体游戏流程由两端场景管理器接管。
        Destroy(gameObject);
    }
}
