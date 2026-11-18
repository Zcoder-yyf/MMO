using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>提供不同语言的版本说明，供热更新加载界面读取。</summary>
[CreateAssetMenu(menuName = "Config/VersionInfo")]
public class VersionInfo : ConfigBase
{
    public class VersionData
    {
        [Multiline]
        public string info;
    }

    // 一种语言，对应一份版本说明
    public Dictionary<LanguageType, VersionData> versionInfoDic = new Dictionary<LanguageType, VersionData>();
    public VersionData GetVersionData(LanguageType languageType)
    {
        return versionInfoDic[languageType];
    }
}
