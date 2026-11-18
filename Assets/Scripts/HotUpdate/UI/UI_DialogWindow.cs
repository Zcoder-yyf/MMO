using System;
using System.Collections;
using JKFrame;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 逐句对话窗口：播放打字机文本，支持语言刷新，并在末句结束后最多调用一次完成回调。
/// </summary>
public class UI_DialogWindow : UI_CustomWindowBase, IPointerClickHandler
{
    [SerializeField]
    private Text nameText;
    [SerializeField]
    private Text ContentText;
    private DialogConfig dialogConfig;
    private int stepIndex;
    private Action onEnd;
    private string playerName;
    private string npcNameKey;
    private bool dialogCompleted;
    private bool haveNextStep => dialogConfig != null && dialogConfig.stepList != null && stepIndex < dialogConfig.stepList.Count - 1;

    #region 对话配置与逐字播放

    public void Show(DialogConfig dialogConfig, string playerName, string npcNameKey, Action onEnd)
    {
        StopAllCoroutines();
        this.dialogConfig = dialogConfig;
        this.playerName = playerName;
        this.npcNameKey = npcNameKey;
        this.stepIndex = 0;
        this.onEnd = onEnd;
        this.dialogCompleted = false;
        if (!TryGetCurrentStep(out _))
        {
            Debug.LogWarning("对话配置为空或没有有效的对话步骤。", this);
            UISystem.Close<UI_DialogWindow>();
            return;
        }

        StartDialogStep();
    }

    private void StartDialogStep()
    {
        StopAllCoroutines();
        if (ContentText != null)
            ContentText.text = string.Empty;
        StartCoroutine(DoDialog());
    }

    private IEnumerator DoDialog()
    {
        if (!TryGetCurrentStep(out DialogStepConfig step))
            yield break;
        SetName(LocalizationSystem.LanguageType);
        string target = GetStepContent(step, LocalizationSystem.LanguageType);
        string current = "";
        foreach (char item in target)
        {
            current += item;
            yield return CoroutineTool.WaitForSeconds(0.1f);
            if (ContentText != null)
                ContentText.text = current;
        }
    }

    #endregion

    #region 语言、点击与关闭生命周期

    // 语言监听由UI_WindowBase统一注册和注销；这里仅刷新当前句，不另加全局订阅。
    protected override void OnUpdateLanguage(LanguageType languageType)
    {
        if (dialogCompleted || !TryGetCurrentStep(out _))
            return;
        StopAllCoroutines();
        SetName(languageType);
        SetContent(languageType);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (dialogCompleted || !TryGetCurrentStep(out _))
            return;
        StopAllCoroutines();
        if (haveNextStep)
        {
            stepIndex += 1;
            StartDialogStep();
        }
        else
        {
            dialogCompleted = true;
            // 先取出并清空回调、关闭窗口，再通知任务提交，避免重复点击重交。
            Action callback = onEnd;
            onEnd = null;
            UISystem.Close<UI_DialogWindow>();
            callback?.Invoke();
        }
    }

    public override void OnClose()
    {
        StopAllCoroutines();
        dialogCompleted = true;
        onEnd = null;
        dialogConfig = null;
        base.OnClose();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
    }

    #endregion

    private void SetName(LanguageType languageType)
    {
        if (nameText == null || !TryGetCurrentStep(out DialogStepConfig step))
            return;
        if (step.player)
        {
            nameText.text = playerName ?? string.Empty;
        }
        else
        {
            LocalizationStringData data = string.IsNullOrEmpty(npcNameKey) ? null : LocalizationSystem.GetContent<LocalizationStringData>(npcNameKey, languageType);
            nameText.text = data == null ? npcNameKey ?? string.Empty : data.content;
        }
    }

    private void SetContent(LanguageType languageType)
    {
        if (ContentText != null && TryGetCurrentStep(out DialogStepConfig step))
        {
            ContentText.text = GetStepContent(step, languageType);
        }
    }

    private bool TryGetCurrentStep(out DialogStepConfig step)
    {
        step = null;
        if (dialogConfig == null || dialogConfig.stepList == null || stepIndex < 0 || stepIndex >= dialogConfig.stepList.Count)
            return false;
        step = dialogConfig.stepList[stepIndex];
        return step != null;
    }

    private static string GetStepContent(DialogStepConfig step, LanguageType languageType)
    {
        if (step.contentDic != null && step.contentDic.TryGetValue(languageType, out string content))
        {
            return content ?? string.Empty;
        }

        return string.Empty;
    }
}
