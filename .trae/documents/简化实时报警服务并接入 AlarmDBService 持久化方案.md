## 目标
- 仅保留并强化 `AlarmService`：负责实时报警的新增/入队、去重防抖、清除、事件通知与日志记录。
- 数据库写入统一通过现有 `AlarmDBService`/`DbAlarmSink` 接口完成；移除 `AlarmWriteBuffer.cs` 与 `AlarmRepository.cs`。
- 清除报警同步更新内存状态与数据库状态（设为 Clear），历史由查询获得。

## 业务功能细化
- 报警新增与入队：
  - 赋默认值（`AlarmId/OccurTime/AlarmState(Set)`）
  - 去重/防抖：基于 `Message + SourceInfo` 的组合键，在最小上报间隔（默认 20s，可配置）内丢弃重复报警
  - 事件：触发 `AlarmAdded` 与符合策略时触发 `PopupRequested`
  - 持久化：调用 `DbAlarmSink.WriteBatch(new List<AlarmMode>{alarm})` 写入数据库
  - 日志：`LogService` 记录“新增报警”或“丢弃重复报警”
- 报警清除（手动/自动）：
  - 内存：从 `_active` 移除，设置 `ClearTime=Now`、`AlarmState=Clear`
  - 事件：触发 `AlarmCleared`
  - 数据库：使用 `AlarmDBService<AlarmMode>.Instance.Context.Updateable<AlarmMode>()` 更新清除状态与时间（按 `AlarmId` 定位）
  - 日志：`LogService` 记录“清除报警”
- 弹窗与联动：
  - 保留并可配置 `ShouldPopup` 策略（默认：`AlarmLevel >= EquipmentSafety` 或 `IsShowAlarmUI`）
  - 事件接口可用于停机、声光报警等外部订阅

## AlarmService 改造要点
- 删除对 `IAlarmRepository`、`AlarmWriteBuffer` 的依赖与相关字段
- 新增/注入：`DbAlarmSink`（命名空间 `JZNB.AOI.Service.DbService.Batch`）与 `LogService`
- 新增去重存储：`ConcurrentDictionary<string, DateTime> _lastRaiseTimes`，Key=`$"{Message}|{SourceInfo}"`
- 公开可配置：`TimeSpan DedupeWindow`（默认 20s）与 `Func<AlarmMode,bool> ShouldPopup`

## 代码改动概览
- `AlarmService`：
  - 构造函数注入 `DbAlarmSink`，默认 20s 防抖
  - `RaiseAsync` 集成防抖 + 事件 + 调用 `sink.WriteBatch`
  - `ClearAsync(Guid)`/`ClearAsync(IEnumerable<Guid>)` 移除实时并用 `AlarmDBService.Context.Updateable<AlarmMode>()` 更新数据库状态
  - 记录日志：新增/丢弃/清除
- 删除文件：`JZNB.AOI.Alarm/Service/AlarmWriteBuffer.cs` 与 `JZNB.AOI.Alarm/Service/AlarmRepository.cs`
- `AlarmManager`/`AlarmViewModel` 无需改接口，仅保持对 `AlarmService` 的使用与事件订阅

## 验证
- 单条新增：重复 10s 内再次上报同 `Message+SourceInfo` → 记录丢弃日志且不入队、不写库
- 清除：从 UI 或自动调用 → 实时集合移除、事件通知、数据库状态更新、记录清除日志
- 弹窗策略验证：满足条件触发 `PopupRequested`，VM 弹出报警窗口

— 若确认该方案，我将据此移除冗余文件并更新 `AlarmService`，接入 `DbAlarmSink` 写库与 `LogService` 日志，完成防抖与清除更新。