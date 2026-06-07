// Author: Umo <3356455519@qq.com>

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Umo.Core.Log;
using Umo.Core.Singlenton;

namespace Umo.Core.Managers
{
    /// <summary>
    /// 管理器中枢 — Manager of Managers 框架的核心。
    /// 全局单例（基于 PersistentMonoSingleton），负责管理器的注册、依赖解析、
    /// 生命周期编排和统一访问。
    ///
    /// 使用方式：
    /// <code>
    ///   // 在任何地方获取中枢并启动
    ///   ManagerHub.Instance.Bootstrap();
    ///
    ///   // 获取已注册的管理器
    ///   var audio = ManagerHub.Instance.Get<AudioManager>();
    /// </code>
    /// </summary>
    public class ManagerHub : PersistentMonoSingleton<ManagerHub>
    {
        /// <summary> 在 Bootstrap 完成（所有管理器 OnReady）后触发 </summary>
        public event Action OnHubReady;

        /// <summary> 在 ShutdownAll 开始时触发 </summary>
        public event Action OnHubShutdown;

        private readonly Dictionary<Type, IManager> _managers = new();
        private readonly List<IManager> _initOrder = new();
        private bool _isReady;

        // ==================== 属性 ====================

        /// <summary> Hub 是否已就绪（所有管理器均已完成初始化） </summary>
        public bool IsReady => _isReady;

        /// <summary> 已注册的管理器总数 </summary>
        public int ManagerCount => _managers.Count;

        /// <summary> 按初始化顺序排列的管理器列表（Bootstrap 完成后可用） </summary>
        public IReadOnlyList<IManager> InitializationOrder => _initOrder.AsReadOnly();

        // ==================== 注册 / 注销 ====================

        /// <summary>
        /// 注册一个管理器实例。
        /// 通常在 Awake/Start 中调用，或由 AutoDiscover 自动调用。
        /// 重复注册同一类型会覆盖旧实例。
        /// </summary>
        public void Register<T>(T manager) where T : IManager
        {
            if (manager == null)
            {
                LogUtil.Error("[ManagerHub] 尝试注册 null 管理器。");
                return;
            }
            var type = typeof(T);
            if (_managers.ContainsKey(type))
            {
                LogUtil.Warning($"[ManagerHub] 管理器 {type.Name} 已注册，将被覆盖。");
            }
            _managers[type] = manager;
        }

        /// <summary>
        /// 通过类型注册管理器（适用于非泛型场景）。
        /// </summary>
        public void Register(Type type, IManager manager)
        {
            if (type == null || manager == null)
            {
                LogUtil.Error("[ManagerHub] Register 参数为 null。");
                return;
            }
            if (!typeof(IManager).IsAssignableFrom(type))
            {
                LogUtil.Error($"[ManagerHub] {type.Name} 未实现 IManager。");
                return;
            }
            if (_managers.ContainsKey(type))
            {
                LogUtil.Warning($"[ManagerHub] 管理器 {type.Name} 已注册，将被覆盖。");
            }
            _managers[type] = manager;
        }

        /// <summary>
        /// 注销一个管理器。
        /// </summary>
        public void Unregister<T>() where T : IManager
        {
            _managers.Remove(typeof(T));
        }

        // ==================== 访问 ====================

        /// <summary>
        /// 获取已注册的管理器实例。
        /// 若未注册或尚未就绪，返回 null。
        /// </summary>
        public T Get<T>() where T : class, IManager
        {
            if (_managers.TryGetValue(typeof(T), out var manager))
                return manager as T;
            return null;
        }

        /// <summary>
        /// 安全获取管理器，附带调试日志。
        /// </summary>
        public T Require<T>() where T : class, IManager
        {
            var result = Get<T>();
            if (result == null)
            {
                LogUtil.Error($"[ManagerHub] 所需管理器 {typeof(T).Name} 未注册或尚未就绪。");
            }
            return result;
        }

        /// <summary>
        /// 获取管理器当前生命周期状态。
        /// 若未注册，返回 Uninitialized。
        /// </summary>
        public ManagerState GetState<T>() where T : IManager
        {
            if (_managers.TryGetValue(typeof(T), out var manager))
                return manager.State;
            return ManagerState.Uninitialized;
        }

