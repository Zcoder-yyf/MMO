using System;
using UnityEngine;

/// <summary>
/// 玩家服务端权威入口：缓存输入意图、驱动状态机，结算武器伤害并发布角色状态。
/// </summary>
public class PlayerServerController : CharacterServerControllerBase<PlayerController>, IPlayerServerController, IHitTarget
{
    #region 输入缓存、组件与装备初始化

    // 缓存客户端意图，是否采纳由服务端当前状态决定。
    public class InputData
    {
        public Vector3 moveDir;
        public bool jump;
        public bool attack;
    }

    public float rootMotionMoveSpeedMultiply { get; private set; }

    public float ariMoveSpeed { get; private set; }

    public float gravity { get; private set; }

    public float rotateSpeed { get; private set; }

    public float jumpHeightMultiply { get; private set; }

    public CharacterController characterController { get; private set; }

    public InputData inputData { get; private set; }

    public WeaponConfig weaponConfig { get; private set; }

    public bool Living => gameObject.activeInHierarchy && mainController.currentHp.Value > 0;
    public Vector3 centerPos => transform.position + new Vector3(0, 1f, 0);
    public override void FirstInit()
    {
        base.FirstInit();
        characterController = GetComponent<CharacterController>();
        inputData = new InputData();
        var config = ServerGlobal.Instance.ServerConfig;
        rootMotionMoveSpeedMultiply = config.rootMotionMoveSpeedMultiply;
        ariMoveSpeed = config.PlayerAriMoveSpeed;
        gravity = config.playerGravity;
        rotateSpeed = config.playerRotateSpeed;
        jumpHeightMultiply = config.playerJumpHeightMultiply;
        mainController.onUpdateWeaponObjectAction += MainController_onUpdateWeaponObjectAction;
    }

    public override void Init()
    {
        base.Init();
        inputData.moveDir = Vector3.zero;
        inputData.jump = false;
        inputData.attack = false;
        skillConfigIndex = -1; //为了首次攻击 +1 后为0
    }

    private void MainController_onUpdateWeaponObjectAction(GameObject obj)
    {
        weapon?.StopHit();
        if (obj == null)
        {
            weapon = null;
            weaponConfig = null;
            inputData.attack = false;
            return;
        }

        if (!obj.TryGetComponent(out WeaponController temp))
        {
            temp = obj.AddComponent<WeaponController>();
        }

        weapon = temp;
        weapon.Init("PlayerWeapon", OnHit);
        weaponConfig = ServerResSystem.GetItemConfig<WeaponConfig>(mainController.usedWeaponName.Value.ToString());
    }

    #endregion

    #region 网络

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        ChangeState(PlayerState.Idle);
    }

    protected override void OnInitAOI()
    {
        AOIManager.Instance.InitClient(mainController.OwnerClientId, currentAOICoord);
    }

    protected override void OnRemoveAOI()
    {
        AOIManager.Instance.RemoveClient(mainController.OwnerClientId, currentAOICoord);
    }

    protected override void OnUpdateAOI(Vector2Int newCoord)
    {
        AOIManager.Instance.UpdateClientChunkCoord(mainController.OwnerClientId, currentAOICoord, newCoord);
    }

    #endregion

    #region 响应客户端的输入

    public void ReceiveMoveInput(Vector3 moveDir)
    {
        if (float.IsNaN(moveDir.x) || float.IsInfinity(moveDir.x) || float.IsNaN(moveDir.y) || float.IsInfinity(moveDir.y) ||
            float.IsNaN(moveDir.z) || float.IsInfinity(moveDir.z)) return;
        moveDir.y = 0;
        inputData.moveDir = Living ? moveDir.normalized : Vector3.zero;
    }

    public void ReceiveJumpInput()
    {
        switch (mainController.currentState.Value)
        {
            case PlayerState.Idle:
            case PlayerState.Move:
                inputData.jump = true;
                break;
            default:
                inputData.jump = false;
                break;
        }
    }

    public void ReceiveAttackInput(bool value)
    {
        if (value && (weapon == null || weaponConfig == null || mainController.skillConfigList == null || mainController.skillConfigList.Count == 0))
        {
            inputData.attack = false;
            return;
        }

        switch (mainController.currentState.Value)
        {
            case PlayerState.Idle:
            case PlayerState.Move:
            case PlayerState.Attack:
                inputData.attack = value;
                break;
            default:
                inputData.attack = false;
                break;
        }
    }

    #endregion

    #region 权威状态发布与状态机切换

    public void ChangeState(PlayerState newState)
    {
        if (newState == PlayerState.BeHit || newState == PlayerState.Die)
        {
            inputData.jump = false;
            inputData.attack = false;
        }
        if (newState == PlayerState.Die) inputData.moveDir = Vector3.zero;

        // 将服务端状态同步给客户端，允许初始化完成后的玩家读取输入。
        mainController.currentState.Value = newState;
        switch (newState)
        {
            case PlayerState.Idle:
                stateMachine.ChangeState<PlayerIdleState>();
                break;
            case PlayerState.Move:
                stateMachine.ChangeState<PlayerMoveState>();
                break;
            case PlayerState.Jump:
                stateMachine.ChangeState<PlayerJumpState>();
                break;
            case PlayerState.AirDown:
                stateMachine.ChangeState<PlayerAirDownState>();
                break;
            case PlayerState.Attack:
                stateMachine.ChangeState<PlayerAttackState>();
                break;
            case PlayerState.BeHit:
                stateMachine.ChangeState<PlayerBeHitState>();
                break;
            case PlayerState.Die:
                stateMachine.ChangeState<PlayerDieState>();
                break;
        }
    }

    #endregion

    #region 战斗

    public void OnHit(IHitTarget target, Vector3 point)
    {
        if (!Living || mainController.currentState.Value != PlayerState.Attack || target == null || weaponConfig == null) return;

        // 由服务端计算伤害，命中表现通过RPC通知客户端。
        AttackData attackData = new AttackData()
        {attackValue = skillConfig.attackValueMultiple * weaponConfig.attackValue, repelDistance = skillConfig.repelDistance, repelTime = skillConfig.repelTime, sourcePosition = transform.position};
        mainController.PlaySkillHitEffectClientRpc(point);
        if (target.BeHit(attackData) && target is MonsterServerController monster)
        {
            string monsterId = monster.mainController.monsterConfig.name;
            // 击杀任务归属于实际发动本次致死攻击的角色所有者。
            ClientsManager.Instance.CheckAndAddStruckDownTaskProgress(mainController.OwnerClientId, monsterId);
        }
    }

    public bool BeHit(AttackData attackData)
    {
        // 只有本次伤害将正生命降到0时，才向攻击方报告一次致死。
        if (mainController.currentState.Value == PlayerState.Die || mainController.currentHp.Value <= 0) return false;
        AddHp(-attackData.attackValue);
        bool died = mainController.currentHp.Value <= 0;
        ChangeState(died ? PlayerState.Die : PlayerState.BeHit);
        return died;
    }

    public void AddHp(float add)
    {
        float hp = mainController.currentHp.Value;
        hp = Mathf.Clamp(hp + add, 0, ServerGlobal.Instance.ServerConfig.playerMaxHp);
        mainController.currentHp.Value = hp;
    }

    public void OnDieAnimationEnd()
    {
        if (mainController.currentState.Value != PlayerState.Die) return;
        ClientsManager.Instance.OnPlayerDie(this);
        ChangeState(PlayerState.Idle);
    }

    #endregion

}
