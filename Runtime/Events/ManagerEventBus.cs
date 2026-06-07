// Author: Umo <3356455519@qq.com>

using System;
using System.Collections.Generic;
using UnityEngine;
using Umo.Core.Log;
using Umo.Core.Managers;

namespace Umo.Core.Events
{
    /// <summary>
    /// 事件总线的具体实现。
    /// 基于 Dictionary 存储订阅，支持安全的"发布中订阅/取消订阅"操作。
    ///
    /// 可作为管理器自动注册到 ManagerHub，也可独立使用。
    ///
    /// 使用示例：
    /// <code>
    ///   // 定义事件（struct）
    ///   public struct PlayerDiedEvent { public int PlayerId; }
    ///
    ///   // 订阅
    ///   eventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
    ///
    ///   // 发布
    ///   eventBus.Publish(new PlayerDiedEvent { PlayerId = 1 });
    /// </code>
    /// </summary>
    [Manager(Priority = 0, Tag = "Core")]  // 最高优先级，确保最先初始化
    public class ManagerEventBus : IEventBus, IManager
    {
        // ==================== IManager 实现 ====================

        public ManagerState State { get; private set; } = ManagerState.Uninitialized;
        public int Priority => 0;  // 最高优先级，其他管理器依赖事件总线
        public IReadOnlyList<Type> Dependencies => Array.Empty<Type>();

        public void Initialize()
        {
            State = ManagerState.Initializing;
            State = ManagerState.Initialized;
        }

        public void PostInitialize()
        {
            State = ManagerState.PostInitializing;
            State = ManagerState.Ready;
        }

        public void OnReady()
        {
            LogUtil.Info("[ManagerEventBus] 事件总线就绪。");
        }

        public void Shutdown()
        {
            State = ManagerState.Disposing;
            ClearAll();
            State = ManagerState.Disposed;
            LogUtil.Info("[ManagerEventBus] 事件总线已关闭。");
        }

        // ==================== IEventBus 实现 ====================

        /// <summary>
        /// 存储每种事件类型的所有订阅者。
        /// Key = 事件类型，Value = 委托调用链。
        /// </summary>
        private readonly Dictionary<Type, Delegate> _handlers = new();

        /// <summary>
        /// 待添加队列，用于在发布过程中安全添加订阅。
        /// </summary>
        private readonly Dictionary<Type, List<Delegate>> _pendingAdds = new();

        /// <summary>
        /// 待移除队列，用于在发布过程中安全移除订阅。
        /// </summary>
        private readonly Dictionary<Type, List<Delegate>> _pendingRemoves = new();

        /// <summary> 是否正在发布事件（用于延迟修改安全） </summary>
        private int _publishingCount;

        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;

            var type = typeof(T);

            // 如果正在发布此类型的事件，延迟添加
            if (_publishingCount > 0)
            {
                if (!_pendingAdds.TryGetValue(type, out var list))
                {
                    list = new List<Delegate>();
                    _pendingAdds[type] = list;
                }
                list.Add(handler);
                return;
            }

            if (_handlers.TryGetValue(type, out var existing))
            {
                _handlers[type] = Delegate.Combine(existing, handler);
            }
            else
            {
                _handlers[type] = handler;
            }
        }

        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;

            var type = typeof(T);

            // 如果正在发布，延迟移除
            if (_publishingCount > 0)
            {
                if (!_pendingRemoves.TryGetValue(type, out var list))
                {
                    list = new List<Delegate>();
                    _pendingRemoves[type] = list;
                }
                list.Add(handler);
                return;
            }