        /// <summary>
        /// 通过类型获取管理器当前生命周期状态（非泛型版本）。
        /// 适用于 Editor 脚本等需要在运行时遍历类型的场景。
        /// </summary>
        public ManagerState GetState(Type type)
        {
            if (type == null) return ManagerState.Uninitialized;
            if (_managers.TryGetValue(type, out var manager))
                return manager.State;
            return ManagerState.Uninitialized;
        }

        /// <summary>
        /// 获取所有已注册的管理器类型。
        /// </summary>
        public IEnumerable<Type> GetRegisteredTypes()
        {
            return _managers.Keys.ToArray();
        }

        // ==================== 生命周期编排 ====================

        /// <summary>
        /// 启动初始化流程。
        /// 依次执行：收集 → 排序 → Initialize → PostInitialize → OnReady。
        /// 重复调用会被忽略。
        /// </summary>
        public void Bootstrap()
        {
            if (_isReady)
            {
                LogUtil.Warning("[ManagerHub] Bootstrap 已经执行过，跳过。");
                return;
            }

            LogUtil.Info("[ManagerHub] 开始 Bootstrap...");

            // 1. 自动发现标记了 [Manager] 特性的类
            AutoDiscover();

            if (_managers.Count == 0)
            {
                LogUtil.Warning("[ManagerHub] 没有注册任何管理器，Bootstrap 完成。");
                _isReady = true;
                OnHubReady?.Invoke();
                return;
            }

            var managers = _managers.Values.ToList();

            // 2. 拓扑排序（基于依赖图）
            var sorted = TopologicalSort(managers);

            // 3. Phase 1: Initialize（按依赖顺序）
            foreach (var manager in sorted)
            {
                if (manager.State == ManagerState.Initialized) continue;
                try
                {
                    manager.Initialize();
                }
                catch (Exception e)
                {
                    LogUtil.Error($"[ManagerHub] {manager.GetType().Name}.Initialize() 异常: {e}");
                }
            }

            // 4. Phase 2: PostInitialize（所有管理器 Initialize 完成后）
            foreach (var manager in sorted)
            {
                if (manager.State == ManagerState.Ready) continue;
                try
                {
                    manager.PostInitialize();
                }
                catch (Exception e)
                {
                    LogUtil.Error($"[ManagerHub] {manager.GetType().Name}.PostInitialize() 异常: {e}");
                }
            }

            _initOrder.Clear();
            _initOrder.AddRange(sorted);
            _isReady = true;

            // 5. Phase 3: OnReady 通知
            foreach (var manager in sorted)
            {
                try
                {
                    manager.OnReady();
                }
                catch (Exception e)
                {
                    LogUtil.Error($"[ManagerHub] {manager.GetType().Name}.OnReady() 异常: {e}");
                }
            }

            LogUtil.Info($"[ManagerHub] Bootstrap 完成，共 {sorted.Count} 个管理器就绪。");
            OnHubReady?.Invoke();
        }

        /// <summary>
        /// 按反向依赖顺序关闭所有管理器。
        /// </summary>
        public void ShutdownAll()
        {
            if (!_isReady) return;

            LogUtil.Info("[ManagerHub] 开始 ShutdownAll...");
            OnHubShutdown?.Invoke();
            _isReady = false;

            for (int i = _initOrder.Count - 1; i >= 0; i--)
            {
                try
                {
                    _initOrder[i].Shutdown();
                }
                catch (Exception e)
                {
                    LogUtil.Error($"[ManagerHub] {_initOrder[i].GetType().Name}.Shutdown() 异常: {e}");
                }
            }

            _initOrder.Clear();
            _managers.Clear();
            LogUtil.Info("[ManagerHub] 所有管理器已销毁。");
        }

        // ==================== 内部方法 ====================

        /// <summary>
        /// 自动发现：扫描所有已加载程序集中标记了 [Manager] 的 IManager 实现类。
        /// 对于有 Instance 属性的单例类通过 Instance 获取；对于纯 C# 类通过反射构造。
        /// </summary>
        private void AutoDiscover()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                // 跳过系统程序集以提高性能
                var assemblyName = assembly.GetName().Name;
                if (assemblyName.StartsWith("System") ||
                    assemblyName.StartsWith("Unity") && !assemblyName.StartsWith("UnityEngine") ||
                    assemblyName.StartsWith("Mono.") ||
                    assemblyName.StartsWith("mscorlib") ||
                    assemblyName.StartsWith("netstandard"))
                    continue;

                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException)
                {
                    continue;
                }

