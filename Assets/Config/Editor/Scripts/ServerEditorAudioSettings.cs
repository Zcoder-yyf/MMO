using UnityEditor;
using UnityEngine;

// 仅静音当前服务端编辑器进程，不修改主工程与 Clone 共享的音频项目设置。
[InitializeOnLoad]
public static class ServerEditorAudioSettings
{
    #region 会话记录与编辑器事件

    private const string ChangedKey = "MMORPG.ServerEditorAudioSettings.MasterMuteChanged";
    private const string PreviousKey = "MMORPG.ServerEditorAudioSettings.PreviousMasterMute";
    static ServerEditorAudioSettings()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.quitting += RestoreAudio;
        AssemblyReloadEvents.beforeAssemblyReload += RestoreAudio;
        // SessionState 跨脚本重载记录原值，重载后重新检查当前运行模式。
        EditorApplication.delayCall += SyncCurrentState;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode && IsServerSession())
            DisableAudio();
        else if (state == PlayModeStateChange.EnteredPlayMode)
            SyncCurrentState();
        else if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            RestoreAudio();
    }

    private static void SyncCurrentState()
    {
        if (EditorApplication.isPlaying && IsServerSession())
            DisableAudio();
        else
            RestoreAudio();
    }

    #endregion

    #region 服务端识别与音频恢复

    private static bool IsServerSession()
    {
        System.Type serverLaunchType = System.Type.GetType("ServerLaunch, Server");
        if (serverLaunchType != null && Object.FindObjectOfType(serverLaunchType) != null)
            return true;
        // 游戏场景中 ServerLaunch 已卸载，ServerGlobal 仍在；脚本重载后也可识别。
        System.Type serverGlobalType = System.Type.GetType("ServerGlobal, Server");
        if (serverGlobalType != null && Object.FindObjectOfType(serverGlobalType) != null)
            return true;
        NetManager manager = NetManager.Instance;
        return manager != null && manager.IsServer && !manager.IsClient;
    }

    private static void DisableAudio()
    {
        // audioMasterMute 只控制当前 Unity 进程的主输出，不写 AudioManager.asset。
        if (!SessionState.GetBool(ChangedKey, false))
        {
            SessionState.SetBool(PreviousKey, EditorUtility.audioMasterMute);
            SessionState.SetBool(ChangedKey, true);
        }

        EditorUtility.audioMasterMute = true;
    }

    private static void RestoreAudio()
    {
        if (!SessionState.GetBool(ChangedKey, false))
            return;
        EditorUtility.audioMasterMute = SessionState.GetBool(PreviousKey, false);
        SessionState.EraseBool(ChangedKey);
        SessionState.EraseBool(PreviousKey);
    }

    #endregion

}
