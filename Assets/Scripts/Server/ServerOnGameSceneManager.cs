using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 游戏场景的服务端初始化顺序：数据库、AOI、连接业务、地图与刷怪。
/// </summary>
public class ServerOnGameSceneManager : MonoBehaviour
{
    void Start()
    {
        DatabaseManager.Instance.Init();
        AOIManager.Instance.Init();
        GetComponent<ClientsManager>().Init();
        ServerMapManager.Instance.Init();
    }
}
