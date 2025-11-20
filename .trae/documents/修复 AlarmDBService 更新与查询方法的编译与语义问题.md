## 目标
- 在 `JZNB.AOI.Service/DbService/AlarmDBService.cs` 中新增方法：`Task<bool> UpdateStateBatchAsync(List<AlarmMode> alarms, AlarmState state, DateTime? clearTime)`。
- 功能：根据传入的 `AlarmMode` 列表提取 `AlarmId`，统一将这些记录的 `AlarmState` 与 `ClearTime` 更新为指定值。
- 保持现有风格：使用 `SplitTable()`、日志与错误处理、XML 注释。

## 实现要点
- 空列表快速返回 `true`。
- 提取 `ids = alarms.Select(a => a.AlarmId).ToList()`。
- 使用 `Updateable<AlarmMode>().SetColumns(new AlarmMode { AlarmState = state, ClearTime = clearTime ?? it.ClearTime }).Where(ids.Contains(it.AlarmId)).SplitTable().ExecuteCommandAsync()`。
- 日志：成功记录更新数量与影响行数；失败记录异常。

— 确认后立即补充该方法。