// Author: Umo <3356455519@qq.com>

using UnityEngine;

namespace Umo.Core.Singlenton
{
    /// <summary>
    /// 持久化的 MonoBehaviour 单例基类
    /// 自动 DontDestroyOnLoad，适用于跨场景的全局管理器
    /// </summary>
    public abstract class PersistentMonoSingleton<T> : MonoBehaviour where T : PersistentMonoSingleton<T>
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
            DontDestroyOnLoad(gameObject);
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
