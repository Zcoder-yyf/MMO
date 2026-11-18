using JKFrame;
using UnityEngine;

/// <summary>
/// 子弹的客户端表现层：接收命中和发射通知，在对应位置播放音效与特效。
/// </summary>
public class BulletClientController : MonoBehaviour, IBulletClientController
{
    public BulletController mainController { get; private set; }

    private BulletConfig config => mainController.config;
    // 由公共网络实体接入生命周期；客户端只取得主控制器并处理表现。
    public void FirstInit()
    {
        mainController = GetComponent<BulletController>();
    }

    public void Init()
    {
    }

    public void OnNetworkSpawn()
    {
    }

    public void OnNetworkDespawn()
    {
    }

    public void PlayHitEffect(Vector3 point)
    {
        PlayEffect(point, config.hitEffect);
    }

    public void PlayReleaseEffect()
    {
        PlayEffect(transform.position, config.releaseEffect);
    }

    // 特效实例可来自对象池，播放位置由发射点或服务端命中点提供。
    private void PlayEffect(Vector3 point, SkillEffect skillEffect)
    {
        if (skillEffect == null)
            return;
        if (skillEffect.audio != null)
        {
            AudioSystem.PlayOneShot(skillEffect.audio, point);
        }

        if (skillEffect.prefab != null)
        {
            GameObject effectObj = GlobalUtility.GetOrInstancetiate(skillEffect.prefab, null);
            effectObj.transform.position = point;
            effectObj.transform.localScale = skillEffect.scale;
        }
    }
}
