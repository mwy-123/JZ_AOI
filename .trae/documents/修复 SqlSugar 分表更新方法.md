## 目标
- 修复 `AlarmDBService.cs` 中所有使用 `SplitTable()` 的更新方法，改为对象/列表更新模式，消除 SqlSugar 的分表更新限制异常，确保更新稳定成功。

## 涉及文件与范围
- `d:/九纵/App/New_AOI/JZNB.AOI.Service/DbService/AlarmDBService.cs`（第 258–388 行）

## 修改内容
- `UpdateAlarmAsync(AlarmMode alarm)`：保留当前实现（对象更新），确认传入实体具备分表路由字段（如 `OccurTime`）。位置：`AlarmDBService.cs:258-266`
- `UpdateState(Guid id, AlarmState state, DateTime? clearTime)`：
  - 先查询实体：`Queryable<AlarmMode>().SplitTable().Where(it => it.AlarmId == id).First()`
  - 修改内存中的 `AlarmState` 和 `ClearTime`
  - 用 `Updateable(entity).SplitTable().ExecuteCommand()` 更新。位置：`AlarmDBService.cs:281-303`
- `UpdateStateAsync(Guid id, AlarmState state, DateTime? clearTime)`：
  - 先查询实体（复用 `GetAlarm(id)` 或 `Queryable...FirstAsync()`）
  - 修改字段后以对象更新：`Updateable(entity).SplitTable().ExecuteCommandAsync()`。位置：`AlarmDBService.cs:312-330`
- `UpdateStateBatchAsync(List<Guid> ids, AlarmState state, DateTime? clearTime)`：
  - 查询这些 ID 的实体列表：`Queryable<AlarmMode>().SplitTable().Where(it => ids.Contains(it.AlarmId)).ToListAsync()`
  - 批量修改每个实体的字段
  - 用列表更新：`Updateable(list).SplitTable().ExecuteCommandAsync()`。位置：`AlarmDBService.cs:339-357`
- `UpdateStateBatchAsync(List<AlarmMode> alarms, AlarmState state, DateTime? clearTime)`：
  - 在传入的 `alarms` 列表上直接修改字段
  - 列表更新：`Updateable(alarms).SplitTable().ExecuteCommandAsync()`。位置：`AlarmDBService.cs:367-387`

## 日志与返回值
- 记录影响行数 `cmd` 与输入条数（单条/批量）。
- 返回值统一以 `cmd > 0` 判定成功；当列表为空时直接返回 `true`（保持现有语义）。

## 注意事项
- 分表更新通过对象/列表让 SqlSugar 能依据实体中的分表键（通常是 `OccurTime`）自动路由到正确分表。
- 若查询不到实体：
  - 单条更新返回 `false`
  - 批量更新若未查到任何记录，返回 `true`（表示无事可做，保持一致性）
- 如分表不是按时间，请告知分表规则，必要时改用 `.SplitTable(start, end)` 或 `.SplitTable(+1)` 指定范围。

## 验证方案
- 编译并运行，执行 `AlarmManager.Instance.ClearAsync(alarmMode)`（调用到 `UpdateStateAsync`），确认不再抛出 `SplitTable()` 相关异常，日志显示影响行数>0。
- 在 UI 中执行清除选中与清除全部，分别覆盖单条与批量路径，确认数据库状态正确，实时列表通过事件联动移除。