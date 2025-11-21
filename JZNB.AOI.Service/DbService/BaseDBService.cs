using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;

namespace PHAI.SEMI.AOI.DAL
{
    /// <summary>
    /// 访问Base数据库服务
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class BaseDBService<T> : Repo<T> where T : class, new()
    {
        private static object _locker = new object();
        private static BaseDBService<T>? instance;
        public static BaseDBService<T>? Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (_locker)
                    {
                        if (instance == null)
                        {
                            instance = new BaseDBService<T>(new ConnectionConfig()
                            {
                                ConnectionString = Commons.BaseDBConnStr,
                                IsAutoCloseConnection = true,
                                DbType = DbType.SqlServer
                            });
                        }
                    }
                }
                return instance;
            }
        }
        private BaseDBService(ConnectionConfig cfg) : base(cfg)
        {

        }

        /// <summary>
        /// 同步查询报警
        /// </summary>
        /// <param name="start">开始时间</param>
        /// <param name="end">结束时间</param>
        /// <returns></returns>
        public List<AlarmMode> QueryAlarms(DateTime start, DateTime end)
        {
            try
            {
                if (start > end)
                {
                    LogService.Instance.Error($"QueryLogs invalid range: start={start}, end={end}");
                    return new List<AlarmMode>();
                }
                var list = this.Context.Queryable<AlarmMode>()
                    .SplitTable(start, end)
                    .Where(li => li.OccurTime >= start && li.OccurTime <= end)
                    .OrderBy(li => li.OccurTime)
                    .ToList();
                LogService.Instance.Info($"QueryLogs range: {start}~{end}, count={list.Count}");
                return list;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"QueryLogs failed: {ex}");
                return new List<AlarmMode>();
            }
        }

        /// <summary>
        /// 异步查询报警
        /// </summary>
        /// <param name="start">开始时间</param>
        /// <param name="end">结束时间</param>
        /// <returns></returns>
        public async Task<List<AlarmMode>> QueryAlarmsAsync(DateTime start, DateTime end)
        {
            try
            {
                if (start > end)
                {
                    LogService.Instance.Error($"QueryLogsAsync invalid range: start={start}, end={end}");
                    return new List<AlarmMode>();
                }
                var list = await this.Context.Queryable<AlarmMode>()
                    .SplitTable(start, end)
                    .Where(li => li.OccurTime >= start && li.OccurTime <= end)
                    .OrderBy(li => li.OccurTime)
                    .ToListAsync();
                LogService.Instance.Info($"QueryLogsAsync range: {start}~{end}, count={list.Count}");
                return list;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"QueryLogsAsync failed: {ex}");
                return new List<AlarmMode>();
            }
        }

        /// <summary>
        /// 批量写入数据库
        /// </summary>
        /// <param name="list"></param>
        /// <returns></returns>
        public Task WriteBatch(List<AlarmMode> list)
        {
            try
            {
                if (list.Count == 0) return Task.CompletedTask;
                var ctx = this!.Context;
                if (list.Count >= 1000)
                {
                    var storage = ctx.Storageable(list).SplitInsert(it => !it.Any()).ToStorage();
                    storage.AsInsertable.ExecuteCommand();
                }
                else
                {
                    ctx.Insertable(list).SplitTable().ExecuteCommand();
                }
                LogService.Instance.Info($"WriteBatch sync count={list.Count}");
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"WriteBatch sync failed count={list.Count}, error={ex}");
                return Task.CompletedTask;
            }
        }

        /// <summary>
        /// 单条写入数据库
        /// </summary>
        /// <param name="alarm"></param>
        /// <returns></returns>
        public Task WriteSingle(AlarmMode alarm)
        {
            try
            {
                var ctx = this!.Context;
                ctx.Insertable(alarm).SplitTable().ExecuteCommand();
                LogService.Instance.Info($"WriteSingle sync AlarmId={alarm.AlarmId}");
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"WriteSingle sync failed AlarmId={alarm.AlarmId}, error={ex}");
                return Task.CompletedTask;
            }
        }

        /// <summary>
        /// 更新报警记录
        /// </summary>
        /// <param name="alarm"></param>
        /// <returns></returns>
        public Task UpdateAlarm(AlarmMode alarm)
        {
            try
            {
                var ctx = this!.Context;
                ctx.Updateable(alarm).SplitTable().ExecuteCommand();
                LogService.Instance.Info($"UpdateAlarm sync AlarmId={alarm.AlarmId}");
                return Task.CompletedTask;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"UpdateAlarm sync failed AlarmId={alarm.AlarmId}, error={ex}");
                return Task.CompletedTask;
            }
        }

        public async Task<AlarmMode?> GetAlarm(Guid id)
        {
            try
            {
                var ctx = this!.Context;
                var alarm = await ctx.Queryable<AlarmMode>()
                    .SplitTable()
                    .Where(it => it.AlarmId == id)
                    .FirstAsync();
                LogService.Instance.Info($"GetAlarm async id={id}, found={(alarm != null)}");
                return alarm;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"GetAlarm async failed id={id}, error={ex}");
                return null;
            }
        }

        /// <summary>
        /// 单条写入（异步）。
        /// </summary>
        /// <param name="alarm">报警实体</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> WriteSingleAsync(AlarmMode alarm)
        {
            try
            {
                var ctx = this!.Context;
                var cmd = await ctx.Insertable(alarm).SplitTable().ExecuteCommandAsync();
                LogService.Instance.Info($"WriteSingle async AlarmId={alarm.AlarmId}, cmd={cmd}");
                return cmd > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"WriteSingle async failed AlarmId={alarm.AlarmId}, error={ex}");
                return false;
            }
        }

        /// <summary>
        /// 批量写入（异步）。
        /// </summary>
        /// <param name="list">报警列表</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> WriteBatchAsync(List<AlarmMode> list)
        {
            if (list == null || list.Count == 0) return true;
            try
            {
                var ctx = this!.Context;
                if (list.Count >= 1000)
                {
                    var storage = ctx.Storageable(list).SplitInsert(it => !it.Any()).ToStorage();
                    var cmd = await storage.AsInsertable.ExecuteCommandAsync();
                    LogService.Instance.Info($"WriteBatch async storage count={list.Count}, cmd={cmd}");
                    return cmd > 0;
                }
                else
                {
                    var cmd = await ctx.Insertable(list).SplitTable().ExecuteCommandAsync();
                    LogService.Instance.Info($"WriteBatch async insert count={list.Count}, cmd={cmd}");
                    return cmd > 0;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"WriteBatch async failed count={list?.Count ?? 0}, error={ex}");
                return false;
            }
        }

        /// <summary>
        /// 更新报警整行（异步）。
        /// </summary>
        /// <param name="alarm">报警实体</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> UpdateAlarmAsync(AlarmMode alarm)
        {
            try
            {
                var ctx = this!.Context;
                var cmd = await ctx.Updateable(alarm).SplitTable().ExecuteCommandAsync();
                LogService.Instance.Info($"UpdateAlarm async AlarmId={alarm.AlarmId}, cmd={cmd}");
                return cmd > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"UpdateAlarm async failed AlarmId={alarm.AlarmId}, error={ex}");
                return false;
            }
        }

        /// <summary>
        /// 更新报警状态（同步）。
        /// </summary>
        /// <param name="id">报警ID</param>
        /// <param name="state">目标状态</param>
        /// <param name="clearTime">清除时间（可选）</param>
        /// <returns>成功返回 true</returns>
        public bool UpdateState(Guid id, AlarmState state, DateTime? clearTime)
        {
            try
            {
                var ctx = this!.Context;
                var alarm = ctx.Queryable<AlarmMode>()
                    .SplitTable()
                    .Where(it => it.AlarmId == id)
                    .First();
                if (alarm == null) return false;
                alarm.AlarmState = state;
                if (clearTime != null) alarm.ClearTime = clearTime.Value;
                var cmd = ctx.Updateable(alarm).SplitTable().ExecuteCommand();
                LogService.Instance.Info($"UpdateState sync id={id}, state={state}, cmd={cmd}");
                return cmd > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"UpdateState sync failed id={id}, error={ex}");
                return false;
            }
        }

        /// <summary>
        /// 更新报警状态（异步）。
        /// </summary>
        /// <param name="id">报警ID</param>
        /// <param name="state">目标状态</param>
        /// <param name="clearTime">清除时间（可选）</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> UpdateStateAsync(Guid id, AlarmState state, DateTime? clearTime)
        {
            try
            {
                var ctx = this!.Context;
                var alarm = await GetAlarm(id);
                if (alarm == null) return false;
                alarm.AlarmState = state;
                if (clearTime != null) alarm.ClearTime = clearTime.Value;
                var cmd = await ctx.Updateable(alarm).SplitTable().ExecuteCommandAsync();
                LogService.Instance.Info($"UpdateState async id={id}, state={state}, cmd={cmd}");
                return cmd > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"UpdateState async failed id={id}, error={ex}");
                return false;
            }
        }

        public async Task<bool> UpdateStateAsync(AlarmMode alarmMode, AlarmState state, DateTime? clearTime)
        {
            try
            {
                var ctx = this!.Context;
                if (alarmMode == null) return false;
                alarmMode.AlarmState = state;
                if (clearTime != null) alarmMode.ClearTime = clearTime.Value;
                var cmd = await ctx.Updateable(alarmMode).SplitTable().ExecuteCommandAsync();
                LogService.Instance.Info($"UpdateState async id={alarmMode.AlarmId}, state={state}, cmd={cmd}");
                return cmd > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"UpdateState async failed id={alarmMode.AlarmId}, error={ex}");
                return false;
            }
        }

        /// <summary>
        /// 批量更新报警状态（异步）。
        /// </summary>
        /// <param name="ids">报警ID集合</param>
        /// <param name="state">目标状态</param>
        /// <param name="clearTime">清除时间（可选）</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> UpdateStateBatchAsync(List<Guid> ids, AlarmState state, DateTime? clearTime)
        {
            if (ids == null || ids.Count == 0) return true;
            try
            {
                var ctx = this!.Context;
                var alarms = await ctx.Queryable<AlarmMode>()
                    .SplitTable()
                    .Where(it => ids.Contains(it.AlarmId))
                    .ToListAsync();
                if (alarms == null || alarms.Count == 0) return true;
                foreach (var a in alarms)
                {
                    a.AlarmState = state;
                    if (clearTime != null) a.ClearTime = clearTime.Value;
                }
                var cmd = await ctx.Updateable(alarms).SplitTable().ExecuteCommandAsync();
                LogService.Instance.Info($"UpdateStateBatch async count={ids.Count}, state={state}, cmd={cmd}");
                return cmd > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"UpdateStateBatch async failed count={ids?.Count ?? 0}, error={ex}");
                return false;
            }
        }

        /// <summary>
        /// 批量更新报警状态（按模型列表，异步）。
        /// </summary>
        /// <param name="alarms">报警实体列表（仅使用 AlarmId）</param>
        /// <param name="state">目标状态</param>
        /// <param name="clearTime">清除时间（可选，null 保留原值）</param>
        /// <returns>成功返回 true</returns>
        public async Task<bool> UpdateStateBatchAsync(List<AlarmMode> alarms, AlarmState state, DateTime? clearTime)
        {
            if (alarms == null || alarms.Count == 0) return true;
            try
            {
                foreach (var a in alarms)
                {
                    a.AlarmState = state;
                    if (clearTime != null) a.ClearTime = clearTime.Value;
                }
                var ctx = this!.Context;
                var cmd = await ctx.Updateable(alarms).SplitTable().ExecuteCommandAsync();
                LogService.Instance.Info($"UpdateStateBatch async from models count={alarms.Count}, state={state}, cmd={cmd}");
                return cmd > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"UpdateStateBatch async from models failed count={alarms?.Count ?? 0}, error={ex}");
                return false;
            }
        }


    }
}
