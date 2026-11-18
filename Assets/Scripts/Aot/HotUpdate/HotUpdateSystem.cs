using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HybridCLR;
using JKFrame;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;
using JKLog = JKFrame.JKLog;

/// <summary>协调客户端目录更新、资源下载、热更程序集和 AOT 补充元数据加载。</summary>
public class HotUpdateSystem : MonoBehaviour
{
    #region 更新配置与入口

    [Serializable]
    private class HotUpdateSystemState
    {
        public bool hotUpdateSucceed;
    }

    [SerializeField]
    private TextAsset[] aotDllAssets;
    [SerializeField]
    private string[] hotUpdateDllNames;
    [SerializeField]
    private string versionInfoAddressablesKey;
    private Action<float> onPercentageForEachFile;
    private Action<bool> onEnd;
    public void StartHotUpdate(Action<float> onPercentageForEachFile, Action<bool> onEnd)
    {
        this.onPercentageForEachFile = onPercentageForEachFile;
        this.onEnd = onEnd;
#if UNITY_EDITOR
        // 编辑器使用当前源码；发布包才进入下方的目录和 DLL 更新流程。
        onEnd?.Invoke(true);
        return;
#endif
        StartCoroutine(DoUpdateAddressables());
    }

    private bool succeed = true;

    #endregion

    #region 目录检查与依赖下载

    private IEnumerator DoUpdateAddressables()
    {
#if UNITY_EDITOR
        // 本地双端调试：直接使用编辑器资源和当前源码，不加载发布用的热更 DLL。
        AsyncOperationHandle<IResourceLocator> initializeHandle = Addressables.InitializeAsync(false);
        yield return initializeHandle;
        bool initializeSucceeded = initializeHandle.Status == AsyncOperationStatus.Succeeded;
        if (!initializeSucceeded)
        {
            JKLog.Error($"本地资源初始化失败：{initializeHandle.OperationException}");
        }

        Addressables.Release(initializeHandle);
        onEnd?.Invoke(initializeSucceeded);
#else
        // 上次未完成时清理本地目录缓存，避免继续使用不完整的更新状态。
        HotUpdateSystemState state = SaveSystem.LoadSetting<HotUpdateSystemState>();
        if (state == null || !state.hotUpdateSucceed)
        {
            Debug.Log("断点续传");
            string catalogPath = $"{Application.persistentDataPath}/com.unity.addressables";
            if (Directory.Exists(catalogPath))
                Directory.Delete(catalogPath, true);
        }

        //初始化
        yield return Addressables.InitializeAsync();
        succeed = true;
        //检测目录
        AsyncOperationHandle<List<string>> checkForCatalogUpdatesHandle = Addressables.CheckForCatalogUpdates(false);
        yield return checkForCatalogUpdatesHandle;
        if (checkForCatalogUpdatesHandle.Status != AsyncOperationStatus.Succeeded)
        {
            succeed = false;
            JKLog.Error($"checkForCatalogUpdatesHandle 失败 {checkForCatalogUpdatesHandle.OperationException.Message}");
            Addressables.Release(checkForCatalogUpdatesHandle);
        }
        else
        {
            List<string> catalogResult = checkForCatalogUpdatesHandle.Result;
            Addressables.Release(checkForCatalogUpdatesHandle);
            //下载最新的目录
            if (catalogResult.Count > 0)
            {
                ShowLoadingWindow();
                AsyncOperationHandle<List<IResourceLocator>> updateCatalogsHandle = Addressables.UpdateCatalogs(catalogResult, false);
                yield return updateCatalogsHandle;
                if (updateCatalogsHandle.Status != AsyncOperationStatus.Succeeded)
                {
                    succeed = false;
                    JKLog.Error($"UpdateCatalogs 失败:{updateCatalogsHandle.OperationException.Message}");
                    Addressables.Release(updateCatalogsHandle);
                }
                else
                {
                    List<IResourceLocator> locatorList = updateCatalogsHandle.Result;
                    Addressables.Release(updateCatalogsHandle);
                    JKLog.Log("下载目录更新成功");
                    List<object> downloadKeys = new List<object>(1000);
                    foreach (IResourceLocator locator in locatorList)
                    {
                        downloadKeys.AddRange(locator.Keys);
                    }

                    SetLoadingWindow();
                    yield return DownloadAllAssets(downloadKeys);
                    CloseLoadingWindow();
                }
            }
            else
                JKLog.Log("无需更新");
        }

        if (state == null)
            state = new HotUpdateSystemState();
        state.hotUpdateSucceed = succeed;
        SaveSystem.SaveSetting(state);
        if (succeed)
        {
            LoadHotUpdateDll();
            LoadMetaForAOTAssemblies();
            // 初次目录初始化时热更类型尚未加载；加载 DLL 后重新读取目录以解析这些类型。
            Addressables.LoadContentCatalogAsync($"{Addressables.RuntimePath}/catalog.json");
        }

        onEnd?.Invoke(succeed);
#endif
    }

