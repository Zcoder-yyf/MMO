using System;
using System.Collections;
using JKFrame;
using UnityEngine;

/// <summary>
/// 服务端弹体生命周期：登记AOI后按配置移动，在命中或超时后回收网络对象。
/// </summary>
public class BulletServerController : MonoBehaviour, IBulletServerController
{
    private float timer;
    public BulletController mainController { get; private set; }

    private Vector2Int currentAOICoord;
    private AttackData attackData;
    private BulletConfig config => mainController.config;
    private Coroutine spawnCoroutine;
    private bool aoiRegistered;
    private bool hitProcessed;
    private bool isMonsterBullet;
    private IHitTarget shooter;
    public void FirstInit()
    {
        mainController = GetComponent<BulletController>();
    }

    public void Init()
    {
    }

    // 发射方在NetworkSpawn前注入本次伤害和阵营层；通用无参Init不负责这些参数。
    public void Init(AttackData attackData, string layer, IHitTarget shooter = null)
    {
        this.timer = config.time;
        this.attackData = attackData;
        this.shooter = shooter;
        isMonsterBullet = layer == "MonsterWeapon";
        gameObject.layer = LayerMask.NameToLayer(layer);
        isSpawned = false;
        hitProcessed = false;
    }

    private bool isSpawned;
    public void OnNetworkSpawn()
    {
        if (spawnCoroutine != null || aoiRegistered) return;
        spawnCoroutine = StartCoroutine(DoOnNetworkSpawn());
    }

    private IEnumerator DoOnNetworkSpawn()
    {
        yield return null;
        spawnCoroutine = null;
        if (!gameObject.activeInHierarchy || !mainController.NetworkObject.IsSpawned || hitProcessed) yield break;
        currentAOICoord = AOIManager.Instance.GetCoordByWorldPosition(transform.position);
        AOIManager.Instance.InitServerObject(mainController.NetworkObject, currentAOICoord);
        aoiRegistered = true;
        isSpawned = true;
        mainController.OnReleaseClientRpc();
    }

    private void Update()
    {
        // 等待AOI登记与释放通知完成后，才开始推进弹体寿命和位置。
        if (!isSpawned || hitProcessed)
            return;
        timer -= Time.deltaTime;
        transform.Translate(config.moveSpeed * Time.deltaTime * Vector3.forward, Space.Self);
        UpdateAOI();
        if (timer <= 0)
        {
            Destroy();
        }
    }

    private void UpdateAOI()
    {
        Vector2Int newCoord = AOIManager.Instance.GetCoordByWorldPosition(transform.position);
        AOIManager.Instance.UpdateServerObjectChunkCoord(mainController.NetworkObject, currentAOICoord, newCoord);
        currentAOICoord = newCoord;
    }

    private void Destroy()
    {
        isSpawned = false;
        hitProcessed = true;
        if (mainController.NetworkObject.IsSpawned)
            NetManager.Instance.DestroyObject(mainController.NetworkObject);
    }

    public void OnNetworkDespawn()
    {
        isSpawned = false;
        hitProcessed = true;
        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
        if (aoiRegistered)
        {
            aoiRegistered = false;
            AOIManager.Instance.RemoveServerObject(mainController.NetworkObject, currentAOICoord);
        }
        shooter = null;
    }

    private void OnTriggerStay(Collider other)
    {
        if (!isSpawned || hitProcessed || !mainController.NetworkObject.IsSpawned) return;
        IHitTarget target = other.GetComponentInParent<IHitTarget>();
        if (target == null || ReferenceEquals(target, shooter) || (isMonsterBullet && target is MonsterServerController)) return;

        // 先锁定本次结算，防止多个碰撞体或伤害回调重入造成重复命中。
        hitProcessed = true;
        Vector3 point = other.ClosestPoint(transform.position);
        try
        {
            target.BeHit(attackData);
            mainController.OnHitClientRpc(point);
        }
        finally
        {
            Destroy();
        }
    }
}