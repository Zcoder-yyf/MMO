using UnityEngine;

/// <summary>
/// 怪物头顶信息：显示本地化名称与归一化血条，并在相机更新后朝向相机。
/// </summary>
public class MonsterFloatInfo : MonoBehaviour
{
    [SerializeField]
    private TextMesh nameText;
    [SerializeField]
    private SpriteRenderer hpBarFillSpiteRenderer;
    private MonsterConfig monsterConfig;
    private bool languageEventRegistered;
    public void Init(MonsterConfig monsterConfig)
    {
        this.monsterConfig = monsterConfig;
        RegisterLanguageEvent();
        OnLanguageChanged(LocalizationSystem.LanguageType);
    }

    private void OnLanguageChanged(LanguageType type)
    {
        if (nameText == null) return;
        string content = string.Empty;
        if (monsterConfig != null && monsterConfig.nameDic != null)
            monsterConfig.nameDic.TryGetValue(type, out content);
        nameText.text = content ?? string.Empty;
    }

    private void OnEnable()
    {
        if (monsterConfig == null) return;
        RegisterLanguageEvent();
        OnLanguageChanged(LocalizationSystem.LanguageType);
    }

    private void OnDisable()
    {
        UnregisterLanguageEvent();
    }

    private void OnDestroy()
    {
        UnregisterLanguageEvent();
    }

    private void RegisterLanguageEvent()
    {
        if (languageEventRegistered || !isActiveAndEnabled) return;
        LocalizationSystem.RegisterLanguageEvent(OnLanguageChanged);
        languageEventRegistered = true;
    }

    private void UnregisterLanguageEvent()
    {
        if (!languageEventRegistered) return;
        LocalizationSystem.UnregisterLanguageEvent(OnLanguageChanged);
        languageEventRegistered = false;
    }

    public void UpdateHp(float fillAmount)
    {
        if (hpBarFillSpiteRenderer != null)
            hpBarFillSpiteRenderer.transform.localScale = new Vector3(Mathf.Clamp01(fillAmount), 1, 1);
    }

    private void LateUpdate()
    {
        if (Camera.main != null)
        {
            transform.LookAt(Camera.main.transform.position);
        }
    }
}
