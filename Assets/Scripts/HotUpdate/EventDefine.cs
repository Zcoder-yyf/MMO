/// <summary>
/// 背景音量修改通知，供场景内音源同步当前设置。
/// </summary>
public struct MusicVolumeChangeEvent
{
}

/// <summary>
/// 鼠标显隐状态通知，连接UI操作状态与本地玩家、相机的输入开关。
/// </summary>
public struct MouseActiveStateChangedEvent
{
    public bool activeState;
}
