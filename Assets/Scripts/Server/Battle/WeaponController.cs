using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 在动画指定的伤害窗口内检测触发器，同一目标在一个窗口内只通知一次。
/// </summary>
public class WeaponController : MonoBehaviour
{
    private new Collider collider;
    private HashSet<IHitTarget> hitTargets = new HashSet<IHitTarget>();
    private Action<IHitTarget, Vector3> onHitAction;
    private bool isMonsterWeapon;
    public void Init(string layer, Action<IHitTarget, Vector3> onHit)
    {
        this.onHitAction = onHit;
        isMonsterWeapon = layer == "MonsterWeapon";
        gameObject.layer = LayerMask.NameToLayer(layer);
        collider = GetComponent<Collider>();
        StopHit();
    }

    public void StartHit()
    {
        if (collider != null)
            collider.enabled = true;
    }

    public void StopHit()
    {
        if (collider != null)
            collider.enabled = false;
        hitTargets.Clear();
    }

    private void OnTriggerStay(Collider other)
    {
        if (collider == null || !collider.enabled) return;
        IHitTarget target = other.GetComponentInParent<IHitTarget>();
        // 武器可能与自己的受击体重叠；怪物受击体的层配置也不能绕过阵营限制。
        if (target == null || ReferenceEquals(target, GetComponentInParent<IHitTarget>()) ||
            (isMonsterWeapon && target is MonsterServerController)) return;
        if (!hitTargets.Contains(target))
        {
            // 先登记已命中目标，持续重叠的触发器就不会在同一伤害窗口反复结算。
            hitTargets.Add(target);
            Vector3 point = other.ClosestPoint(transform.position); //命中点
            onHitAction?.Invoke(target, point);
        }
    }
}