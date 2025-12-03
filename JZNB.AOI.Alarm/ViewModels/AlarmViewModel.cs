using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Alarm;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Alarm;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.EFEM;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;

namespace JZNB.AOI.Alarm.ViewModels
{
    /// <summary>
    /// 报警界面 ViewModel：负责 UI 状态与交互，维护实时与历史报警集合、筛选与分页，并订阅业务事件更新界面。
    /// </summary>
    public partial class AlarmViewModel : ViewModelBase
    {
        IAlarmService alarmService;

        /// <summary>
        /// 当前筛选类型对应的选项集合（级别/来源/类型）。
        /// </summary>
        /// <summary>
        public object CurrentAlarmOptions
        {
            get
            {
                switch (SelectAlarmFilterType)
                {
                    case alarmFilterType.AlarmLevel:
                        return AlarmLevels;
                    case alarmFilterType.AlarmSource:
                        return AlarmSources;
                    case alarmFilterType.AlarmType:
                        return AlarmTypes;
                    default:
                        return AlarmTypes;
                }
            }
        }
        #region 报警具体类型
        /// <summary>
        /// 报警级别选项集合，用于筛选。
        /// </summary>
        public ObservableCollection<AlarmLevel> AlarmLevels { get; } = new ObservableCollection<AlarmLevel>()
        {
            AlarmLevel.All,
            AlarmLevel.NotUsed,

            AlarmLevel.PersonalSafety,

            AlarmLevel.EquipmentSafety,

            AlarmLevel.ParameterControlWarning,

            AlarmLevel.ParamterControlError,

            AlarmLevel.IrrecoverableError,

            AlarmLevel.EquipmentStatusWarning,

            AlarmLevel.AttentionFlags,

            AlarmLevel.DataIntegories,
        };
        /// <summary>
        /// 报警来源选项集合，用于筛选。
        /// </summary>
        public ObservableCollection<AlarmSource> AlarmSources { get; } = new ObservableCollection<AlarmSource>()
        {
        AlarmSource.All,
        AlarmSource.None,

         AlarmSource.EFEM,

         AlarmSource.Sensor,

        AlarmSource.ToolDoor,

        AlarmSource.UPS,

        AlarmSource.SystemOperation,

        AlarmSource.MeasureJob,

        AlarmSource.ProcessJob,

        AlarmSource.ControlJob,

        AlarmSource.Carrier,

        AlarmSource.LoadWafer,

        AlarmSource.UnLoadWafer,

        AlarmSource.RecognizeWaferID,

        AlarmSource.IOVariable,

        AlarmSource.Hardware,

        AlarmSource.SystemDiskSpace,

        AlarmSource.SoftwareVersion,

        AlarmSource.RecipeNameUnique,

        AlarmSource.SomeParematerISES,

        AlarmSource.LensOrPolarISES
        };
        /// <summary>
        /// 报警类型选项集合，用于筛选。
        /// </summary>
        public ObservableCollection<AlarmType> AlarmTypes { get; } = new ObservableCollection<AlarmType>()
        {
            AlarmType.All,
            AlarmType.FactoryCDAPresure,

            AlarmType.FactoryVACVacuum,

            AlarmType.ChuckVacuum,

            AlarmType.ChuckCDAPressure,

            AlarmType.EFEMVacuum,

            AlarmType.EFEMCDAPressure,

            AlarmType.StageSafetyDoorSignal_1,

            AlarmType.StageSafetyDoorSignal_2,

            AlarmType.EFEMSafetyDoorSignal_1,

            AlarmType.EFEMSafetyDoorSignal_2,

            AlarmType.LaserPowerValFailed,

            AlarmType.CheckSomeParematerISES,

            AlarmType.JobScheduleExecuteError,

            AlarmType.CarrierReleaseFailed  ,

            AlarmType.WaferIDOCRError,

            AlarmType.ResultOverload,

           AlarmType.CarrierSlotMapFailed,

            AlarmType.CancelCarrierFailed,

            AlarmType.ProceedWithCarrierFailed,

            AlarmType.OpenCarrierFailed,

            AlarmType.CheckRecipeNameUniqueFailed,

            AlarmType.ConfigError,

            AlarmType.CheckToolHaveWafer,

            AlarmType.RobotArmTransferError,

            AlarmType.StageLoadWaferError,

            AlarmType.StageUnloadWaferError,

            AlarmType.EFEMFFUError,

            AlarmType.PrepareCarrierSlotMapError,

            AlarmType.CloseCarrierFailed,

            AlarmType.StageWaferVacError,

            AlarmType.LoadMapAbnormalWhenMeasure,

            AlarmType.StageInIOError,

            AlarmType.EFEME84Error,

            AlarmType.TemperatureAlarm,

            AlarmType.EFEMInIOError,

            AlarmType.CameraAlarm,

            AlarmType.StageAlarm,

            AlarmType.WaterInjectionStageAlarm,

            AlarmType.EFEMAlarm,

            AlarmType.CalibrationAlarm,

            AlarmType.RecipeParamAlarm,

            AlarmType.JobAlarm,
        };
        #endregion


