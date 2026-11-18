using JKFrame;
using UnityEngine;

/// <summary>客户端启动入口：热更新成功后创建常驻客户端服务。</summary>
public class ClientLaunch : MonoBehaviour
{
    void Start()
    {
        Application.targetFrameRate = 60;
        // ClientGlobal 依赖热更程序集，必须等下载和程序集加载完成再实例化。
        GetComponent<HotUpdateSystem>().StartHotUpdate(null, (bool succeed) =>
        {
            if (succeed)
            {
                OnHotUpdateSucceed();
            }
        });
    }

    private void OnHotUpdateSucceed()
    {
        // 旧的直接初始化方式已停用；当前由 ClientGlobal 统一管理网络连接。
        //ResSystem.InstantiateGameObject<NetManager>("NetworkManager").Init(true);
        ResSystem.InstantiateGameObject("ClientGlobal");
    }
}
