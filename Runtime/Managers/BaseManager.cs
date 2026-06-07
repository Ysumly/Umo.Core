// Author: Umo <3356455519@qq.com>

using System;
using System.Collections.Generic;

namespace Umo.Core.Managers
{
    /// <summary>
    /// IManager 的默认抽象实现。
    /// 子类只需重写需要的生命周期方法，无需完整实现整个接口。
    /// 适用于纯 C# 管理器（不依赖 MonoBehaviour）。
    /// </summary>
    public abstract class BaseManager : IManager
    {
        /// <summary> 管理器当前生命周期状态 </summary>
        public ManagerState State { get; private set; } = ManagerState.Uninitialized;

        /// <summary> 默认优先级 100。子类可重写以调整初始化顺序。 </summary>
        public virtual int Priority => 100;

        /// <summary> 默认无依赖。子类重写以声明对其他管理器的依赖。 </summary>
        public virtual IReadOnlyList<Type> Dependencies => Array.Empty<Type>();

        /// <summary>
        /// 第一阶段初始化。执行后 State 变为 Initialized。
        /// 子类重写时必须调用 base.Initialize()。
        /// </summary>
        public virtual void Initialize()
        {
            State = ManagerState.Initializing;
            OnInitialize();
            State = ManagerState.Initialized;
        }

        /// <summary>
        /// 第二阶段初始化。所有管理器 Initialize 完成后交叉引用。
        /// 子类重写时必须调用 base.PostInitialize()。
        /// </summary>
        public virtual void PostInitialize()
        {
            State = ManagerState.PostInitializing;
            OnPostInitialize();
            State = ManagerState.Ready;
        }

        /// <summary>
        /// 所有管理器就绪通知。
        /// </summary>
        public virtual void OnReady() { }

        /// <summary>
        /// 关闭并释放资源。执行后 State 变为 Disposed。
        /// 子类重写时必须调用 base.Shutdown()。
        /// </summary>
        public virtual void Shutdown()
        {
            State = ManagerState.Disposing;
            OnShutdown();
            State = ManagerState.Disposed;
        }

        /// <summary>
        /// 初始化逻辑入口，子类在此实现自己的初始化。
        /// </summary>
        protected virtual void OnInitialize() { }

        /// <summary>
        /// 后初始化逻辑入口，子类在此进行跨管理器引用设置。
        /// </summary>
        protected virtual void OnPostInitialize() { }

        /// <summary>
        /// 关闭逻辑入口，子类在此释放资源。
        /// </summary>
        protected virtual void OnShutdown() { }
    }
}
