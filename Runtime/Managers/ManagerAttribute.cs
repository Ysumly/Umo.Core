// Author: Umo <3356455519@qq.com>

using System;

namespace Umo.Core.Managers
{
    /// <summary>
    /// 标记一个类为可被 ManagerHub 自动发现的管理器。
    /// 适用于实现了 IManager 的类（包括继承 BaseManager 或同时继承 MonoSingleton 的类）。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
    public sealed class ManagerAttribute : Attribute
    {
        /// <summary>
        /// 初始化优先级，值越小越早初始化。默认 100。
        /// </summary>
        public int Priority { get; set; } = 100;

        /// <summary>
        /// 可选的管理器标签，用于分组或调试。
        /// </summary>
        public string Tag { get; set; }

        public ManagerAttribute() { }

        public ManagerAttribute(int priority)
        {
            Priority = priority;
        }

        public ManagerAttribute(int priority, string tag)
        {
            Priority = priority;
            Tag = tag;
        }
    }
}
