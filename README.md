# Umo Core (com.umo.core)

## 概述

Umo Framework 核心基础设施。包含单例体系、计时器、ManagerHub 管理器框架、事件总线、日志工具。

## 核心类

| 类 | 命名空间 | 说明 |
|---|---|---|
| `Singleton<T>` | `Umo.Core.Singlenton` | 纯 C# 线程安全单例 |
| `MonoSingleton<T>` | `Umo.Core.Singlenton` | MonoBehaviour 场景单例 |
| `PersistentMonoSingleton<T>` | `Umo.Core.Singlenton` | 跨场景持久单例 |
| `ScriptableSingleton<T>` | `Umo.Core.Singlenton` | ScriptableObject 单例 |
| `GameTimeManager` | `Umo.Core.Timer` | 全局时间管理器 |
| `Timer` / `RealTimer` | `Umo.Core.Timer` | 计时器 |
| `ManagerHub` | `Umo.Core.Managers` | 管理器中输 |
| `IManager` | `Umo.Core.Managers` | 管理器接口 |
| `BaseManager` | `Umo.Core.Managers` | 默认实现 |
| `ManagerEventBus` | `Umo.Core.Events` | 事件总线 |
| `LogUtil` | `Umo.Core.Log` | 日志工具 |
| `AutoBootstrap` | `Umo.Core.Managers` | 零配置启动 |

## 使用

```csharp
using Umo.Core;
using Umo.Core.Log;
using Umo.Core.Managers;
using Umo.Core.Events;
```

所有包（audio/save/scene/ui/network/resource/async/pool/timer-ext）依赖此包。
