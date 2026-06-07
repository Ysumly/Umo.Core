// Author: Umo <3356455519@qq.com>

using System;
using UnityEngine;

namespace Umo.Core.Timer
{
    /// <summary>
    /// 不受暂停影响的真实时间计时器，基于 Time.unscaledDeltaTime。
    /// 纯 C# 类，需在 Update 中手动调用 Tick() 驱动。
    /// 适用于网络超时、心跳检测、动画过渡等不受游戏暂停影响的场景。
    /// </summary>
    public class RealTimer
    {
        public float Duration { get; private set; }
        public float Elapsed { get; private set; }
        public float Remaining => Mathf.Max(0f, Duration - Elapsed);
        public float Progress => Duration > 0f ? Mathf.Clamp01(Elapsed / Duration) : 0f;
        public bool IsRunning { get; private set; }
        public bool IsCompleted { get; private set; }

        public event Action<float> OnTick;
        public event Action OnComplete;

        public void Start(float duration)
        {
            Duration = Mathf.Max(0f, duration);
            Elapsed = 0f;
            IsRunning = true;
            IsCompleted = false;
        }

        public void Stop()
        {
            IsRunning = false;
            IsCompleted = false;
            Elapsed = 0f;
        }

        public void Reset()
        {
            Elapsed = 0f;
            IsCompleted = false;
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning || IsCompleted)
                return;

            Elapsed += deltaTime;

            if (Elapsed >= Duration)
            {
                Elapsed = Duration;
                IsRunning = false;
                IsCompleted = true;
                OnTick?.Invoke(1f);
                OnComplete?.Invoke();
            }
            else
            {
                OnTick?.Invoke(Progress);
            }
        }
    }
}
