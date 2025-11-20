## 设计目标
- 去重复样板代码，统一判空与调用模式，接口简洁一致。
- 保持异步语义，支持批量与单条更新/写入，便于后续扩展（如取消令牌）。

## 核心写法改进
- 在 `AlarmService` 增加一个通用的 DB 调用助手方法：
  - `private Task<bool> CallDb(Func<AlarmDBService<AlarmMode>, Task<bool>> op)`：
    - 获取 `AlarmDBService<AlarmMode>.Instance` → 判空 → 执行传入操作。
    - 这样每个业务方法只表达自身语义，不重复判空/返回逻辑。
- 可选：再提供一个泛型版本用于查询返回实体：
  - `private Task<T?> CallDb<T>(Func<AlarmDBService<AlarmMode>, Task<T?>> op) where T : class`

## 方法示例（精简后）
- 写入：
  - `public Task<bool> PersistAsync(AlarmMode alarm) => CallDb(ctx => ctx.WriteSingleAsync(alarm));`
  - `public Task<bool> PersistBatchAsync(List<AlarmMode> alarms) => CallDb(ctx => ctx.WriteBatchAsync(alarms));`
- 清除/更新：
  - `public Task<bool> ClearByIdAsync(Guid id) => CallDb(ctx => ctx.UpdateStateAsync(id, AlarmState.Cleared, DateTime.Now));`
  - `public Task<bool> ClearBatchByIdsAsync(IEnumerable<Guid> ids) => CallDb(ctx => ctx.UpdateStateBatchAsync(ids.ToList(), AlarmState.Cleared, DateTime.Now));`
  - `public Task<bool> ClearBatchByModelsAsync(IEnumerable<AlarmMode> alarms) => CallDb(ctx => ctx.UpdateStateBatchAsync(alarms.ToList(), AlarmState.Cleared, DateTime.Now));`
- 查询：
  - `public Task<AlarmMode?> GetAlarmAsync(Guid id) => CallDb(ctx => ctx.GetAlarm(id));`
  - `public Task<List<AlarmMode>> QueryLogsAsync(DateTime start, DateTime end) => CallDb(ctx => ctx.QueryLogsAsync(start, end));`
  - 同步查询可直接透传：`public List<AlarmMode> QueryLogs(DateTime start, DateTime end) => AlarmDBService<AlarmMode>.Instance?.QueryLogs(start, end) ?? new List<AlarmMode>();`

## 优点
- 统一判空与返回，减少重复代码与潜在疏漏。
- 方法体一行表达业务语义，可读性与可维护性提升。
- 易于扩展：
  - 需要取消支持时将 `CancellationToken` 注入助手方法。
  - 需要统计耗时或集中日志时在助手方法里统一处理。

## 命名与枚举
- 保持你当前枚举命名（`AlarmState.Cleared` 或 `AlarmState.Clear`）一致性；若项目中实际为 `Clear`，上面示例替换为该值。

— 若确认，我将基于此方案在 `AlarmService` 中添加这些方法，并用助手方法重构现有数据库调用，保证风格统一与可维护性。