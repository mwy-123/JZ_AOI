using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using JZNB.AOI.Common;

namespace JZNB.AOI.Model.Alarm
{
    /// <summary>
    /// 报警订阅选项
    /// </summary>
    public sealed class AlarmSubscription
    {
        /// <summary>
        /// 最小报警级别，
        /// 只接收等级 ≥ 该值的事件 
        /// null 表示不筛选
        /// </summary>
        public AlarmLevel? MinLevel { get; init; }

        /// <summary>
        /// 报警来源，
        /// 只接收来自该来源的事件 
        /// null 表示不筛选
        /// </summary>
        public AlarmSource? Source { get; init; }

        /// <summary>
        /// 自定义筛选逻辑，返回 true 表示接收该事件 
        /// null 表示不筛选
        /// </summary>
        public Func<AlarmMode, bool> Predicate { get; init; }

        /// <summary>
        /// 是否在UI线程调度，默认 false
        /// </summary>
        public bool DispatchOnUI { get; init; } = false;

        /// <summary>
        /// 是否显示报警弹窗UI，默认 false
        /// </summary>
        public bool IsShowAlarmUI { get; init; } = false;

        /// <summary>
        /// 是否可以手动清除
        /// </summary>
        public bool EnableManualClear { get; set; } = true;

        /// <summary>
        /// UI线程调度器，有多个 Dispatcher 时可指定具体的一个；
        /// 如果只有一个 UI 线程，则无需指定该属性  使用 DispatchOnUI 即可
        /// </summary>
        public Dispatcher Dispatcher { get; init; }

        /// <summary>
        /// 指定同步上下文；
        ///初始化时捕获目标线程的同步上下文
        ///后续报警事件的处理逻辑可通过它切换到目标线程执行
        /// </summary>
        public SynchronizationContext SyncContext { get; init; }

        /// <summary>
        /// 指定任务调度器；
        /// 分发时 Task.Factory.StartNew(..., Scheduler) 在该调度器上执行
        /// TaskScheduler.Current：哪个线程在执行这段赋值代码，就捕获这个线程的调度器
        /// </summary>
        public TaskScheduler Scheduler { get; init; } = TaskScheduler.Current;

        /// <summary>
        /// 接收清除报警通知还是新增报警通知
        /// 默认 false 表示只接收“新增报警”通知
        /// true 则为 清除报警 通知
        /// </summary>
        public bool IncludeCleared { get; init; } = false;
    }
}