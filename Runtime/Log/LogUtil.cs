// Author: Umo <3356455519@qq.com>

using System;
using System.IO;
using UnityEngine;

namespace Umo.Core.Log
{
    /// <summary>
    /// 轻量级日志工具 — 纯静态 API。
    ///
    /// 编辑器模式：始终输出到 Console。
    /// 运行时 Build：受 LogConfig.Level 控制，Error 级别强制写文件。
    ///
    /// 使用方式：
    /// <code>
    ///   LogUtil.Debug("玩家位置: {0}", transform.position);
    ///   LogUtil.Warning("资源加载慢: {0}ms", loadTime);
    ///   LogUtil.Error("网络连接失败: {0}", url);
    ///   LogUtil.LogToFile("手动记录一条关键信息");
    /// </code>
    /// </summary>
    public static class LogUtil
    {
        private static string _currentLogPath;
        private static bool _fileInitialized;

        // ==================== 日志 API ====================

        /// <summary>
        /// 输出 Debug 级别日志。
        /// </summary>
        public static void Debug(string message)
        {
            Log(LogLevel.Debug, message);
        }

        /// <summary>
        /// 输出 Debug 级别日志（格式化）。
        /// </summary>
        public static void Debug(string format, params object[] args)
        {
            LogFormat(LogLevel.Debug, format, args);
        }

        /// <summary>
        /// 输出 Info 级别日志。
        /// </summary>
        public static void Info(string message)
        {
            Log(LogLevel.Info, message);
        }

        /// <summary>
        /// 输出 Info 级别日志（格式化）。
        /// </summary>
        public static void Info(string format, params object[] args)
        {
            LogFormat(LogLevel.Info, format, args);
        }

        /// <summary>
        /// 输出 Warning 级别日志。Editor Console + 可选文件写入。
        /// </summary>
        public static void Warning(string message)
        {
            Log(LogLevel.Warning, message);
        }

        /// <summary>
        /// 输出 Warning 级别日志（格式化）。
        /// </summary>
        public static void Warning(string format, params object[] args)
        {
            LogFormat(LogLevel.Warning, format, args);
        }

        /// <summary>
        /// 输出 Error 级别日志。Editor Console + 强制写文件。
        /// </summary>
        public static void Error(string message)
        {
            Log(LogLevel.Error, message);
        }

        /// <summary>
        /// 输出 Error 级别日志（格式化）。
        /// </summary>
        public static void Error(string format, params object[] args)
        {
            LogFormat(LogLevel.Error, format, args);
        }

        /// <summary>
        /// 输出 Error 级别日志，携带异常信息。
        /// </summary>
        public static void Error(Exception exception, string message = null)
        {
            var full = message != null
                ? $"{message}\n{exception.GetType().Name}: {exception.Message}\n{exception.StackTrace}"
                : $"{exception.GetType().Name}: {exception.Message}\n{exception.StackTrace}";
            Log(LogLevel.Error, full);
        }

        /// <summary> 创建带标签的日志记录器。所有日志自动添加 [tag] 前缀。 </summary>
        public static TaggedLogger WithTag(string tag) => new(tag);

        // ==================== 文件 API ====================

        /// <summary>
        /// 手动将一条消息写入日志文件。不受 LogLevel 控制。
        /// </summary>
        public static void LogToFile(string message)
        {
            WriteFile($"[Manual] {message}");
        }

        /// <summary>
        /// 清空所有日志文件。
        /// </summary>
        public static void ClearLogFiles()
        {
            try
            {
                var dir = LogConfig.FileDirectory;
                if (Directory.Exists(dir))
                {
                    foreach (var file in Directory.GetFiles(dir, "log_*.txt"))
                        File.Delete(file);
                }
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError($"[LogUtil] 清空日志文件失败: {e.Message}");
            }
        }

        /// <summary>
        /// 获取所有日志文件路径（按时间倒序）。
        /// </summary>
        public static string[] GetLogFiles()
        {
            var dir = LogConfig.FileDirectory;
            if (!Directory.Exists(dir)) return Array.Empty<string>();

            var files = Directory.GetFiles(dir, "log_*.txt");
            Array.Sort(files, (a, b) => string.Compare(b, a));
            return files;
        }

        // ==================== 核心实现 ====================

        /// <summary>
        /// 延迟格式化的日志输出 — 仅在级别检查通过后才格式化，避免 Build 中的不必要分配。
        /// </summary>
        internal static void LogFormatInternal(LogLevel level, string message)
        {
            if (level < LogConfig.Level) return;
            Log(level, message);
        }

        private static void LogFormat(LogLevel level, string format, object[] args)
        {
            // 先做级别过滤，避免 string.Format 的分配
            if (level < LogConfig.Level) return;

            var message = args.Length > 0 ? string.Format(format, args) : format;
            Log(level, message);
        }

        private static void Log(LogLevel level, string message)
        {
            // 级别过滤（最关键的性能优化点）
            if (level < LogConfig.Level) return;

            var formatted = FormatMessage(level, message);

#if UNITY_EDITOR
            WriteConsole(level, formatted);
#else
            if (level >= LogLevel.Warning)
                WriteConsole(level, formatted);
#endif

            // 文件输出：Warning+ 可选，Error 强制
            if (LogConfig.EnableFileOutput || level >= LogLevel.Error)
                WriteFile(formatted);
        }

        private static void WriteConsole(LogLevel level, string message)
        {
            switch (level)
            {
                case LogLevel.Debug:
                case LogLevel.Info:
                    UnityEngine.Debug.Log(message);
                    break;
                case LogLevel.Warning:
                    UnityEngine.Debug.LogWarning(message);
                    break;
                case LogLevel.Error:
                    UnityEngine.Debug.LogError(message);
                    break;
            }
        }

        private static void WriteFile(string message)
        {
            lock (LogConfig.Lock)
            {
                try
                {
                    EnsureFileReady();

                    var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}{Environment.NewLine}";
                    File.AppendAllText(_currentLogPath, line);

                    // 检查是否需要轮转
                    CheckRotation();
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogError($"[LogUtil] 写入日志文件失败: {e.Message}");
                }
            }
        }

        private static void EnsureFileReady()
        {
            if (_fileInitialized && File.Exists(_currentLogPath)) return;

            var dir = LogConfig.FileDirectory;
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            _currentLogPath = Path.Combine(dir, $"log_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt");
            _fileInitialized = true;
        }

        private static void CheckRotation()
        {
            if (LogConfig.MaxFileCount <= 0) return;

            var files = GetLogFiles();
            if (files.Length > LogConfig.MaxFileCount)
            {
                // 删除最旧的（数组已按名称倒序排列，最后一个是最旧的）
                for (int i = LogConfig.MaxFileCount; i < files.Length; i++)
                {
                    try { File.Delete(files[i]); }
                    catch { /* 忽略删除失败 */ }
                }
            }
        }

        private static string FormatMessage(LogLevel level, string message)
        {
            var tag = level switch
            {
                LogLevel.Debug => "[DBG]",
                LogLevel.Info => "[INF]",
                LogLevel.Warning => "[WRN]",
                LogLevel.Error => "[ERR]",
                _ => "[LOG]"
            };
            return $"{tag} {message}";
        }
    }
}
