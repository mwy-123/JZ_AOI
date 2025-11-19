## 目标
- 在 `JZNB.AOI.Service/DbService/AlarmDBService.cs` 中提供完整的增删改查接口，同步与异步成对。
- 为所有方法接入 `LogService` 日志与错误处理；为类、字段、方法添加完整 XML 注释。

## 具体改动
- 引入日志：在文件顶部添加 `using JZNB.AOI.Logging;`。
- Create：
  - 新增 `WriteSingleSync(AlarmMode alarm)` 与 `WriteSingleAsync(AlarmMode alarm)`（真正异步 `ExecuteCommandAsync`）。
  - 新增 `WriteBatchSync(List<AlarmMode> list)` 与 `WriteBatchAsync(List<AlarmMode> list)`（大批量走 `Storageable.SplitInsert`，小批量走 `Insertable.SplitTable`），成功/失败均记录日志。
- Read：
  - 保留并增强 `QueryLogs`/`QueryLogsAsync`：加入日志与 try/catch；返回空集合时记录原因。
  - 新增 `GetAlarmSync(Guid id)` 与 `GetAlarmAsync(Guid id)`：支持按 `AlarmId` 查询，找不到返回 `null`，记录日志。
  - 可选扩展：`Query/QueryAsync`（按类型/来源/级别/状态过滤）与 `QueryPage/QueryPageAsync`（分页）；若用户需要我将一并添加。
- Update：
  - 新增 `UpdateAlarmSync(AlarmMode alarm)` 与 `UpdateAlarmAsync(AlarmMode alarm)`：整行更新。
  - 新增状态更新：`UpdateStateSync(Guid id, AlarmState state, DateTime? clearTime)` 与异步版本；批量版本 `UpdateStateBatchSync/Async(List<Guid> ids, ...)`。
- Delete（按需启用）：
  - 新增 `DeleteAlarmSync(Guid id)` 与 `DeleteAlarmAsync(Guid id)`；批量版本 `DeleteAlarmBatchSync/Async(List<Guid> ids)`；均记录日志。
- 注释：为上述所有方法补充 `summary/param/returns`，说明分表行为、性能路径与使用场景。

## 协作关系
- `AlarmService` 暂不修改；完成 `AlarmDBService` 后即可在后续接入 `WriteSingleAsync/WriteBatchAsync` 与 `UpdateStateAsync`。

## 验证
- 本地调用：单条/批量新增；时间区间查询；按 ID 查询；整行更新与状态更新；删除（如启用），检查日志输出与返回值。