                foreach (var type in types)
                {
                    if (type.IsAbstract || type.IsInterface) continue;
                    if (!typeof(IManager).IsAssignableFrom(type)) continue;

                    var attr = type.GetCustomAttribute<ManagerAttribute>(false);
                    if (attr == null) continue;

                    if (_managers.ContainsKey(type)) continue;

                    // 尝试通过 Instance 属性获取（单例模式）
                    var instanceProp = type.GetProperty("Instance",
                        BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
                    if (instanceProp != null && typeof(IManager).IsAssignableFrom(instanceProp.PropertyType))
                    {
                        var instance = instanceProp.GetValue(null) as IManager;
                        if (instance != null)
                        {
                            _managers[type] = instance;
                            LogUtil.Info($"[ManagerHub] 自动发现单例管理器: {type.Name} (Priority={attr.Priority})");
                            continue;
                        }
                    }

                    // Fallback: 反射构造（适用于纯 C# 管理器）
                    try
                    {
                        var instance = Activator.CreateInstance(type) as IManager;
                        if (instance != null)
                        {
                            _managers[type] = instance;
                            LogUtil.Info($"[ManagerHub] 自动发现纯 C# 管理器: {type.Name} (Priority={attr.Priority})");
                        }
                    }
                    catch (Exception e)
                    {
                        LogUtil.Warning($"[ManagerHub] 无法实例化 {type.Name}: {e.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 使用 Kahn 算法进行拓扑排序。
        /// 检测循环依赖，按 Priority 打破环路并发出警告。
        /// </summary>
        private List<IManager> TopologicalSort(List<IManager> managers)
        {
            // 构建类型到管理器的映射
            var managerMap = managers.ToDictionary(m => m.GetType());

            // 构建入度表和邻接表
            var inDegree = managers.ToDictionary(m => m.GetType(), _ => 0);
            var adjacency = managers.ToDictionary(m => m.GetType(), m => new List<Type>());

            foreach (var manager in managers)
            {
                foreach (var depType in manager.Dependencies)
                {
                    if (managerMap.ContainsKey(depType))
                    {
                        // depType → manager（被依赖方指向依赖方）
                        adjacency[depType].Add(manager.GetType());
                        inDegree[manager.GetType()]++;
                    }
                    else
                    {
                        LogUtil.Warning($"[ManagerHub] {manager.GetType().Name} 声明了对 {depType.Name} 的依赖，但后者未注册。");
                    }
                }
            }

            // Kahn 算法：所有入度为 0 的节点入队
            var queue = new Queue<IManager>();
            foreach (var manager in managers)
            {
                if (inDegree[manager.GetType()] == 0)
                    queue.Enqueue(manager);
            }

            var sorted = new List<IManager>();
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                sorted.Add(current);
                foreach (var nextType in adjacency[current.GetType()])
                {
                    inDegree[nextType]--;
                    if (inDegree[nextType] == 0)
                        queue.Enqueue(managerMap[nextType]);
                }
            }

            // 检测循环依赖
            if (sorted.Count < managers.Count)
            {
                var remaining = managers.Except(sorted).ToList();
                var names = string.Join(", ", remaining.Select(m => m.GetType().Name));
                LogUtil.Warning($"[ManagerHub] 检测到循环依赖！涉及: {names}。将按 Priority 打破环路。");
                remaining.Sort((a, b) =>
                {
                    int cmp = a.Priority.CompareTo(b.Priority);
                    if (cmp == 0)
                        cmp = string.Compare(a.GetType().Name, b.GetType().Name, StringComparison.Ordinal);
                    return cmp;
                });
                sorted.AddRange(remaining);
            }

            return sorted;
        }

        // ==================== Unity 生命周期 ====================

        protected override void OnDestroy()
        {
            ShutdownAll();
            base.OnDestroy();
        }

    }
}
