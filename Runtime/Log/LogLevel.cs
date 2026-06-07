// Author: Umo <3356455519@qq.com>

namespace Umo.Core.Log
{
    /// <summary>
    /// 日志级别。级别从低到高：Debug < Info < Warning < Error < None。
    /// 设置 LogConfig.Level 后，低于该级别的日志会被静默。
    /// </summary>
    public enum LogLevel
    {
        /// <summary> 调试信息（最详细） </summary>
        Debug = 0,

        /// <summary> 一般信息 </summary>
        Info = 10,

        /// <summary> 警告 </summary>
        Warning = 20,

        /// <summary> 错误 </summary>
        Error = 30,

        /// <summary> 完全静默, 比如玩家在进行boss战的时候 </summary>
        None = 100
    }
}
