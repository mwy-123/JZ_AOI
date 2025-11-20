## 目标
- 仅管理实时报警的生命周期与通知；历史数据通过数据库查询获得。
- 使用 SqlSugar Core 实现高吞吐入库：批量/定时刷新缓冲，避免逐条写入的性能瓶颈。
- 提供丰富的业务能力与标准化回调：新增报警、清除指定报警、弹窗策略、去重、权限控制、扩展挂钩。

## UI 调度
- 统一使用 `Utils.InvokeOnUIThread(Action)`（`JZNB.AOI.Common/Utils.cs`）在 UI 线程更新 `ObservableCollection` 或触发 UI 弹窗。
- 所有业务事件在触发前都通过该方法派发，避免跨线程更新集合导致异常。

## 高吞吐入库缓冲
- 新增 `AlarmWriteBuffer`（内部组件）：
  - 结构：`ConcurrentQueue<AlarmMode>` + 背景工作者（`Task` + `System.Timers.Timer`）。
  - 刷新条件（满足任意一条立即刷库）：
    - 缓冲条数达到阈值（如 `BatchSize=200`）。
    - 距上次刷库时间超过阈值（如 `FlushInterval=1s`）。
    - 队列压力超过上限（如 `MaxQueue=5000`，触发降级策略/告警）。
  - 刷库策略：
    - 优先使用 SqlSugar 的 `Fastest<T>().BulkCopy(list)` 或 `Insertable(list).ExecuteCommand()` 批量插入。
    - 出错重试（指数退避，最大重试次数可配）。
  - 关闭/Dispose：强制刷新余量，保证不丢数据。

## 数据访问（SqlSugar Core）
- `AlarmRepository`：
  - `Task<bool> AddBatchAsync(List<AlarmMode> items)`：批量插入分表（根据 `OccurTime` 路由）。
  - `Task<bool> UpdateClearAsync(Guid alarmId, DateTime clearTime)`：更新状态为 `Clear` 与清除时间；不删除记录。
  - 可选：`Task<bool> UpdateClearBatchAsync(List<Guid> alarmIds, DateTime clearTime)`：批量更新。

## 业务核心（AlarmService）
- 内部数据：
  - `ConcurrentDictionary<Guid, AlarmMode> ActiveAlarms`：实时队列（未清除）。
  - `AlarmWriteBuffer WriteBuffer`：用于高吞吐入库（新增时进入缓冲）。
- 委托/事件：
  - `event Action<AlarmMode> AlarmAdded`：入实时队列后触发。
  - `event Action<Guid> AlarmCleared`：清除指定报警后触发（传 `AlarmId`）。
  - `event Action<AlarmMode> PopupRequested`：满足弹窗策略时触发（供 VM 打开报警窗口）。
- 弹窗策略（可配置）：
  - 默认基于 `AlarmLevel` 阈值（如 ≥ `EquipmentSafety`）或 `IsShowAlarmUI` 为真时弹窗。
  - 支持注入委托 `Func<AlarmMode, bool> ShouldPopup` 用于动态策略。
- 去重与合并：
  - 短窗口（如 2s）内对于相同 `ALID + AlarmType + AlarmSource` 的重复 `Set` 进行去重或累加计数（可选字段），避免弹窗风暴。
- 权限与手动清除：
  - 遵循 `EnableManualClear`；禁止清除则返回失败并记录日志。
- 方法：
  - `Task<bool> RaiseAsync(AlarmMode alarm)`：
    - 填充默认值：`AlarmId`、`OccurTime=Now`、`AlarmState=Set`。
    - 去重判断；加入 `ActiveAlarms`；触发 `AlarmAdded`；如果命中策略，触发 `PopupRequested`。
    - 进入 `WriteBuffer` 等待批量入库（高吞吐）。
  - `Task<bool> RaiseAsync(AlarmType t, AlarmSource s, AlarmLevel l, ...)`：参数化重载。
  - `Task<bool> ClearAsync(Guid alarmId)`：
    - 从 `ActiveAlarms` 取出并移除；设置 `ClearTime=Now`、`AlarmState=Clear`；触发 `AlarmCleared`。
    - 更新数据库状态：`AlarmRepository.UpdateClearAsync`（不删除记录）。
  - `Task<bool> ClearAsync(IEnumerable<Guid> ids)`：批量清除（有限并行 + 批量更新）。
  - `Task<bool> RemoveRealtimeOnlyAsync(Guid alarmId)`：仅移除实时队列，不改数据库（特殊场景）。

## AlarmManager 适配
- 保持单例，内部持有 `AlarmService`：
  - `Alarm(AlarmMode mode)` → `await service.RaiseAsync(mode)`。
  - `Alarm(AlarmType t, AlarmSource s, AlarmLevel l, AlarmState st)` → `await service.RaiseAsync(...)`。
  - `ClearAlarm(Guid id)` / 批量清除 → 委托到 `service.ClearAsync(...)`。
  - 如需仅移除实时队列的入口，提供 `RemoveRealtimeOnly(Guid id)`。

## 与 AlarmViewModel 的协作
- VM 订阅三个事件：`AlarmAdded`、`AlarmCleared`、`PopupRequested`。
  - 在回调中使用 `Utils.InvokeOnUIThread(...)` 安全更新 `RealTimeAlarms`（`ViewModels/AlarmViewModel.cs:242`）。
  - 弹窗由 VM 调用统一的报警窗口（根据设计弹出）。
- 历史数据：VM 通过独立的查询命令从数据库加载到 `HistoricalAlarms`，与实时解耦。

## 配置项（可注入/可热更新）
- `BatchSize`、`FlushInterval`、`MaxQueue`、重试次数与退避策略。
- 弹窗阈值（`AlarmLevel`）、去重窗口时长、是否允许手动清除。
- 通过构造注入或配置中心读取，允许运行时调整以适配不同产线节拍。

## 日志与监控
- 记录：入库失败、缓冲溢出、异常清除、弹窗触发。
- 统计：当前实时队列大小、最近入库耗时与批次大小；用于保障高吞吐稳定性。

## 验证与演示
- 压测：每秒 500 条 `RaiseAsync`，验证缓冲批量入库性能与 UI 可用性。
- 功能演示：新增→弹窗→清除→实时移除；历史查询可见已清除记录（状态为 `Clear`）。

— 若确认本方案，我将实现 `AlarmWriteBuffer`、`AlarmRepository` 与 `AlarmService`，对接 `AlarmManager` 与 `AlarmViewModel` 的事件订阅，并提供高吞吐可配置的入库路径与弹窗策略。