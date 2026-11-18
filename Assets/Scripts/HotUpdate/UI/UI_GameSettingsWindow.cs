using JKFrame;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 游戏设置窗口：修改语言与音量，关闭时保存本地游戏设置和基础设置。
/// </summary>
public class UI_GameSettingsWindow : UI_CustomWindowBase
{
    [SerializeField]
    private Button BtnClose;
    [SerializeField]
    private Button BtnLanguagePrev;
    [SerializeField]
    private Button BtnLanguageNext;
    [SerializeField]
    private Image ImageLanguage;
    [SerializeField]
    private Sprite EnglishIcon;
    [SerializeField]
    private Sprite ChineseIcon;
    [SerializeField]
    private Slider MusicVolumeSlider;
    [SerializeField]
    private Slider SoundEffectSlider;
    public override void Init()
    {
        BtnClose.onClick.AddListener(() =>
        {
            UISystem.Close<UI_GameSettingsWindow>();
        });
        BtnLanguagePrev.onClick.AddListener(() =>
        {
            LocalizationSystem.LanguageType = LocalizationSystem.LanguageType == LanguageType.SimplifiedChinese ? LanguageType.English : LanguageType.SimplifiedChinese;
            ClientGlobal.Instance.basicSetting.languageType = LocalizationSystem.LanguageType;
            SetLanguageIcon(LocalizationSystem.LanguageType);
        });
        BtnLanguageNext.onClick.AddListener(() =>
        {
            LocalizationSystem.LanguageType = LocalizationSystem.LanguageType == LanguageType.SimplifiedChinese ? LanguageType.English : LanguageType.SimplifiedChinese;
            ClientGlobal.Instance.basicSetting.languageType = LocalizationSystem.LanguageType;
            SetLanguageIcon(LocalizationSystem.LanguageType);
        });
        MusicVolumeSlider.onValueChanged.AddListener(MusicVolumeSliderValueChanged);
        SoundEffectSlider.onValueChanged.AddListener(SoundEffectSliderValueChanged);
    }

    public override void OnShow()
    {
        base.OnShow();
        SetLanguageIcon(ClientGlobal.Instance.basicSetting.languageType);
        // 打开窗口时只回填滑条显示，避免把初始化误当成用户调整并重复触发通知。
        MusicVolumeSlider.SetValueWithoutNotify(ClientGlobal.Instance.gameSetting.musicVolume);
        SoundEffectSlider.SetValueWithoutNotify(ClientGlobal.Instance.gameSetting.soundEffectVolume);
    }

    private void SetLanguageIcon(LanguageType languageType)
    {
        ImageLanguage.sprite = languageType == LanguageType.SimplifiedChinese ? ChineseIcon : EnglishIcon;
    }

    private void SoundEffectSliderValueChanged(float arg0)
    {
        ClientGlobal.Instance.gameSetting.soundEffectVolume = arg0;
        AudioSystem.EffectVolume = arg0;
    }

    private void MusicVolumeSliderValueChanged(float arg0)
    {
        ClientGlobal.Instance.gameSetting.musicVolume = arg0;
        AudioSystem.BGVolume = arg0;
        // 环境音源独立存在于地形节点中，使用类型事件同步背景音量。
        EventSystem.TypeEventTrigger<MusicVolumeChangeEvent>(default);
    }

    public override void OnClose()
    {
        base.OnClose();
        ClientGlobal.Instance.SaveGameSetting();
        ClientGlobal.Instance.SaveGameBasicSetting();
    }
}
