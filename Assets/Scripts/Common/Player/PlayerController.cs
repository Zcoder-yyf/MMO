using System;
using JKFrame;
using Unity.Netcode;
using UnityEngine;
using Unity.Collections;

/// <summary>
/// 玩家的共享网络实体，维护同步状态和武器，并把拥有者输入路由到服务端。
/// </summary>
public partial class PlayerController : CharacterControllerBase<PlayerView, IPlayerClientController, IPlayerServerController>
{
    #region 静态成员

    // 由各端启动代码注入武器资源获取方式，避免 Common 引用客户端或服务端资源配置。
    private static Func<string, GameObject> getWeapomFunc;
    public static void SetGetWeaponFunc(Func<string, GameObject> func)
    {
        getWeapomFunc = func;
    }

    #endregion

    #region 同步状态与武器表现

    // 服务端写入网络变量；生成时应用初值，随后通过变化回调更新本地武器对象。
    public NetVarible<PlayerState> currentState = new NetVarible<PlayerState>(PlayerState.None);
    public NetVarible<FixedString32Bytes> usedWeaponName = new NetVarible<FixedString32Bytes>();
    public NetVarible<FixedString32Bytes> playerName = new NetVarible<FixedString32Bytes>();
    public override void OnNetworkSpawn()
    {
#if !UNITY_SERVER || UNITY_EDITOR
        if (IsClient)
            EventSystem.TypeEventTrigger(new SpawnPlayerEvent()
            {newPlayer = this});
#endif
        base.OnNetworkSpawn();
        usedWeaponName.OnValueChanged = OnUsedWeaponNameChanged;
        UpdateWeaponObject(usedWeaponName.Value.ToString());
    }

    private void OnUsedWeaponNameChanged(FixedString32Bytes previousValue, FixedString32Bytes newValue)
    {
        UpdateWeaponObject(newValue.ToString());
    }

    public event Action<GameObject> onUpdateWeaponObjectAction;
    private void UpdateWeaponObject(string weaponId)
    {
        GameObject weaponGameObject = string.IsNullOrWhiteSpace(weaponId) || getWeapomFunc == null ? null : getWeapomFunc.Invoke(weaponId);
        view.SetWeapon(weaponGameObject);
        onUpdateWeaponObjectAction?.Invoke(weaponGameObject);
    }

    #endregion

    // 只允许对象拥有者提交输入；实际状态切换和位移仍在服务端控制器执行。

    #region ServerRpc

    //相当于调用服务端上的自身本体
    [ServerRpc(RequireOwnership = true)]
    public void SendInputMoveDirServerRpc(Vector3 moveDir)
    {
#if UNITY_SERVER || UNITY_EDITOR
        serverController.ReceiveMoveInput(moveDir);
#endif
    }

    [ServerRpc(RequireOwnership = true)]
    public void SendJumpInputServerRpc()
    {
#if UNITY_SERVER || UNITY_EDITOR
        serverController.ReceiveJumpInput();
#endif
    }

    [ServerRpc(RequireOwnership = true)]
    public void SendAttackInputServerRpc(bool value)
    {
#if UNITY_SERVER || UNITY_EDITOR
        serverController.ReceiveAttackInput(value);
#endif
    }

    #endregion

}

//客户端
public partial class PlayerController
{
} //服务端

#if UNITY_SERVER || UNITY_EDITOR
public partial class PlayerController : IStateMachineOwner
{
    // 服务端修改同步标识，双端统一由 usedWeaponName 的变化更新武器表现。
    public void UpdateWeaponNetVar(string weaponId)
    {
        usedWeaponName.Value = weaponId;
    }
}
#endif
