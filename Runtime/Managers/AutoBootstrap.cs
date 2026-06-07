// Author: Umo <3356455519@qq.com>
// 零配置自动启动 — 导入包后直接 Play 即可自动 Bootstrap

using UnityEngine;
using Umo.Core.Log;

namespace Umo.Core.Managers
{
    /// <summary>
    /// 自动启动器。通过 RuntimeInitializeOnLoadMethod 在场景加载后自动启动框架。
    /// ManagerHub.Bootstrap() 本身幂等，重复调用无副作用。
    /// </summary>
    public static class AutoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            if (!Application.isPlaying) return;

            LogUtil.Info("[AutoBootstrap] 自动启动 Manager of Managers 框架（零配置模式）");
            ManagerHub.Instance.Bootstrap();
        }
    }
}
