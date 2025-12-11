using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Alarm;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Dialog;
using Microsoft.Extensions.DependencyInjection;
using NetTaste;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace JZNB.AOI.Service.Alarm
{
    /// <summary>
    /// 报警服务
    /// </summary>
    public class AlarmService : IAlarmService
    {
        /// <summary>
        /// 实时报警字典，键为报警ID，值为报警信息
        /// </summary>
        private readonly ConcurrentDictionary<Guid, AlarmMode> _active = new();

        /// <summary>
        /// 最近报警时间字典，键为报警类型+来源，值为最近报警时间
        /// </summary>
        private readonly ConcurrentDictionary<string, DateTime> _lastRaiseTimes = new();
        /// <summary>
        /// 报警订阅字典，键为订阅令牌，值为报警事件处理函数和订阅选项
        /// </summary>
        private readonly ConcurrentDictionary<Guid, (Action<AlarmEventArgs> handler, AlarmSubscription opt)> _subs = new();
        /// <summary>
        /// 报警去重时间窗口
        /// </summary>
        private TimeSpan _dedupeWindow = TimeSpan.FromSeconds(10);

        /// <summary>
        /// 新增报警事件
        /// </summary>
        public event Action<AlarmEventArgs> AlarmAdded;
        /// <summary>
        /// 清除报警事件
        /// </summary>
        public event Action<AlarmEventArgs> AlarmCleared;


        /// <summary>
        /// 添加报警
        /// </summary>
        public bool AddAlarm(AlarmCode code)
        {
            AlarmMode alarmMode = CreateAlarm(code);
            if (alarmMode != null)
            {
                return AddAlarm(alarmMode);
            }
            else
            {
                return false;
            }
        }

        /// <summary>
        /// 通过报警编码添加报警
        /// </summary>
        public async Task<bool> AddAlarmAsync(AlarmCode code)
        {
            try
            {
                var alarm = CreateAlarm(code);

                if (alarm == null)
                {
                    LogService.Instance.Error($"创建报警失败: {code}");
                    return false;
                }

                return await AddAlarmAsync(alarm);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"添加报警异常: {code}, {ex}");
                return false;
            }
        }

        /// <summary>
        /// 添加报警
        /// </summary>
        /// <param name="alarm">报警信息</param>
        /// <returns>是否成功</returns>
        public bool AddAlarm(AlarmMode alarm)
        {
            return AddAlarmAsync(alarm).GetAwaiter().GetResult();
        }

        /// <summary>
        /// 传入报警类型添加报警
        /// </summary>
        /// <param name="alarmType"></param>
        /// <returns></returns>
        public bool AddAlarm(AlarmType alarmType)
        {
            return true;
        }

        /// <summary>
        /// 添加报警
        /// </summary>
        /// <param name="type">报警类型</param>
        /// <param name="source">报警来源</param>
        /// <param name="level">报警级别</param>
        /// <param name="state">报警状态</param>
        /// <returns>是否成功</returns>
        public bool AddAlarm(AlarmType type, AlarmSource source, AlarmLevel level, AlarmState state)
        {
            return AddAlarmAsync(type, source, level, state).GetAwaiter().GetResult();
        }

        /// <summary>
        /// 添加报警异步
        /// </summary>
        /// <param name="alarm">报警信息</param>
        /// <returns>是否成功</returns>
        public async Task<bool> AddAlarmAsync(AlarmMode alarm)
        {
            if (alarm.AlarmId == Guid.Empty) alarm.AlarmId = Guid.NewGuid();
            if (alarm.OccurTime == default) alarm.OccurTime = DateTime.Now;
            alarm.AlarmState = AlarmState.Set;
            alarm.UserName = GlobalData.CurrentUser?.UserName;

            //报警 去重检查
            if (IsDuplicate(alarm))
            {
                LogService.Instance.Info($"有重复报警: {alarm.Message} | {alarm.SourceInfo}");
                return true;
            }

            //入实时队列
            _active[alarm.AlarmId] = alarm;

            //创建事件参数 AlarmEventArgs ，把本次 AlarmMode 放入 Alarm 属性。
            //订阅者可以通过 args.Alarm 读取完整报警信息，同时便捷访问 Level 、 Source
            var args = new AlarmEventArgs { Alarm = alarm };
            //触发“新增报警”事件
            AlarmAdded?.Invoke(args);

            //分发给所有订阅者
            Dispatch(args, false);

            var ctx = BaseDBService<AlarmMode>.Instance;
            if (ctx != null)
            {
                await ctx.WriteSingleAsync(alarm);
            }
            LogService.Instance.Info($"报警已触发: {alarm.Message} | {alarm.SourceInfo}");
            return true;
        }

        /// <summary>
        /// 添加报警异步
        /// </summary>
        /// <param name="type">报警类型</param>
        /// <param name="source">报警来源</param>
        /// <param name="level">报警级别</param>
        /// <param name="state">报警状态</param>
        /// <returns>是否成功</returns>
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
        
        /// <summary>
        /// 清除报警异步
        /// </summary>
        /// <param name="alarmMode">报警信息</param>
        /// <returns>是否成功</returns>
        public async Task<bool> ClearAsync(AlarmMode alarmMode)
        {
            if (!_active.TryRemove(alarmMode.AlarmId, out var alarm)) return false;
            var now = DateTime.Now;
            alarm.ClearTime = now;
            alarm.AlarmState = AlarmState.Cleared;
            var args = new AlarmEventArgs { Alarm = alarm };
            AlarmCleared?.Invoke(args);
            Dispatch(args, true);
            var ctx = BaseDBService<AlarmMode>.Instance;
            if (ctx == null) return false;
            var ok = await ctx.UpdateStateAsync(alarmMode, AlarmState.Cleared, now);
            LogService.Instance.Info($"报警已清除: {alarm.Message} | {alarm.SourceInfo}");
            return ok;
        }
        
        /// <summary>
        /// 清除报警异步
        /// </summary>
        /// <param name="alarmIds">报警ID列表</param>
        /// <returns>是否成功</returns>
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
                    var args = new AlarmEventArgs { Alarm = alarm };
                    AlarmCleared?.Invoke(args);
                    Dispatch(args, true);
                }
            }
            var ctx = BaseDBService<AlarmMode>.Instance;
            if (ctx == null) return false;
            return await ctx.UpdateStateBatchAsync(list, AlarmState.Cleared, now);
        }
        
        /// <summary>
        /// 从实时队列中移除报警
        /// </summary>
        /// <param name="alarmId">报警ID</param>
        /// <returns>是否成功</returns>
        public bool RemoveRealtimeOnly(Guid alarmId)
        {
            return _active.TryRemove(alarmId, out _);
        }
        
        /// <summary>
        /// 查询报警异步
        /// </summary>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>报警列表</returns>
        public List<AlarmMode> QueryAlarms(DateTime startTime, DateTime endTime)
        {
            var ctx = BaseDBService<AlarmMode>.Instance;
            if (ctx == null) return new List<AlarmMode>();
            return ctx.QueryAlarms(startTime, endTime) ?? new List<AlarmMode>();
        }

        /// <summary>
        /// 查询报警异步
        /// </summary>
        /// <param name="startTime">开始时间</param>
        /// <param name="endTime">结束时间</param>
        /// <returns>报警列表</returns>     
        public async Task<List<AlarmMode>> QueryAlarmsAsync(DateTime startTime, DateTime endTime)
        {
            var ctx = BaseDBService<AlarmMode>.Instance;
            if (ctx == null) return new List<AlarmMode>();
            return await ctx.QueryAlarmsAsync(startTime, endTime);
        }
        
        /// <summary>
        /// 获取报警信息
        /// </summary>
        /// <param name="alarmId">报警ID</param>
        /// <returns>报警信息</returns>
        public AlarmMode GetAlarmInfo(Guid alarmId)
        {
            if (_active.TryGetValue(alarmId, out var alarm)) return alarm;
            return null;
        }
        
        /// <summary>
        /// 订阅报警事件
        /// </summary>
        /// <param name="handler">报警事件处理函数</param>
        /// <param name="options">报警订阅选项</param>
        /// <returns>订阅令牌</returns>
        public Guid Subscribe(Action<AlarmEventArgs> handler, AlarmSubscription options)
        {
            //生成唯一订阅令牌
            var token = Guid.NewGuid();
            //将订阅记录添加到订阅字典
            _subs.TryAdd(token, (handler, options));
            //返回订阅令牌
            return token;
        }
        
        /// <summary>
        /// 取消订阅报警事件
        /// </summary>
        /// <param name="token">订阅令牌</param>
        /// <returns>是否成功</returns>
        public bool Unsubscribe(Guid token)
        {
            //从订阅字典中移除订阅记录
            return _subs.TryRemove(token, out _);
        }

        /// <summary>
        /// 取消所有订阅报警事件
        /// </summary>
        /// <returns>取消订阅的数量</returns>
        public int UnsubscribeAll()
        {
            var keys = _subs.Keys.ToArray();
            var count = 0;
            foreach (var k in keys)
            {
                if (_subs.TryRemove(k, out _)) count++;
            }
            return count;
        }

        /// <summary>
        /// 判断是否为重复报警
        /// </summary>
        /// <param name="alarm">报警信息</param>
        /// <returns>是否重复</returns>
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
        /// 通过报警编码创建 AlarmMode（只需传入一个枚举值）
        /// </summary>
        public  AlarmMode? CreateAlarm(AlarmCode code)
        {
            var alarmInfo = GlobalAlarmInfo.GetConfig(code);
            if (alarmInfo != null)
            {
                return new AlarmMode
                {
                    AlarmId = Guid.NewGuid(),
                    AlarmCode = (int)alarmInfo.Code,
                    AlarmType = alarmInfo.Type,
                    AlarmSource = alarmInfo.Source,
                    AlarmLevel = alarmInfo.Level,
                    AlarmState = AlarmState.Set,
                    Message = $"未配置的报警：{code}",
                    OccurTime = DateTime.Now
                };
            }
            return null;
        }


        /// <summary>
        /// 分发报警事件给所有订阅者
        /// </summary>
        /// <param name="args">报警事件参数</param>
        /// <param name="isCleared">是否清除报警事件</param>
        private void Dispatch(AlarmEventArgs args, bool isCleared)
        {
            //取出全部订阅
            var snapshot = _subs.ToArray();

            //遍历每个订阅记录（键为订阅令牌 Guid ，值为(handler, opt) ）
            foreach (var kv in snapshot)
            {
                //取出订阅者的处理委托 Action<AlarmEventArgs>
                var handler = kv.Value.handler;
                //取出订阅选项 AlarmSubscription ，包含过滤与线程上下文设定
                var opt = kv.Value.opt;
                //如果没有订阅选项，直接在线程池线程调用处理函数
                if (opt == null)
                {
                    Task.Run(() => SafeInvoke(handler, args));
                    continue;
                }

                //事件类型与订阅类型不匹配时跳过
                if (isCleared != opt.IncludeCleared)
                {
                    continue;
                }

                // HasValue： 判断 Nullable<T> 是否有值  等价于“是否不为 null
                //按报警级别过滤：如果订阅者设定了最小级别 MinLevel ，当前报警级别低于该阈值则跳过
                if (opt.MinLevel.HasValue && args.Level < opt.MinLevel.Value) continue;

                //按报警来源过滤：如果订阅者设定了来源 Source ，当前报警来源不匹配则跳过
                if (opt.Source.HasValue && args.Source != opt.Source.Value) continue;

                //按自定义筛选逻辑过滤：如果订阅者设定了自定义筛选逻辑 Predicate ，且当前报警不满足该谓词则跳过
                if (opt.Predicate != null && !opt.Predicate(args.Alarm)) continue;

                if (opt.IsShowAlarmUI)
                {
                    Utils.InvokeOnUIThread(() =>
                    {
                        var service = NavService.Services?.GetRequiredService<IDialogService>();
                        if (service != null)
                        {
                            service.ShowDialog(args.Source.ToString(), args.Alarm.Message);
                        }
                    });
                }

                //回到指定的 Dispatcher UI 线程
                if (opt.Dispatcher != null)
                {
                    opt.Dispatcher.InvokeAsync(() => SafeInvoke(handler, args));
                }
                // 回到主 UI 线程
                else if (opt.DispatchOnUI)
                {
                    Utils.InvokeOnUIThread(() => SafeInvoke(handler, args));
                }
                // 使用初始化时 订阅者显示指定的 SynchronizationContext 线程上下文
                else if (opt.SyncContext != null)
                {
                    opt.SyncContext.Post(_ => SafeInvoke(handler, args), null);
                }

                // 使用初始化时 订阅者显示指定的 TaskScheduler 任务调度器
                else if (opt.Scheduler != null)
                {
                    Task.Factory.StartNew(() => SafeInvoke(handler, args), CancellationToken.None, TaskCreationOptions.DenyChildAttach, opt.Scheduler);
                }
                else
                {
                    //在线程池线程调用处理函数
                    Task.Run(() => SafeInvoke(handler, args));
                }
            }
        }

        /// <summary>
        /// 安全调用报警事件处理函数
        /// </summary>
        /// <param name="handler">报警事件处理函数</param>
        /// <param name="args">报警事件参数</param>
        private void SafeInvoke(Action<AlarmEventArgs> handler, AlarmEventArgs args)
        {
            try
            {
                handler?.Invoke(args);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error(ex.ToString());
            }
        }
    }
}