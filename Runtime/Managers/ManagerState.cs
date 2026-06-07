// Author: Umo <3356455519@qq.com>

namespace Umo.Core.Managers
{
    /// <summary>
    /// 管理器的生命周期状态
    /// </summary>
    public enum ManagerState
    {
        /// <summary> 未初始化 </summary>
        Uninitialized,

        /// <summary> 正在执行 Initialize() </summary>
        Initializing,

        /// <summary> Initialize() 已完成，等待 PostInitialize </summary>
        Initialized,

        /// <summary> 正在执行 PostInitialize() </summary>
        PostInitializing,

        /// <summary> 就绪，可正常工作 </summary>
        Ready,

        /// <summary> 正在执行 Shutdown() </summary>
        Disposing,

        /// <summary> 已销毁 </summary>
        Disposed
    }
}
