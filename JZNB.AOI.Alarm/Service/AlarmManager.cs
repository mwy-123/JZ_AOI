using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Service.DbService;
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
        /// 上一次上报同一类报警”的时间戳
        /// string :是一个组合字符串
        /// DateTime: 上次报警时间
        /// </summary>
        private readonly ConcurrentDictionary<string, DateTime> _lastRaiseTimes = new();

        /// <summary>
        /// 实时未清除报警的内存映射集合。
        /// </summary>
        private readonly ConcurrentDictionary<Guid, AlarmMode> _active = new();
        /// <summary>
        /// 去重窗口时长，用于抑制短时间重复报警。
        /// </summary>
        private  TimeSpan _dedupeWindow { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>
        /// 新增报警事件 -> 其他模块
        /// </summary>
        public event Action<AlarmMode> AlarmAdded;

        /// <summary>
        /// 清除报警事件 -> 其他模块
        /// </summary>
        public event Action<AlarmMode> AlarmCleared;

        /// <summary>
        /// 新增报警事件 -> UI界面
        /// </summary>
        public event Action<AlarmMode> AlarmAddUI;

        /// <summary>
        /// 清除报警事件 -> UI界面
        /// </summary>
        public event Action<AlarmMode> AlarmClearUI;

        /// <summary>
        /// 触发弹窗事件（满足弹窗策略时触发，由 UI 层展现）。
        /// </summary>
        public event Action<AlarmMode> PopupRequested;

        /// <summary>
        /// 弹窗策略委托：返回 true 则触发弹窗。
        /// </summary>
        public Func<AlarmMode, bool> ShouldPopup { get; set; } = a => a.IsShowAlarmUI || a.AlarmLevel >= AlarmLevel.EquipmentSafety;

        private AlarmManager(TimeSpan? dedupeWindow = null)
        {
            if (dedupeWindow != null)
            {
                _dedupeWindow = (TimeSpan)dedupeWindow;
            }

        }

        #region 报警加入队列
        /// <summary>
        /// AlarmMode做入参 同步加入报警队列
        /// </summary>
        /// <param name="alarmMode">报警实体模型</param>
        /// <returns>加入成功返回 true</returns>
        public bool AddAlarm(AlarmMode alarmMode)
        {
            return AddAlarmAsync(alarmMode).GetAwaiter().GetResult();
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
            return AddAlarmAsync(alarmType, alarmSource, alarmLevel, alarmState).GetAwaiter().GetResult();
        }


        /// <summary>
        /// 新增一条报警：加入实时队列、触发事件，并进入缓冲等待批量入库。
        /// </summary>
        /// <param name="alarm">报警实体</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> AddAlarmAsync(AlarmMode alarm)
        {
            if (alarm.AlarmId == Guid.Empty) alarm.AlarmId = Guid.NewGuid();
            if (alarm.OccurTime == default) alarm.OccurTime = DateTime.Now;
            alarm.AlarmState = AlarmState.Set;

            if (IsDuplicate(alarm))
            {
                LogService.Instance.Info($"有重复报警: {alarm.Message} | {alarm.SourceInfo}");
                return true;
            }

            _active[alarm.AlarmId] = alarm;
            AlarmAdded?.Invoke(alarm);
            AlarmAddUI?.Invoke(alarm);
            // 判断是否需要弹窗  需要则触发弹窗事件
            if (ShouldPopup(alarm)) PopupRequested?.Invoke(alarm);

            //写入数据库
            var ctx = AlarmDBService<AlarmMode>.Instance;
            if (ctx != null)
            {
                await ctx.WriteSingleAsync(alarm);
            }
            LogService.Instance.Info($"报警已触发: {alarm.Message} | {alarm.SourceInfo}");
            return true;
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
            var alarm = new AlarmMode
            {
                AlarmType = type,
                AlarmSource = source,
                AlarmLevel = level,
                AlarmState = state,
                OccurTime = DateTime.Now
            };
            return AddAlarmAsync(alarm);
        }
        #endregion

        /// <summary>
        /// 清除一条报警：移除实时队列并更新数据库状态为 Clear。
        /// </summary>
        /// <param name="alarmId">报警ID</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> ClearAsync(AlarmMode alarmMode)
        {
            if (!_active.TryRemove(alarmMode.AlarmId, out var alarm)) return false;
            var now = DateTime.Now;
            alarm.ClearTime = now;
            alarm.AlarmState = AlarmState.Cleared;
            AlarmCleared?.Invoke(alarmMode);
            AlarmClearUI?.Invoke(alarmMode);
            var ctx = AlarmDBService<AlarmMode>.Instance;
            if (ctx == null) return false;
            var ok = await ctx.UpdateStateAsync(alarmMode.AlarmId, AlarmState.Cleared, now);
            LogService.Instance.Info($"报警已清除: {alarm.Message} | {alarm.SourceInfo}");
            return ok;
        }

        /// <summary>
        /// 清除多条报警：移除实时队列并更新数据库状态为 Clear。
        /// </summary>
        /// <param name="alarmIds"></param>
        /// <returns></returns>
        public async Task<bool> ClearAsync(IEnumerable<AlarmMode> alarmIds)
        {
            var list = alarmIds?.ToList() ?? new List<AlarmMode>();
            var now = DateTime.Now;
            foreach (var item in list)
            {
                if (_active.TryRemove(item.AlarmId, out var alarm))
                {
                    alarm.ClearTime = now;
                    alarm.AlarmState = AlarmState.Cleared;
                    AlarmCleared?.Invoke(alarm);
                    AlarmClearUI?.Invoke(alarm);
                }
            }
            var ctx = AlarmDBService<AlarmMode>.Instance;
            if (ctx == null) return false;
            return await ctx.UpdateStateBatchAsync(list, AlarmState.Cleared, now);
        }

        /// <summary>
        /// 仅移除实时队列，不更新数据库（用于特殊场景）。
        /// </summary>
        /// <param name="alarmId">报警ID</param>
        /// <returns>移除成功返回 true</returns>
        public bool RemoveRealtimeOnly(Guid alarmId)
        {
            return _active.TryRemove(alarmId, out _);
        }



        /// <summary>
        /// 判断是否短时间重复报警，避免频繁弹窗与入队。
        /// </summary>
        /// <param name="alarm"></param>
        /// <returns>True：重复  false：不重复</returns>
        private bool IsDuplicate(AlarmMode alarm)
        {
            var now = DateTime.Now;
            var key = $"{alarm.Message}|{alarm.AlarmType}|{alarm.AlarmSource}|{alarm.AlarmLevel}";
            if (_lastRaiseTimes.TryGetValue(key, out var last))
            {
                if ((now - last) <= _dedupeWindow) return true;
            }
            _lastRaiseTimes[key] = now;
            return false;
        }

        /// <summary>
        /// 根据报警ID获取报警信息。
        /// </summary>
        /// <param name="alarmId"></param>
        /// <returns></returns>
        /// <exception cref="NotImplementedException"></exception>
        public AlarmMode GetAlarmInfo(Guid alarmId)
        {
            if (_active.TryGetValue(alarmId, out var alarm))
            {
                return alarm;
            }
            return null;
        }
    }
}
