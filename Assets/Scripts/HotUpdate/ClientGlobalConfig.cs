using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 客户端表现配置：玩家血条上限，以及玩家和各怪物音效组使用的脚步素材。
/// </summary>
[CreateAssetMenu(menuName = "Config/PlayerClientConfig")]
public class ClientGlobalConfig : ConfigBase
{
    public AudioClip[] playerFootStepAudios;
    public float playerMaxHp;
    public List<AudioClip[]> monsterFootStepAudiosList;
}
