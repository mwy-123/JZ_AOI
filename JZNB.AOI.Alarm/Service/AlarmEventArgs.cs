using System;
using JZNB.AOI.Model;
using JZNB.AOI.Common;

namespace JZNB.AOI.Alarm.Service
{
    /// <summary>
    /// 事件载体：报警事件参数
    /// </summary>
    public sealed class AlarmEventArgs : EventArgs
    {
        public AlarmMode Alarm { get; init; }
        public AlarmLevel Level => Alarm.AlarmLevel;
        public AlarmType Type => Alarm.AlarmType;
        public AlarmSource Source => Alarm.AlarmSource;
    }
}