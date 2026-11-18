using System;

/// <summary>
/// 客户端本地设置：保存记住账号选项及音乐、音效音量，由SaveSystem持久化。
/// </summary>
[Serializable]
public class GameSetting
{
    public string rememberPlayerName;
    public string rememberPassword;
    public float musicVolume = 1f;
    public float soundEffectVolume = 1f;
}