            if (_handlers.TryGetValue(type, out var existing))
            {
                var result = Delegate.Remove(existing, handler);
                if (result == null)
                    _handlers.Remove(type);
                else
                    _handlers[type] = result;
            }
        }

        public void Publish<T>(T evt) where T : struct
        {
            var type = typeof(T);

            Delegate handler;
            if (!_handlers.TryGetValue(type, out handler) || handler == null)
                return;

            _publishingCount++;

            try
            {
                var callback = handler as Action<T>;
                callback?.Invoke(evt);
                LogEvent(type);
            }
            catch (Exception e)
            {
                LogUtil.Error($"[ManagerEventBus] 发布事件 {type.Name} 时异常: {e}");
            }
            finally
            {
                _publishingCount--;

                // 应用延迟的添加/移除
                if (_publishingCount == 0)
                {
                    ApplyPending(type);
                    FlushDeferred();
                }
            }
        }

        // ==================== 延迟/推迟发布 ====================

        private readonly Queue<Action> _deferredQueue = new();

        /// <summary>
        /// 推迟发布 — 在当前帧所有同步 Publish 完成后才发布。
        /// 用于避免在事件回调中再次触发同一事件的递归。
        /// </summary>
        public void PublishDeferred<T>(T evt) where T : struct
        {
            _deferredQueue.Enqueue(() => Publish(evt));
        }

        private void FlushDeferred()
        {
            while (_deferredQueue.Count > 0)
            {
                try { _deferredQueue.Dequeue()?.Invoke(); }
                catch (Exception e) { LogUtil.Error($"[ManagerEventBus] FlushDeferred 异常: {e}"); }
            }
        }

        public void Clear<T>() where T : struct
        {
            var type = typeof(T);
            _handlers.Remove(type);
            _pendingAdds.Remove(type);
            _pendingRemoves.Remove(type);
        }

        public void ClearAll()
        {
            _handlers.Clear();
            _pendingAdds.Clear();
            _pendingRemoves.Clear();
        }

        // ==================== 事件日志（可选，默认关闭以节省性能） ====================

        /// <summary> 是否启用事件日志。开启后 Publish 会记录到历史。默认 false。 </summary>
        public bool EnableLogging { get; set; }

        private readonly List<EventLogEntry> _eventLog = new();
        private const int MaxLogEntries = 200;

        /// <summary> 获取最近的 N 条事件日志。 </summary>
        public IReadOnlyList<EventLogEntry> GetRecentLogs(int count = 50)
        {
            count = Math.Min(count, _eventLog.Count);
            return _eventLog.GetRange(_eventLog.Count - count, count);
        }

        /// <summary> 获取全部事件日志。 </summary>
        public IReadOnlyList<EventLogEntry> GetAllLogs() => _eventLog.AsReadOnly();

        private void LogEvent(Type eventType)
        {
            if (!EnableLogging) return;
            _eventLog.Add(new EventLogEntry(eventType, Time.time));
            while (_eventLog.Count > MaxLogEntries)
                _eventLog.RemoveAt(0);
        }

        /// <summary> 事件日志条目（内嵌于 ManagerEventBus） </summary>
        public readonly struct EventLogEntry
        {
            public Type EventType { get; }
            public float Timestamp { get; }
            public EventLogEntry(Type type, float time) { EventType = type; Timestamp = time; }
            public override string ToString() => $"[{Timestamp:F2}s] {EventType.Name}";
        }

        // ==================== 内部方法 ====================

        /// <summary>
        /// 应用指定类型的延迟添加和移除。
        /// </summary>
        private void ApplyPending(Type type)
        {
            // 先处理移除
            if (_pendingRemoves.TryGetValue(type, out var removes))
            {
                foreach (var d in removes)
                {
                    if (_handlers.TryGetValue(type, out var existing))
                    {
                        var result = Delegate.Remove(existing, d);
                        if (result == null)
                            _handlers.Remove(type);
                        else
                            _handlers[type] = result;
                    }
                }
                _pendingRemoves.Remove(type);
            }

            // 再处理添加
            if (_pendingAdds.TryGetValue(type, out var adds))
            {
                foreach (var d in adds)
                {
                    if (_handlers.TryGetValue(type, out var existing))
                    {
                        _handlers[type] = Delegate.Combine(existing, d);
                    }
                    else
                    {
                        _handlers[type] = d;
                    }
                }
                _pendingAdds.Remove(type);
            }
        }
    }
}
