using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Threading;
using System.Threading;
using JZNB.AOI.Model;
using JZNB.AOI.Common;

namespace JZNB.AOI.Alarm.Service
{
    /// <summary>
    /// 报警服务接口
    /// </summary>
    public interface IAlarmService
    {
        event Action<AlarmEventArgs> AlarmAdded;
        event Action<AlarmEventArgs> AlarmCleared;

        Task<bool> AddAlarmAsync(AlarmMode alarm);
        Task<bool> AddAlarmAsync(AlarmType type, AlarmSource source, AlarmLevel level, AlarmState state);
        bool AddAlarm(AlarmMode alarm);
        bool AddAlarm(AlarmType type, AlarmSource source, AlarmLevel level, AlarmState state);

        Task<bool> ClearAsync(AlarmMode alarm);
        Task<bool> ClearAsync(IEnumerable<AlarmMode> alarms);

        bool RemoveRealtimeOnly(Guid alarmId);

        List<AlarmMode> QueryAlarms(DateTime startTime, DateTime endTime);
        Task<List<AlarmMode>> QueryAlarmsAsync(DateTime startTime, DateTime endTime);

        AlarmMode GetAlarmInfo(Guid alarmId);

        Guid Subscribe(Action<AlarmEventArgs> handler, AlarmSubscription options);
        bool Unsubscribe(Guid token);

        int UnsubscribeAll();
    }
}