        public Guid AlarmGuid { get; set; }

        /// <summary>
        /// 可选择的筛选维度集合（级别/来源/类型）。
        /// </summary>
        public ObservableCollection<alarmFilterType> AlarmFilterType { get; } = new ObservableCollection<alarmFilterType>
        {
            alarmFilterType.AlarmLevel,
            alarmFilterType.AlarmSource,
            alarmFilterType.AlarmType
        };

        /// <summary>
        /// 当前选择的筛选维度字段。
        /// </summary>
        private alarmFilterType selectAlarmFilterType;
        /// <summary>
        /// 当前选择的筛选维度。
        /// </summary>
        public alarmFilterType SelectAlarmFilterType
        {
            get { return selectAlarmFilterType; }
            set
            {
                selectAlarmFilterType = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CurrentAlarmOptions));
                var enumerable = CurrentAlarmOptions as System.Collections.IEnumerable;
                SelectedAlarmItem = enumerable?.Cast<object>().FirstOrDefault();
            }
        }


        private AlarmMode selectedRealTimeAlarm;

        public AlarmMode SelectedRealTimeAlarm
        {
            get { return selectedRealTimeAlarm; }
            set { selectedRealTimeAlarm = value; OnPropertyChanged(); }
        }

        public Uri AlarmIconUri { get; } = new Uri("pack://application:,,,/JZNB.AOI.Alarm;component/Images/baojing.svg", UriKind.Absolute);

        /// <summary>
        /// 当前筛选维度下的具体选项字段。
        /// </summary>
        private object? selectedAlarmItem;
        /// <summary>
        /// 当前选择的具体筛选项（级别/来源/类型之一）。
        /// </summary>
        public object? SelectedAlarmItem
        {
            get { return selectedAlarmItem; }
            set
            {
                selectedAlarmItem = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 实时报警集合（未清除），由业务事件驱动追加/移除。
        /// </summary>
        public ObservableCollection<AlarmMode> RealTimeAlarms { get; } = new();

        /// <summary>
        /// 历史报警总集合 数据库查询到的所有结果。
        /// </summary>
        public ObservableCollection<AlarmMode> HistoricalAllAlarms { get; } = new();

        /// <summary>
        /// 需要显示的历史报警集合（分页与筛选后）
        /// </summary>
        public ObservableCollection<AlarmMode> HistoricalAlarms { get; } = new();

        /// <summary>
        /// 历史报警集合视图（用于 UI 过滤与分页显示）。
        /// </summary>
        public ICollectionView HistoricalAlarmView { get; }


        #region 分页功能属性
        /// <summary>
        /// 每页显示数量字段，默认 14。
        /// </summary>
        private int pageSize = 14;
        /// <summary>
        /// 每页显示数量。
        /// </summary>
        public int PageSize
        {
            get { return pageSize; }
            set { pageSize = value; }
        }



        /// <summary>
        /// 当前页码字段，默认 1。
        /// </summary>
        private int currentPage = 1;
        /// <summary>
        /// 当前页码。
        /// </summary>
        public int CurrentPage
        {
            get { return currentPage; }
            set { currentPage = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 页数总计字段。
        /// </summary>
        private int pageCount;
        /// <summary>
        /// 页数总计。
        /// </summary>
        public int PageCount
        {
            get { return pageCount; }
            set { pageCount = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 总记录数字段。
        /// </summary>
        private int totalCount;
        /// <summary>
        /// 总记录数（历史查询）。
        /// </summary>
        public int TotalCount
        {
            get { return totalCount; }
            set { totalCount = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 下一页页码字段，用于 UI 交互。
        /// </summary>
        private int nextPage;
        /// <summary>
        /// 下一页页码（展示）。
        /// </summary>
        public int NextPage
        {
            get { return nextPage; }
            set { nextPage = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 历史查询起始时间字段。
        /// </summary>
        private DateTime startTime;
        /// <summary>
        /// 历史查询起始时间。
        /// </summary>
        public DateTime StartTime
        {
            get { return startTime; }
            set { startTime = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 历史查询结束时间字段。
        /// </summary>
        private DateTime endTime;
        /// <summary>
        /// 历史查询结束时间。
        /// </summary>
        public DateTime EndTime
        {
            get { return endTime; }
            set { endTime = value; OnPropertyChanged(); }
        }
        #endregion

        /// <summary>
        /// 构造函数：初始化时间范围、默认筛选与历史集合视图。
        /// </summary>
        public AlarmViewModel()
        {
            StartTime = DateTime.Now.AddDays(-1);
            EndTime = DateTime.Now;
            SelectAlarmFilterType = alarmFilterType.AlarmType;
            HistoricalAlarmView = CollectionViewSource.GetDefaultView(HistoricalAlarms);
            HistoricalAlarmView.Filter = null;

            alarmService = NavService.Services?.GetRequiredService<IAlarmService>();

            AlarmGuid = alarmService.Subscribe(e => AddQuickAlarm(e.Alarm), new AlarmSubscription
            {
                MinLevel = null,
                IncludeCleared = false,
                IsShowAlarmUI = true,
                DispatchOnUI = true,
            });

            Guid guid = alarmService.Subscribe(e => ClearQuickAlarm(e.Alarm), new AlarmSubscription
            {
                MinLevel = null,
                IncludeCleared = true,
                IsShowAlarmUI = false,
                DispatchOnUI = true,
            });
        }

        public void AddQuickAlarm(AlarmMode alarm)
        {
            RealTimeAlarms.Add(alarm);
        }

        public void ClearQuickAlarm(AlarmMode alarm)
        {
            RealTimeAlarms.Remove(alarm);
        }

        private void ApplyFilterAndPaginate(bool resetPage)
        {
            var query = HistoricalAllAlarms.Where(MatchesFilter);
            TotalCount = query.Count();
            PageCount = (TotalCount + PageSize - 1) / PageSize;
            if (resetPage) CurrentPage = 1;
            CurrentPage = Math.Max(1, Math.Min(CurrentPage, Math.Max(PageCount, 1)));
            var start = (CurrentPage - 1) * PageSize;
            var pageItems = query.Skip(start).Take(PageSize).ToList();
            HistoricalAlarms.Clear();
            foreach (var item in pageItems) HistoricalAlarms.Add(item);
            NextPage = PageCount;
        }

        private bool MatchesFilter(AlarmMode mode)
        {
            if (mode == null) return false;
            var selected = SelectedAlarmItem;
            switch (SelectAlarmFilterType)
            {
                case alarmFilterType.AlarmLevel:
                    if (selected is AlarmLevel level)
                    {
                        if (level == AlarmLevel.All) return true;
                        return mode.AlarmLevel == level;
                    }
                    return true;
                case alarmFilterType.AlarmSource:
                    if (selected is AlarmSource src)
                    {
                        if (src == AlarmSource.All) return true;
                        return mode.AlarmSource == src;
                    }
                    return true;
                case alarmFilterType.AlarmType:
                    if (selected is AlarmType type)
                    {
                        if (type == AlarmType.All) return true;
                        return mode.AlarmType == type;
                    }
                    return true;
                default:
                    return true;
            }
        }


        #region Command 事件
        [RelayCommand]
        public void PreviousPageClick()
        {
            if (CurrentPage > 1)
            {
                CurrentPage--;
                ApplyFilterAndPaginate(false);
            }
        }

        [RelayCommand]
        public void NextPageClick()
        {
            if (CurrentPage < PageCount)
            {
                CurrentPage++;
                ApplyFilterAndPaginate(false);
            }
        }

        [RelayCommand]
        public void GoToPageClick()
        {
            CurrentPage = Math.Max(1, Math.Min(CurrentPage, Math.Max(PageCount, 1)));
            ApplyFilterAndPaginate(false);
        }


        /// <summary>
        /// 选择“全部”的筛选快捷命令，重置为全选项。
        /// </summary>
        [RelayCommand]
        public void AllAlarmClick()
        {
            switch (SelectAlarmFilterType)
            {
                case alarmFilterType.AlarmLevel:
                    SelectedAlarmItem = AlarmLevels.Where(s => s == AlarmLevel.All).FirstOrDefault();
                    break;
                case alarmFilterType.AlarmSource:
                    SelectedAlarmItem = AlarmSources.Where(s => s == AlarmSource.All).FirstOrDefault();
                    break;
                case alarmFilterType.AlarmType:
                    SelectedAlarmItem = AlarmTypes.Where(s => s == AlarmType.All).FirstOrDefault();
                    break;
            }
        }

        [RelayCommand]
        public async Task Test()
        {
                bool res = await alarmService.AddAlarmAsync(new AlarmMode
                {
                    AlarmId = Guid.NewGuid(),
                    AlarmType = AlarmType.CheckRecipeNameUniqueFailed,
                    AlarmSource = AlarmSource.RecognizeWaferID,
                    AlarmLevel = AlarmLevel.ParameterControlWarning,
                    AlarmState = AlarmState.Set,
                    Message = "测试报警..............................................................................................................................",
                    OccurTime = DateTime.Now
                });
        }

        [RelayCommand]
        public async Task AlarmClearSelectionClick()
        {
            if (SelectedRealTimeAlarm == null)
            {
                MessageBox.Show("选中项为空", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            if (SelectedRealTimeAlarm != null)
            {
                bool res = await alarmService.ClearAsync(SelectedRealTimeAlarm);
                LogService.Instance.Info($"清除报警测试结果：{res}");
            }
        }

        [RelayCommand]
        public async Task<bool> AlarmClearAllClick()
        {
            if (RealTimeAlarms.Count <= 0)
            {
                MessageBox.Show("当前没有报警", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            if (RealTimeAlarms != null)
            {
                return await alarmService.ClearAsync(RealTimeAlarms);
            }
            return false;
        }

        [RelayCommand]
        public async Task QueryAlarmClick()
        {
            List<AlarmMode> alarms = await alarmService.QueryAlarmsAsync(StartTime, EndTime);
            HistoricalAllAlarms.Clear();
            foreach (var alarm in alarms)
            {
                HistoricalAllAlarms.Add(alarm);
            }
            ApplyFilterAndPaginate(true);
        }

        [RelayCommand]
        public async Task ExportAlarmClick()
        {
            var list = HistoricalAllAlarms.Where(MatchesFilter).ToList();
            if (list.Count == 0)
            {
                LogService.Instance.Warn("No data to export");
                NavService.Services?.GetRequiredService<IDialogService>().ShowDialog("Export Alarms", "No data to export.");
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "Log files|*.log|CSV files|*.csv|All files|*.*",
                FileName = $"{SelectedAlarmItem?.ToString()}报警_{StartTime:yyyyMMdd_HH-mm}至{EndTime:yyyyMMdd_HH-mm}",
                RestoreDirectory = true
            };
            if (sfd.ShowDialog() != true) return;

            var lines = list.Select(li => $"[{li.OccurTime:yyyyMMdd-HH:mm:ss}]  - [{li.AlarmType}] - [{li.AlarmSource}]- [{li.AlarmLevel}]  - {li.Message}");
            try
            {
                await File.WriteAllLinesAsync(sfd.FileName, lines, Encoding.UTF8);
                LogService.Instance.Info($"Exported {list.Count} logs to {sfd.FileName}");
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Export failed: {ex.Message}");
                NavService.Services?.GetRequiredService<IDialogService>().ShowDialog($"Export failed", $"{ex.Message}");
            }
        }

        [RelayCommand]
        public void AlarmFilterSelChanged()
        {
            ApplyFilterAndPaginate(true);
        }

        [RelayCommand]
        public void SelectValueChanged()
        {
            ApplyFilterAndPaginate(true);
        }


        /// <summary>
        /// 抑制鼠标滚轮滚动事件，避免列表滚动影响 UI。
        /// </summary>
        [RelayCommand]
        public void SuppressMouseWheel(MouseWheelEventArgs e)
        {
            if (e != null) e.Handled = true;
        }

        /// <summary>
        /// 抑制方向与分页键的滚动行为，防止干扰 UI 浏览。
        /// </summary>
        [RelayCommand]
        public void SuppressKeyScroll(KeyEventArgs e)
        {
            if (e == null) return;
            var k = e.Key;
            if (k == Key.Up || k == Key.Down ||
                k == Key.Left || k == Key.Right ||
                k == Key.PageUp || k == Key.PageDown ||
                k == Key.Home || k == Key.End ||
                k == Key.Space)
            {
                e.Handled = true;
            }
        }

        /// <summary>
        /// 抑制元素 BringIntoView 导致的自动滚动事件。
        /// </summary>
        [RelayCommand]
        public void SuppressBringIntoView(RequestBringIntoViewEventArgs e)
        {
            if (e != null) e.Handled = true;
        }
        #endregion

        public void Dispose()
        {
            alarmService.Unsubscribe(AlarmGuid);
        }

    }
}
