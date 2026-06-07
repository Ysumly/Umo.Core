// Author: Umo <3356455519@qq.com>

using System;

namespace Umo.Core.Events
{
    /// <summary>
    /// 类型安全的事件总线接口。
    /// 为管理器之间提供解耦的消息传递机制。
    /// 事件类型应为 struct，以保证值语义和避免 GC 分配。
    /// </summary>
    public interface IEventBus
    {
        /// <summary>
        /// 订阅指定类型的事件。
        /// </summary>
        /// <typeparam name="T">事件类型（建议使用 struct）</typeparam>
        /// <param name="handler">回调委托</param>
        void Subscribe<T>(Action<T> handler) where T : struct;

        /// <summary>
        /// 取消订阅指定类型的事件。
        /// </summary>
        void Unsubscribe<T>(Action<T> handler) where T : struct;

        /// <summary>
        /// 发布事件到所有订阅者。
        /// </summary>
        /// <typeparam name="T">事件类型</typeparam>
        /// <param name="evt">事件数据</param>
        void Publish<T>(T evt) where T : struct;

        /// <summary>
        /// 清除指定类型的所有订阅。
        /// </summary>
        void Clear<T>() where T : struct;

        /// <summary>
        /// 清除所有事件的所有订阅。
        /// </summary>
        void ClearAll();
    }
}
