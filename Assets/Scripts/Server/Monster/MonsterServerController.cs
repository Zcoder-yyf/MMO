using JKFrame;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.XR;

/// <summary>
/// 怪物权威控制器：驱动AI状态、寻路、AOI与伤害结算，负责技能执行和死亡回收。
/// </summary>
public class MonsterServerController : CharacterServerControllerBase<MonsterController>, IMonsterServerController, IStateMachineOwner, IHitTarget
{
    #region 组件初始化与状态发布

    public const float recoverHPRate = 0.2f;
    public const float attackRotateSpeed = 1000f;
    public NavMeshAgent navMeshAgent { get; private set; }

    public CharacterController characterController { get; private set; }

    public MonsterSpawner monsterSpawner { get; private set; }

    public MonsterConfig monsterConfig { get => mainController.monsterConfig; }

    private int indexAtSpawner;
    public override void FirstInit()
    {
        base.FirstInit();
        navMeshAgent = GetComponent<NavMeshAgent>();
        characterController = GetComponent<CharacterController>();
        weapon = GetComponentInChildren<WeaponController>();
        weapon?.Init("MonsterWeapon", OnHit);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        mainController.currentHp.Value = monsterConfig.maxHp;
        ChangeState(MonsterState.Idle);
    }

    public void SetMonsterSpawner(MonsterSpawner monsterSpawner, int indexAtSpawner)
    {
        this.monsterSpawner = monsterSpawner;
        this.indexAtSpawner = indexAtSpawner;
    }

    public void ChangeState(MonsterState newState)
    {
        // 先发布权威状态，再进入对应状态对象，客户端据此更新本地表现。
        mainController.currentState.Value = newState;
        switch (newState)
        {
            case MonsterState.Idle:
                stateMachine.ChangeState<MonsterIdleState>();
                break;
            case MonsterState.Patrol:
                stateMachine.ChangeState<MonsterPatrolState>();
                break;
            case MonsterState.Pursuit:
                stateMachine.ChangeState<MonsterPursuitState>();
                break;
            case MonsterState.Damage:
                stateMachine.ChangeState<MonsterDamageState>();
                break;
            case MonsterState.Attack:
                stateMachine.ChangeState<MonsterAttackState>();
                break;
            case MonsterState.Die:
                stateMachine.ChangeState<MonsterDieState>();
                break;
        }
    }

    #endregion

    #region AOI

    protected override void OnInitAOI()
    {
        AOIManager.Instance.InitServerObject(mainController.NetworkObject, currentAOICoord);
    }

    protected override void OnRemoveAOI()
    {
        AOIManager.Instance.RemoveServerObject(mainController.NetworkObject, currentAOICoord);
    }

    protected override void OnUpdateAOI(Vector2Int newCoord)
    {
        AOIManager.Instance.UpdateServerObjectChunkCoord(mainController.NetworkObject, currentAOICoord, newCoord);
    }

    #endregion

    #region 移动控制

    public void StartMove()
    {
        navMeshAgent.enabled = true;
    }

    public void StopMove()
    {
        navMeshAgent.enabled = false;
    }

    public Vector3 GetPatrolPoint()
    {
        return monsterSpawner.GetPatrolPoint();
    }

    #endregion

    #region 搜索玩家

    private float lastSearchPlayerTime;
    private Collider[] hitCollider = new Collider[1];
    private const float searchPlayerInterval = 0.5f;
    public PlayerServerController SearchPlayer(bool checkTime = true)
    {
        if (checkTime)
        {
            if (Time.time - lastSearchPlayerTime < searchPlayerInterval)
                return null;
            lastSearchPlayerTime = Time.time;
        }

        int count = Physics.OverlapSphereNonAlloc(transform.position + new Vector3(0, 1, 0), monsterConfig.searchPlayerRange, hitCollider, ServerGlobal.Instance.PlayerLayerMask);
        PlayerServerController player = count > 0 ? hitCollider[0].GetComponentInParent<PlayerServerController>() : null;
        return player;
    }