    private IEnumerator DownloadAllAssets(List<object> keys)
    {
        AsyncOperationHandle<long> sizeHandle = Addressables.GetDownloadSizeAsync((IEnumerable<object>)keys);
        yield return sizeHandle;
        if (sizeHandle.Status != AsyncOperationStatus.Succeeded)
        {
            succeed = false;
            JKLog.Error($"GetDownloadSizeAsync 失败:{sizeHandle.OperationException.Message}");
        }
        else
        {
            long downloadSize = sizeHandle.Result;
            if (downloadSize > 0)
            {
                //实际下载
                AsyncOperationHandle downloadDependenciesHandle = Addressables.DownloadDependenciesAsync((IEnumerable<object>)keys, Addressables.MergeMode.Union, false);
                while (!downloadDependenciesHandle.IsDone)
                {
                    if (downloadDependenciesHandle.Status == AsyncOperationStatus.Failed)
                    {
                        succeed = false;
                        JKLog.Error($"downloadDependenciesHandle 失败{downloadDependenciesHandle.OperationException.Message}");
                        break;
                    }

                    //分发下载进度
                    float percentage = downloadDependenciesHandle.GetDownloadStatus().Percent;
                    UpdateLoadingWindowProgress(downloadSize * percentage, downloadSize);
                    onPercentageForEachFile?.Invoke(percentage);
                    yield return CoroutineTool.WaitForFrame();
                }

                if (downloadDependenciesHandle.Status == AsyncOperationStatus.Succeeded)
                {
                    JKLog.Log($"全部进度完成");
                }

                Addressables.Release(downloadDependenciesHandle);
            }
        }

        Addressables.Release(sizeHandle);
    }

    #endregion

    #region 版本说明与程序集加载

    private string GetVersionInfo(LanguageType languageType)
    {
        Addressables.DownloadDependenciesAsync(versionInfoAddressablesKey, true).WaitForCompletion();
        VersionInfo versionInfo = Addressables.LoadAssetAsync<VersionInfo>(versionInfoAddressablesKey).WaitForCompletion();
        string info = versionInfo.GetVersionData(languageType).info;
        Addressables.Release(versionInfo);
        return info;
    }

    private void LoadHotUpdateDll()
    {
        for (int i = 0; i < hotUpdateDllNames.Length; i++)
        {
            TextAsset dllTextAsset = Addressables.LoadAssetAsync<TextAsset>(hotUpdateDllNames[i]).WaitForCompletion();
            System.Reflection.Assembly.Load(dllTextAsset.bytes);
            JKLog.Log($"加载{hotUpdateDllNames[i]}程序集");
        }
    }

    private void LoadMetaForAOTAssemblies()
    {
        for (int i = 0; i < aotDllAssets.Length; i++)
        {
            byte[] dllBytes = aotDllAssets[i].bytes;
            LoadImageErrorCode errorCode = RuntimeApi.LoadMetadataForAOTAssembly(dllBytes, HomologousImageMode.SuperSet);
            JKLog.Log($"LoadMetaForAOTAssemblies : {aotDllAssets[i].name}, {errorCode}");
        }
    }

    #endregion

    #region 加载界面

    private UI_LoadingWindow loadingWindow;
    private void ShowLoadingWindow()
    {
        loadingWindow = UISystem.Show<UI_LoadingWindow>();
        loadingWindow.Set("Loading...");
    }

    private void SetLoadingWindow()
    {
        //根据当前设置确定语言设置
        LanguageType languageType;
        GameBasicSetting basicSetting = SaveSystem.LoadSetting<GameBasicSetting>();
        if (basicSetting == null)
            languageType = Application.systemLanguage == SystemLanguage.ChineseSimplified ? LanguageType.SimplifiedChinese : LanguageType.English;
        else
            languageType = basicSetting.languageType;
        loadingWindow.Set(GetVersionInfo(languageType));
    }

    private void CloseLoadingWindow()
    {
        UISystem.Close<UI_LoadingWindow>();
        loadingWindow = null;
    }

    private void UpdateLoadingWindowProgress(float current, float max)
    {
        loadingWindow.UpdateDownloadProgress(current, max);
    }

    #endregion

}
