using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.NavContainer;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Alarm.Service
{
    /// <summary>
    /// 报警静态类：为外部模块提供统一的报警接口
    /// </summary>
    public class AlarmManager
    {
        private static readonly Lazy<AlarmManager> _instance = new(() => new AlarmManager(), LazyThreadSafetyMode.ExecutionAndPublication);
        public static AlarmManager Instance => _instance.Value;


        /// <summary>
        /// 新增报警事件 -> 其他模块
        /// </summary>
        public event Action<AlarmMode> AlarmAdded;

        /// <summary>
        /// 清除报警事件 -> 其他模块
        /// </summary>
        public event Action<AlarmMode> AlarmCleared;


        private readonly IAlarmService _svc = (IAlarmService)(NavService.Services?.GetService(typeof(IAlarmService)) ?? new AlarmService());


        private AlarmManager(TimeSpan? dedupeWindow = null)
        {
            _svc.AlarmAdded += e => { AlarmAdded?.Invoke(e.Alarm); AlarmAdded?.Invoke(e.Alarm); };
            _svc.AlarmCleared += e => { AlarmCleared?.Invoke(e.Alarm); AlarmCleared?.Invoke(e.Alarm); };
        }

        #region 报警加入队列
        /// <summary>
        /// AlarmMode做入参 同步加入报警队列
        /// </summary>
        /// <param name="alarmMode">报警实体模型</param>
        /// <returns>加入成功返回 true</returns>
        public bool AddAlarm(AlarmMode alarmMode)
        {
            return _svc.AddAlarm(alarmMode);
        }



        /// <summary>
        /// 传入具体类型参数，同步加入报警队列
        /// </summary>
        /// <param name="alarmType">报警类型</param>
        /// <param name="alarmSource">报警来源</param>
        /// <param name="alarmLevel">报警级别</param>
        /// <param name="alarmState">报警状态 </param>
        /// <returns>加入成功返回 true</returns>
        public bool AddAlarm(AlarmType alarmType, AlarmSource alarmSource, AlarmLevel alarmLevel, AlarmState alarmState)
        {
            return _svc.AddAlarm(alarmType, alarmSource, alarmLevel, alarmState);
        }


        /// <summary>
        /// 新增一条报警：加入实时队列、触发事件，并进入缓冲等待批量入库。
        /// </summary>
        /// <param name="alarm">报警实体</param>
        /// <returns>成功返回 true</returns>
        public Task<bool> AddAlarmAsync(AlarmMode alarm)
        {
            return _svc.AddAlarmAsync(alarm);
        }

        /// <summary>
        /// 新增报警的参数化重载，内部构造实体后调用主方法。
        /// </summary>
        /// <param name="type">报警类型</param>
        /// <param name="source">报警来源</param>
        /// <param name="level">报警级别</param>
        /// <param name="state">报警状态</param>
        /// <returns>成功返回 true</returns>
        public Task<bool> AddAlarmAsync(AlarmType type, AlarmSource source, AlarmLevel level, AlarmState state)
        {
            return _svc.AddAlarmAsync(type, source, level, state);
        }
        #endregion

        /// <summary>
        /// 清除一条报警：移除实时队列并更新数据库状态为 Clear。
        /// </summary>
        /// <param name="alarmId">报警ID</param>
        /// <returns>成功返回 true</returns>
        public Task<bool> ClearAsync(AlarmMode alarmMode)
        {
            return _svc.ClearAsync(alarmMode);
        }

        /// <summary>
        /// 清除多条报警：移除实时队列并更新数据库状态为 Clear。
        /// </summary>
        /// <param name="alarmIds"></param>
        /// <returns></returns>
        public Task<bool> ClearAsync(IEnumerable<AlarmMode> alarmIds)
        {
            return _svc.ClearAsync(alarmIds);
        }

        /// <summary>
        /// 仅移除实时队列，不更新数据库（用于特殊场景）。
        /// </summary>
        /// <param name="alarmId">报警ID</param>
        /// <returns>移除成功返回 true</returns>
        public bool RemoveRealtimeOnly(Guid alarmId)
        {
            return _svc.RemoveRealtimeOnly(alarmId);
        }

        /// <summary>
        /// 同步查询指定时间范围内的报警记录。
        /// </summary>
        /// <param name="startTime">起始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns></returns>
        public List<AlarmMode> QueryAlarms(DateTime startTime,DateTime endTime)
        {
            return _svc.QueryAlarms(startTime, endTime);
        }

        /// <summary>
        /// 异步查询指定时间范围内的报警记录。
        /// </summary>
        /// <param name="startTime">起始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns></returns>
        public Task<List<AlarmMode>> QueryAlarmsAsync(DateTime startTime, DateTime endTime)
        {
            return _svc.QueryAlarmsAsync(startTime, endTime);
        }


        /// <summary>
        /// 根据报警ID获取报警信息。
        /// </summary>
        /// <param name="alarmId"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public AlarmMode GetAlarmInfo(Guid alarmId)
        {
            return _svc.GetAlarmInfo(alarmId);
        }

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
        Guid = AlarmManager.Instance.Subscribe(e => AddQuickAlarm(e.Alarm),new AlarmSubscription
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

        /// <summary>
        /// 订阅报警事件。
        /// </summary>
        /// <param name="handler">报警事件处理函数</param>
        /// <param name="options">报警订阅选项</param>
        /// <returns></returns>
        public Guid Subscribe(Action<AlarmEventArgs> handler, AlarmSubscription options)
        {
            return _svc.Subscribe(handler, options);
        }

        /// <summary>
        /// 取消订阅报警事件
        /// </summary>
        /// <param name="token">订阅令牌</param>
        /// <returns>是否成功</returns>
        public bool Unsubscribe(Guid token)
        {
            return _svc.Unsubscribe(token);
        }

        public int UnsubscribeAll()
        {
            return _svc.UnsubscribeAll();
        }

    }
}
