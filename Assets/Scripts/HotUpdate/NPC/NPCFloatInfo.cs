using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// NPC头顶名称：从全局本地化配置取名，并随组件停用撤销语言监听。
/// </summary>
public class NPCFloatInfo : MonoBehaviour
{
    [SerializeField]
    private TextMesh nameText;
    private string nameKey;
    private bool listenerRegistered;
    public void Init(string nameKey)
    {
        this.nameKey = nameKey;
        OnEnable();
    }

    private void OnEnable()
    {
        if (!isActiveAndEnabled || string.IsNullOrEmpty(nameKey) || NetManager.Instance == null || NetManager.Instance.IsServer)
            return;
        UpdateName(LocalizationSystem.LanguageType);
        if (!listenerRegistered)
        {
            LocalizationSystem.RegisterLanguageEvent(UpdateName);
            listenerRegistered = true;
        }
    }

    private void OnDisable()
    {
        LocalizationSystem.UnregisterLanguageEvent(UpdateName);
        listenerRegistered = false;
    }

    private void OnDestroy()
    {
        OnDisable();
    }

    private void UpdateName(LanguageType language)
    {
#if UNITY_EDITOR
        if (NetManager.Instance == null || NetManager.Instance.IsServer)
            return;
#endif
        if (nameText == null || string.IsNullOrEmpty(nameKey))
            return;
        LocalizationStringData content = LocalizationSystem.GetContent<LocalizationStringData>(nameKey, language);
        nameText.text = content == null ? nameKey : content.content;
    }

    void Update()
    {
#if UNITY_EDITOR
        if (NetManager.Instance == null || NetManager.Instance.IsServer)
            return;
#endif
        if (Camera.main != null)
        {
            transform.LookAt(Camera.main.transform.position);
        }
    }
}