    #endregion

    #region 战斗

    public override void Init()
    {
        base.Init();
        SetTargetPlayer(null);
    }

    public PlayerServerController targetPlayer { get; private set; }

    public void SetTargetPlayer(PlayerServerController targetPlayer)
    {
        this.targetPlayer = targetPlayer;
    }

    public bool CheckTargetPlayer()
    {
        if (targetPlayer != null)
        {
            if (targetPlayer.Living)
            {
                return true;
            }
            else
                SetTargetPlayer(null);
        }

        return false;
    }

    public bool BeHit(AttackData attackData)
    {
        // 致死后拒绝继续结算命中，攻击方只会在第一次致死结果中获得击杀反馈。
        if (mainController.currentHp.Value <= 0)
            return false;
        float hp = mainController.currentHp.Value;
        hp -= attackData.attackValue;
        if (hp < 0)
            hp = 0;
        mainController.currentHp.Value = hp;
        if (hp <= 0)
        {
            ChangeState(MonsterState.Die);
            return true;
        }
        else
        {
            ChangeState(MonsterState.Damage);
            ((MonsterDamageState)stateMachine.currStateObj).SetAttackData(attackData);
            return false;
        }
    }

    public void RecoverHp()
    {
        float hp = mainController.currentHp.Value;
        if (hp < monsterConfig.maxHp)
        {
            hp = Mathf.Min(monsterConfig.maxHp, hp + monsterConfig.maxHp * recoverHPRate * Time.deltaTime);
            mainController.currentHp.Value = hp;
        }
    }

    private float lastAttackTime;
    public bool CheckAttack()
    {
        return Time.time - lastAttackTime > monsterConfig.attackCD;
    }

    public void OnAttack()
    {
        lastAttackTime = Time.time;
    }

    public void OnHit(IHitTarget target, Vector3 point)
    {
        if (mainController.currentHp.Value <= 0 || mainController.currentState.Value != MonsterState.Attack ||
            !(target is PlayerServerController player) || !player.Living) return;

        //服务端只处理伤害
        AttackData attackData = new AttackData{attackValue = skillConfig.attackValueMultiple * monsterConfig.attackValue, repelDistance = skillConfig.repelDistance, repelTime = skillConfig.repelTime, sourcePosition = transform.position, };
        mainController.PlaySkillHitEffectClientRpc(point);
        target.BeHit(attackData);
    }

    public void Die()
    {
        if (!mainController.NetworkObject.IsSpawned) return;
        MonsterSpawner spawner = monsterSpawner;
        int slot = indexAtSpawner;
        NetManager.Instance.DestroyObject(mainController.NetworkObject);
        // 只释放仍归属于本怪物的槽位，避免迟到回调清除已经补出的新实例。
        spawner?.OnMonsterDie(slot, this);
    }

    public void Shoot()
    {
        if (mainController.currentHp.Value <= 0 || mainController.currentState.Value != MonsterState.Attack || !CheckTargetPlayer()) return;

        Vector3 pos = transform.TransformPoint(skillConfig.SkillBullet.offset);
        Vector3 dir = targetPlayer.centerPos - pos;
        BulletServerController bullet = NetManager.Instance.SpawnObject<BulletServerController>(NetManager.ServerClientId, skillConfig.SkillBullet.prefab, pos, Quaternion.LookRotation(dir));
        AttackData attackData = new AttackData{attackValue = skillConfig.attackValueMultiple * monsterConfig.attackValue, repelDistance = skillConfig.repelDistance, repelTime = skillConfig.repelTime, sourcePosition = transform.position, };
        bullet.Init(attackData, "MonsterWeapon", this);
        bullet.mainController.NetworkObject.SpawnWithOwnership(NetManager.ServerClientId);
    }

    #endregion

}
