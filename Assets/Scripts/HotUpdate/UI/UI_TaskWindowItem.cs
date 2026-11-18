using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 单条任务显示：绑定任务配置和进度，随语言变化刷新文本，并在销毁时撤销监听。
/// </summary>
public class UI_TaskWindowItem : MonoBehaviour
{
    [SerializeField]
    private Text titleText;
    [SerializeField]
    private Text descriptionText;
    [SerializeField]
    private Text progressText;
    private TaskConfig taskConfig;
    private bool languageEventRegistered;
    // 初次绑定注册一次语言事件；后续Set只更新数据，不增加重复监听。
    public void Init(TaskConfig taskConfig, TaskData taskData)
    {
        if (!languageEventRegistered)
        {
            LocalizationSystem.RegisterLanguageEvent(OnLanguageChanged);
            languageEventRegistered = true;
        }

        Set(taskConfig, taskData);
    }

    public void Set(TaskConfig taskConfig, TaskData taskData)
    {
        this.taskConfig = taskConfig;
        OnLanguageChanged(LocalizationSystem.LanguageType);
        UpdateProgressText(taskData == null ? 0 : taskData.taskProgress);
    }

    private void OnDestroy()
    {
        if (languageEventRegistered)
        {
            LocalizationSystem.UnregisterLanguageEvent(OnLanguageChanged);
            languageEventRegistered = false;
        }
    }

    private void OnLanguageChanged(LanguageType type)
    {
        string title = string.Empty;
        string description = string.Empty;
        if (taskConfig != null)
        {
            if (taskConfig.nameDic != null)
                taskConfig.nameDic.TryGetValue(type, out title);
            if (taskConfig.descriptionDic != null)
                taskConfig.descriptionDic.TryGetValue(type, out description);
        }

        if (titleText != null)
            titleText.text = title ?? string.Empty;
        if (descriptionText != null)
            descriptionText.text = description ?? string.Empty;
    }

    public void UpdateProgressText(int curr)
    {
        if (progressText == null)
            return;
        // 目标类型用GetCount提供总量；无数量目标时不显示进度比例。
        int count = taskConfig != null && taskConfig.taskInfo != null ? taskConfig.taskInfo.GetCount() : -1;
        if (count <= 0)
        {
            progressText.text = "";
        }
        else
        {
            progressText.text = $"{curr}/{count}";
        }
    }
}
