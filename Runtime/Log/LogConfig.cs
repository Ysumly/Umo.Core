// Author: Umo <3356455519@qq.com>

using System;
using System.IO;
using UnityEngine;

namespace Umo.Core.Log
{
    /// <summary>
    /// 日志运行时配置。静态属性，可在运行时动态修改。
    /// 默认情况下 Debug/Info 等级日志仅 Editor 输出，Warning/Error 在所有平台输出。
    /// </summary>
    public static class LogConfig
    {
        private static LogLevel _level = LogLevel.Debug;
        private static bool _enableFileOutput = false;
        private static string _fileDirectory = null;
        private static int _maxFileCount = 10;
        private static readonly object _lock = new();

        /// <summary>
        /// 自动根据运行环境设置默认日志级别。
        /// Editor → Debug（全输出）。Build → Warning（Debug/Info 零开销跳过）。
        /// 如需在 Build 中调试，手动设置 LogConfig.Level = LogLevel.Debug 即可覆盖。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoConfigure()
        {
#if !UNITY_EDITOR
            _level = LogLevel.Warning;
#endif
        }

        /// <summary>
        /// 当前日志级别。低于此级别的日志会被过滤。
        /// 默认 Debug（显示全部）。可设为 Warning 只看警告和错误，或 None 完全静默。
        /// </summary>
        public static LogLevel Level
        {
            get => _level;
            set { lock (_lock) _level = value; }
        }

        /// <summary>
        /// 是否启用文件输出。
        /// 默认 false。开启后 Warning + Error 写入文件，Error 强制写入（不受 Level 控制）。
        /// </summary>
        public static bool EnableFileOutput
        {
            get => _enableFileOutput;
            set { lock (_lock) _enableFileOutput = value; }
        }

        /// <summary>
        /// 日志文件目录。默认 Application.persistentDataPath/logs/。
        /// </summary>
        public static string FileDirectory
        {
            get
            {
                if (string.IsNullOrEmpty(_fileDirectory))
                    _fileDirectory = Path.Combine(Application.persistentDataPath, "logs");
                return _fileDirectory;
            }
            set { lock (_lock) _fileDirectory = value; }
        }

        /// <summary>
        /// 最多保留的日志文件数（超出删除最旧的）。
        /// 默认 10。
        /// </summary>
        public static int MaxFileCount
        {
            get => _maxFileCount;
            set { lock (_lock) _maxFileCount = Math.Max(1, value); }
        }

        /// <summary>
        /// 线程安全锁对象（供 LogUtil 使用）。
        /// </summary>
        internal static object Lock => _lock;
    }
}
