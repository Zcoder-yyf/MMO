using System;

/// <summary>
/// 保存启动阶段即可读取的语言选择，避免依赖尚未加载的热更类型。
/// </summary>
[Serializable]
public class GameBasicSetting
{
    public LanguageType languageType;
}
