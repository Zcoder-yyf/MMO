using System;
using System.Collections.Generic;
using Unity.Netcode;

/// <summary>
/// 共享网络实体，根据当前端登记的类型创建控制器并转发 NGO 生命周期。
/// </summary>
public class NetworkEntityBase : NetworkBehaviour
{
    public INetworkController sideController { get; protected set; }

    //Key Entity 类型 Value sideController类型
    public static Dictionary<Type, Type> sideControllerTypeDic = new Dictionary<Type, Type>();

    #region 当前端控制器绑定

    public void SetSideController(INetworkController sideController)
    {
        this.sideController = sideController;
    }

    // 双端启动入口先填好类型映射；首次出池创建控制器，以后只重置该次生命周期。
    public virtual void Init()
    {
        if (sideController == null)
        {
            sideController = (INetworkController)gameObject.AddComponent(sideControllerTypeDic[this.GetType()]);
            sideController.FirstInit();
        }

        sideController.Init();
    }

    #endregion

    #region 网络生成与回收转发

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        sideController.OnNetworkSpawn();
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        sideController.OnNetworkDespawn();
    }

    #endregion

}
