using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.Alarm;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace JZNB.AOI.Service.Alarm
{
    /// <summary>
    /// 报警服务接口
    /// </summary>
    public interface IAlarmService
    {
        event Action<AlarmEventArgs> AlarmAdded;
        event Action<AlarmEventArgs> AlarmCleared;

        /// <summary>
        /// 添加报警
        /// </summary>
        bool AddAlarm(AlarmCode code);

        /// <summary>
        /// 添加报警
        /// </summary>
        Task<bool> AddAlarmAsync(AlarmCode code);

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



        //***************************************报警订阅相关****************************************//
        /*
         Action<AlarmEventArgs>： 报警事件处理函数的委托类型，接受一个 AlarmEventArgs 参数，包含报警的详细信息。
         AlarmSubscription： 报警订阅选项的类，允许订阅者指定过滤条件和调度选项。
                    options.MinLevel： 指定要接收的最低报警级别。为null不过滤
                    options.Source： 指定要接收的报警来源。为null不过滤
                    options.Predicate： 一个委托函数，用于根据自定义条件过滤报警 报警符合条件返回true 执行处理函数
                    options.DispatchOnUI： 指示是否在UI线程上调度报警事件处理函数。
                    options.IsShowAlarmUI： 指示是否显示报警弹窗。
                    options.EnableManualClear： 指示是否允许手动清除报警。=> 暂时未用
                    options.Dispatcher： WPF的调度器，用于在在特定 UI 线程调度事件处理函数。
                    options.SyncContext： 返回到订阅时指定的 SynchronizationContext中调度事件处理函数。
                    options.Scheduler：用 TaskScheduler 控制并发与顺序（串行、限并发、指定队列），也可绑定 UI 调度器
                    options.IncludeCleared： 标志 是否接收“清除报警”的事件
            订阅方法返回一个 Guid 令牌，表示订阅的唯一标识符。取消订阅时需要使用该令牌。

         使用示例：
        1、UI线程订阅
        Guid = IAlarmService.Subscribe(e => AddQuickAlarm(e.Alarm),new AlarmSubscription
        {
        其他根据自己需求来设置
        DispatchOnUI = true
        });

        2、回到订阅者上下文 -> 在订阅时显式声明一个支持回到自身线程的 SynchronizationContext ，后续触发就会通过它回到那个上下文执行
        UI线程用示例1   示例2可能会死锁
        // 在线程上先捕获上下文
        var ctx = SynchronizationContext.Current; // UI 上是 DispatcherSynchronizationContext
        AlarmGuid = AlarmManager.Instance.Subscribe(
        e => ProcessOnMyContext(e.Alarm),
        new AlarmSubscription { SyncContext = ctx });

        3、使用 TaskScheduler 控制并发与顺序
        var serial = new ConcurrentExclusiveSchedulerPair().ExclusiveScheduler;
        AlarmGuid = AlarmManager.Instance.Subscribe(
        e => ProcessSerial(e.Alarm), // 不做 UI 操作
        new AlarmSubscription { Scheduler = serial, IncludeCleared = true });

        4、不使用任何调度选项，直接在线程池线程上执行（适用于不涉及 UI 操作的场景）
        AlarmGuid = AlarmManager.Instance.Subscribe(
    e => WriteLog(e.Alarm),           不做 UI 操作
    new AlarmSubscription  });        不指定上下文则走线程池 
         */
        //***************************************报警订阅相关****************************************//
        Guid Subscribe(Action<AlarmEventArgs> handler, AlarmSubscription options);
        bool Unsubscribe(Guid token);

        int UnsubscribeAll();
    }
}