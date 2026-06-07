// Author: Umo <3356455519@qq.com>

using System;

namespace Umo.Core.Singlenton
{
    /// <summary>
    /// 普通 C# 类的单例基类，线程安全
    /// 约束: where T : class, new()
    /// </summary>
    public abstract class Singleton<T> where T : class, new()
    {
        private static readonly Lazy<T> _instance = new(() => new T());

        public static T Instance => _instance.Value;

        protected Singleton() { }
    }
}
