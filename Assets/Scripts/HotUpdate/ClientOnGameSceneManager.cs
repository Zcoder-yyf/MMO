using System.Collections;
using JKFrame;
using UnityEngine;

/// <summary>
/// 游戏场景的客户端装配入口：初始化表现管理器，发送进场请求并等待加载就绪。
/// </summary>
public class ClientOnGameSceneManager : MonoBehaviour
{
    void Start()
    {
        // 先注册客户端管理器和消息监听，再发进场请求，避免错过网络实体的出生通知。
        ClientsMapManager.Instance.Init();
        MonsterClientManager.Instance.Init();
        PlayerManager.Instance.Init();
        StartCoroutine(LoadGame());
    }

    private IEnumerator LoadGame()
    {
        UI_LoadingWindow loadingWindow = UISystem.Show<UI_LoadingWindow>();
        loadingWindow.Set("Loading...");
        // 进场请求驱动服务端生成玩家；加载界面随后分别等待地形和本机玩家。
        NetMessageManager.Instance.SendMessageToServer(MessageType.C_S_EnterGame, default(C_S_EnterGame));
        //准备界面进度
        float progress = 0;
        //地图没加载完成，就继续等待
        while (!ClientsMapManager.Instance.IsLoadingCompleted())
        {
            yield return CoroutineTool.WaitForFrame();
            if (progress < 99)
            {
                progress += 0.5f;
                loadingWindow.UpdateProgress(progress, 100);
            }
        }

        //地图完成后，把界面进度设置为 99.5f
        progress = 99.5f;
        loadingWindow.UpdateProgress(progress, 100);
        //最后一点进度留给本机玩家的准备过程。
        while (!PlayerManager.Instance.IsLoadingCompleted())
        {
            yield return CoroutineTool.WaitForEndOfFrame();
        }

        progress = 100;
        loadingWindow.UpdateProgress(progress, 100);
        UISystem.Close<UI_LoadingWindow>();
        UISystem.Show<UI_ChatWindow>();
    }
}
