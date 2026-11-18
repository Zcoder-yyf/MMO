using System;
using System.Collections;
using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 管理地形子节点的环境音源；按背景音量设置同步音量，并在销毁时撤销事件监听。
/// </summary>
public class TerrainAudioController : MonoBehaviour
{
    private AudioSource[] audioSources;
    private void Start()
    {
#if UNITY_EDITOR
        if (NetManager.Instance.IsServer)
        {
            Destroy(this);
            return;
        }

#endif
        audioSources = GetComponentsInChildren<AudioSource>();
        EventSystem.AddTypeEventListener<MusicVolumeChangeEvent>(OnMusicVolumeChangeEvent);
        OnMusicVolumeChangeEvent(default);
    }

    // 音源随地形卸载，订阅也必须随组件一起结束。
    private void OnDestroy()
    {
        EventSystem.RemoveTypeEventListener<MusicVolumeChangeEvent>(OnMusicVolumeChangeEvent);
    }

    private void OnMusicVolumeChangeEvent(MusicVolumeChangeEvent arg)
    {
        foreach (AudioSource item in audioSources)
        {
            item.volume = AudioSystem.BGVolume;
        }
    }
}
