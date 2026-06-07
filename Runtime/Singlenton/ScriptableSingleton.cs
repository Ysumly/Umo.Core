// Author: Umo <3356455519@qq.com>

using UnityEngine;

namespace Umo.Core.Singlenton
{
    /// <summary>
    /// ScriptableObject 单例基类
    /// 自动从 Resources 加载，找不到则创建运行时实例
    /// 约定: 资源文件放在 Resources 目录下，文件名与类名一致
    /// </summary>
    public abstract class ScriptableSingleton<T> : ScriptableObject where T : ScriptableObject
    {
        private static T _instance;

        public static T Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<T>(typeof(T).Name);
                    if (_instance == null)
                    {
                        _instance = CreateInstance<T>();
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// 释放当前单例引用
        /// </summary>
        public static void Release()
        {
            _instance = null;
        }
    }
}
