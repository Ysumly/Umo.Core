// Author: Umo <3356455519@qq.com>

using System;

namespace Umo.Core.Log
{
    /// <summary>
    /// 带标签的日志记录器（值类型，零堆分配）。
    /// 使用 LogUtil.WithTag("Audio") 获取，所有日志自动添加 [Audio] 前缀。
    ///
    /// 使用方式：
    /// <code>
    ///   var log = LogUtil.WithTag("AudioManager");
    ///   log.Debug("BGM 切换完成");
    ///   log.Warning("音量超出范围: {0}", vol);
    ///   log.Error("AudioSource 池耗尽");
    /// </code>
    /// </summary>
    public readonly struct TaggedLogger
    {
        private readonly string _tag;

        internal TaggedLogger(string tag) { _tag = tag; }

        private string Format(string msg) => $"[{_tag}] {msg}";
        private string Format(string fmt, object[] args) => $"[{_tag}] {(args.Length > 0 ? string.Format(fmt, args) : fmt)}";

        public void Debug(string msg) => LogUtil.Debug(Format(msg));
        public void Debug(string fmt, params object[] args) => LogUtil.LogFormatInternal(LogLevel.Debug, Format(fmt, args));

        public void Info(string msg) => LogUtil.Info(Format(msg));
        public void Info(string fmt, params object[] args) => LogUtil.LogFormatInternal(LogLevel.Info, Format(fmt, args));

        public void Warning(string msg) => LogUtil.Warning(Format(msg));
        public void Warning(string fmt, params object[] args) => LogUtil.LogFormatInternal(LogLevel.Warning, Format(fmt, args));

        public void Error(string msg) => LogUtil.Error(Format(msg));
        public void Error(string fmt, params object[] args) => LogUtil.LogFormatInternal(LogLevel.Error, Format(fmt, args));
        public void Error(Exception ex, string msg = null) => LogUtil.Error(ex, Format(msg ?? ex.Message));
    }
}
