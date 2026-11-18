using JKFrame;
using UnityEngine;

/// <summary>
/// 怪物的客户端表现适配：创建头顶信息，按网络血量刷新血条并播放怪物脚步。
/// </summary>
public class MonsterClientController : CharacterClientControllerBase<MonsterController>, IMonsterClientController
{
    public Transform floatInfoPoint { get; private set; }

    private MonsterFloatInfo floatInfo;
    public override void FirstInit()
    {
        base.FirstInit();
        floatInfoPoint = transform.Find("FloatPoint");
        if (floatInfoPoint != null)
            floatInfo = ResSystem.InstantiateGameObject<MonsterFloatInfo>(floatInfoPoint, nameof(MonsterFloatInfo));
    }

    // 先接入公共血量监听，再按本轮怪物配置刷新名称和初始血量。
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (mainController == null || mainController.monsterConfig == null) return;
        if (floatInfo != null) floatInfo.Init(mainController.monsterConfig);
        OnHpChanged(0, mainController.currentHp.Value);
    }

    protected override void OnFootStep()
    {
        if (mainController == null || mainController.monsterConfig == null || ClientGlobal.Instance == null
            || ClientGlobal.Instance.Config == null) return;
        var groups = ClientGlobal.Instance.Config.monsterFootStepAudiosList;
        int groupIndex = mainController.monsterConfig.audioGroupIndex;
        if (groups == null || groupIndex < 0 || groupIndex >= groups.Count) return;
        PlayFootStep(groups[groupIndex]);
    }

    public override void Init()
    {
    }

    protected override void OnHpChanged(float previousValue, float newValue)
    {
        if (mainController == null || mainController.monsterConfig == null || floatInfo == null) return;
        float maxHp = mainController.monsterConfig.maxHp;
        float fillAmount = maxHp > 0f ? newValue / maxHp : 0f;
        floatInfo.UpdateHp(fillAmount);
    }
}
