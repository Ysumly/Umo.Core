// Author: Umo <3356455519@qq.com>

using System;
using System.Collections.Generic;

namespace Umo.Core.Managers
{
    /// <summary>
    /// 管理器生命周期接口。
    /// 所有需要被 ManagerHub 管理的模块必须实现此接口。
    /// </summary>
    public interface IManager
    {
        /// <summary> 管理器当前状态 </summary>
        ManagerState State { get; }

        /// <summary>
        /// 初始化优先级。值越小越先初始化。
        /// 当依赖图解析失败（如循环依赖）时，按 Priority 降级排序。
        /// 默认值建议为 100。
        /// </summary>
        int Priority { get; }

        /// <summary>
        /// 此管理器依赖的其他管理器类型列表。
        /// ManagerHub 会根据依赖图进行拓扑排序，确保依赖项先初始化。
        /// </summary>
        IReadOnlyList<Type> Dependencies { get; }

        /// <summary>
        /// 第一阶段初始化。此时所有依赖项均已 Initialize 完成。
        /// 在此阶段初始化内部状态，不应访问依赖管理器之外的全局状态。
        /// </summary>
        void Initialize();

        /// <summary>
        /// 第二阶段初始化。所有管理器的 Initialize() 全部完成后调用。
        /// 在此阶段进行跨管理器引用设置、事件订阅等操作。
        /// </summary>
        void PostInitialize();

        /// <summary>
        /// 所有管理器就绪后调用，表示可以开始正常业务逻辑。
        /// </summary>
        void OnReady();

        /// <summary>
        /// 关闭并释放资源。按反向依赖顺序调用（依赖方先销毁，被依赖方后销毁）。
        /// </summary>
        void Shutdown();
    }
}
