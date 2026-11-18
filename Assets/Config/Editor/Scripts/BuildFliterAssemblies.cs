using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>按当前构建端过滤程序集，避免把另一端的业务代码带入安装包。</summary>
public class BuildFliterAssemblies : IFilterBuildAssemblies
{
    public int callbackOrder => 1; // Unity 构建回调的执行顺序。
    // 由 BuildMenuItems 设置并恢复；它表示本次构建目标，而非编辑器当前是否正在运行服务端。
    public static bool ServerMode = false;
    public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies)
    {
        if (ServerMode)
        {
            return assemblies.Where(ass =>
            {
                string assName = Path.GetFileNameWithoutExtension(ass);
                bool reserved = !ass.Contains("HotUpdate");
                if (!reserved)
                {
                    Debug.Log($"ServerBuildFliterAssemblies过滤了{assName}程序集");
                }

                return reserved;
            }).ToArray();
        }
        else
        {
            return assemblies.Where(ass =>
            {
                string assName = Path.GetFileNameWithoutExtension(ass);
                bool reserved = !ass.Contains("Server");
                if (!reserved)
                {
                    Debug.Log($"ServerBuildFliterAssemblies过滤了{assName}程序集");
                }

                return reserved;
            }).ToArray();
        }
    }
}
