using JKFrame;
using UnityEngine;

/// <summary>
/// NPC交互公共层：检测本机玩家接近，展示交互菜单，并从任务数据选择对应的对话。
/// </summary>
public abstract class NPCControllerBase : MonoBehaviour
{
    [SerializeField]
    protected string configName;
    [SerializeField]
    protected DialogConfig defaultDialogConfig;
    [SerializeField]
    private GameObject prompt;
    [SerializeField]
    protected Transform floatInfoPoint;
    public abstract string nameKey { get; }

    private void Start()
    {
#if UNITY_EDITOR
        if (NetManager.Instance != null && NetManager.Instance.IsServer)
        {
            Destroy(this);
            return;
        }

#endif
        if (prompt != null)
            prompt.SetActive(false);
        InitFloatInfo();
    }

    public void InitFloatInfo()
    {
        NPCFloatInfo floatInfo = ResSystem.InstantiateGameObject<NPCFloatInfo>(floatInfoPoint, "NPCFloatInfo");
        floatInfo.transform.localPosition = Vector3.zero;
        floatInfo.Init(nameKey);
    }

    #region 接近检测与交互菜单

    private void OnTriggerEnter(Collider other)
    {
        if (IsLocalPlayer(other))
        {
            if (prompt != null)
                prompt.SetActive(true);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (IsLocalPlayer(other))
        {
            if (prompt != null && Camera.main != null)
                prompt.transform.LookAt(Camera.main.transform);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (IsLocalPlayer(other))
        {
            if (prompt != null)
                prompt.SetActive(false);
            if (ClientUtility.GetWindowActiveState(out UI_InterationMenuWindow _))
            {
                UISystem.Close<UI_InterationMenuWindow>();
            }
        }
    }

    private void Update()
    {
        if (prompt != null && prompt.activeInHierarchy)
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                ToggleInteraction();
            }
        }
    }

    protected void ToggleInteraction()
    {
        if (!ClientUtility.GetWindowActiveState(out UI_InterationMenuWindow _))
        {
            OnInteraction(UISystem.Show<UI_InterationMenuWindow>());
        }
        else
            UISystem.Close<UI_InterationMenuWindow>();
    }

    protected virtual void OnInteraction(UI_InterationMenuWindow window)
    {
        window.AddOption(nameKey, MainInteraction);
        window.AddOption("对话", StartDialog);
    }

    #endregion

    #region 任务对话与完成提交

    protected void StartDialog()
    {
        PlayerManager playerManager = PlayerManager.Instance;
        if (playerManager == null || playerManager.localPlayer == null)
            return;
        // 任务回包尚未到达时仍可播放默认对话，但不会凭空提交任务。
        TaskDatas taskDatas = playerManager.taskDatas;
        if (taskDatas != null && taskDatas.tasks != null)
        {
            for (int i = 0; i < taskDatas.tasks.Count; i++)
            {
                TaskData taskData = taskDatas.tasks[i];
                if (taskData == null || string.IsNullOrEmpty(taskData.taskConfigId))
                    continue;
                TaskConfig taskConfig = ResSystem.LoadAsset<TaskConfig>(taskData.taskConfigId);
                if (taskConfig != null && taskConfig.taskInfo is DialogTaskInfo dialogTaskInfo && dialogTaskInfo.npcID == configName)
                {
                    if (string.IsNullOrEmpty(dialogTaskInfo.dialogConfigId))
                        continue;
                    DialogConfig dialogConfig = ResSystem.LoadAsset<DialogConfig>(dialogTaskInfo.dialogConfigId);
                    if (dialogConfig == null)
                        continue;
                    // 对话期间任务列表可能变化；同时捕获任务ID和NPC ID，提交时再按ID定位。
                    int index = i;
                    string taskConfigId = taskData.taskConfigId;
                    string npcId = configName;
                    UISystem.Show<UI_DialogWindow>().Show(dialogConfig, playerManager.PlayerName, nameKey, () =>
                    {
                        OnTaskDialogEnd(index, taskConfigId, npcId);
                    });
                    return;
                }
            }
        }

        if (defaultDialogConfig != null)
        {
            UISystem.Show<UI_DialogWindow>().Show(defaultDialogConfig, playerManager.PlayerName, nameKey, null);
        }
    }

    private void OnTaskDialogEnd(int taskIndex, string taskConfigId, string npcId)
    {
        if (PlayerManager.Instance != null)
        {
            PlayerManager.Instance.CompleteDialogTask(taskIndex, taskConfigId, npcId);
        }
    }

    #endregion

    private static bool IsLocalPlayer(Collider other)
    {
        PlayerManager playerManager = PlayerManager.Instance;
        return other != null && playerManager != null && playerManager.localPlayer != null && other.gameObject == playerManager.localPlayer.gameObject;
    }

    protected abstract void MainInteraction();
}
