// Author: Umo <3356455519@qq.com>

using System;
using System.Collections.Generic;
using UnityEngine;
using Umo.Core.Singlenton;

namespace Umo.Core.Timer
{
    /// <summary>
    /// 全局逻辑时间管理器，完全不依赖 Time.timeScale。
    /// 负责逻辑时间的缩放、暂停/恢复以及延迟回调调度。
    /// </summary>
    public class GameTimeManager : PersistentMonoSingleton<GameTimeManager>
    {
        /// <summary>
        /// 逻辑时间缩放系数，独立于 Time.timeScale（默认 1）
        /// </summary>
        public float TimeScale { get; set; } = 1f;

        /// <summary>
        /// 受缩放和暂停影响的逻辑帧增量时间
        /// </summary>
        public float DeltaTime { get; private set; }

        /// <summary>
        /// 受缩放和暂停影响的逻辑固定时间步长
        /// </summary>
        public float FixedDeltaTime { get; private set; }

        /// <summary>
        /// 是否处于暂停状态
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        /// 暂停状态变化事件
        /// </summary>
        public event Action<bool> OnPauseChanged;

        private readonly List<DelayTask> _logicalTasks = new();
        private readonly List<DelayTask> _realTasks = new();
        private readonly List<DelayTask> _pendingAdd = new();
        private readonly List<DelayTask> _pendingRemove = new();

        public void Pause()
        {
            if (!IsPaused)
            {
                IsPaused = true;
                OnPauseChanged?.Invoke(true);
            }
        }

        public void Resume()
        {
            if (IsPaused)
            {
                IsPaused = false;
                OnPauseChanged?.Invoke(false);
            }
        }

        /// <summary>
        /// 基于逻辑时间的延迟回调（受暂停影响）
        /// </summary>
        public void DelayCall(float delay, Action callback)
        {
            if (delay <= 0f)
            {
                callback?.Invoke();
                return;
            }
            var task = new DelayTask { remaining = delay, callback = callback };
            _pendingAdd.Add(task);
            task.isLogical = true;
        }

        /// <summary>
        /// 基于真实时间的延迟回调（不受暂停影响）
        /// </summary>
        public void RealDelayCall(float delay, Action callback)
        {
            if (delay <= 0f)
            {
                callback?.Invoke();
                return;
            }
            var task = new DelayTask { remaining = delay, callback = callback };
            _pendingAdd.Add(task);
            task.isLogical = false;
        }

        /// <summary>
        /// 取消指定的延迟回调
        /// </summary>
        public void CancelDelayCall(Action callback)
        {
            for (int i = _logicalTasks.Count - 1; i >= 0; i--)
            {
                if (_logicalTasks[i].callback == callback)
                {
                    _pendingRemove.Add(_logicalTasks[i]);
                }
            }
            for (int i = _realTasks.Count - 1; i >= 0; i--)
            {
                if (_realTasks[i].callback == callback)
                {
                    _pendingRemove.Add(_realTasks[i]);
                }
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime * TimeScale;
            if (IsPaused)
                dt = 0f;
            DeltaTime = dt;

            ProcessTasks(_realTasks, Time.unscaledDeltaTime);
            ProcessTasks(_logicalTasks, dt);
            FlushPendingTasks();
        }

        private void FixedUpdate()
        {
            FixedDeltaTime = IsPaused ? 0f : Time.fixedUnscaledDeltaTime * TimeScale;
        }

        private void ProcessTasks(List<DelayTask> tasks, float dt)
        {
            for (int i = tasks.Count - 1; i >= 0; i--)
            {
                var task = tasks[i];
                task.remaining -= dt;
                if (task.remaining <= 0f)
                {
                    tasks.RemoveAt(i);
                    task.callback?.Invoke();
                }
            }
        }

        private void FlushPendingTasks()
        {
            if (_pendingRemove.Count > 0)
            {
                foreach (var task in _pendingRemove)
                {
                    _logicalTasks.Remove(task);
                    _realTasks.Remove(task);
                }
                _pendingRemove.Clear();
            }

            if (_pendingAdd.Count > 0)
            {
                foreach (var task in _pendingAdd)
                {
                    if (task.isLogical)
                        _logicalTasks.Add(task);
                    else
                        _realTasks.Add(task);
                }
                _pendingAdd.Clear();
            }
        }

        private class DelayTask
        {
            public float remaining;
            public Action callback;
            public bool isLogical;
        }
    }
}
