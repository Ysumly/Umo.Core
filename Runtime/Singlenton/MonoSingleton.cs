// Author: Umo <3356455519@qq.com>

using UnityEngine;

namespace Umo.Core.Singlenton
{
    /// <summary>
    /// 继承 MonoBehaviour 的单例基类
    /// 自动从场景查找或创建，检测并销毁重复实例
    /// </summary>
    public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
    {
        private static T _instance;

        public static T Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<T>();
                    if (_instance == null)
                    {
                        var go = new GameObject(typeof(T).Name);
                        _instance = go.AddComponent<T>();
                    }
                }
                return _instance;
            }
        }

        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = (T)this;
            OnInstanceInit();
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        /// <summary>
        /// 单例初始化回调，子类重写以替代 Awake
        /// </summary>
        protected virtual void OnInstanceInit() { }
    }
}
