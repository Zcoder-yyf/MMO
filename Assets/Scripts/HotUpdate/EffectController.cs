using System;
using System.Collections;
using System.Collections.Generic;
using JKFrame;
using UnityEngine;

/// <summary>
/// 粒子特效的回收入口：粒子停止回调触发后，将实例交回对象池。
/// </summary>
public class EffectController : MonoBehaviour
{
    private void OnParticleSystemStopped()
    {
        this.GameObjectPushPool();
    }
}
