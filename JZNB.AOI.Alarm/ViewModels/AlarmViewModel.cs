using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Alarm.Service;
using System;
using System.Windows;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows.Data;
using System.Windows.Input;
using JZNB.AOI.Model;

namespace JZNB.AOI.Alarm.ViewModels
{
    /// <summary>
    /// 报警界面 ViewModel：负责 UI 状态与交互，维护实时与历史报警集合、筛选与分页，并订阅业务事件更新界面。
    /// </summary>
    public partial class AlarmViewModel : ViewModelBase
    {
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


        /// <summary>
        /// 当前筛选维度下的具体选项字段。
        /// </summary>
        private object? selectedAlarmItem;
        /// <summary>
        /// 当前选择的具体筛选项（级别/来源/类型之一）。
        /// </summary>
        public object ?SelectedAlarmItem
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
        /// 历史报警集合（数据库查询结果）。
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

            AlarmManager.Instance.AlarmAddUI += AddQuickAlarm;
            AlarmManager.Instance.AlarmClearUI += ClearQuickAlarm;
        }

        public void AddQuickAlarm(AlarmMode alarm)
        {
            RealTimeAlarms.Add(alarm);
        }

        public void ClearQuickAlarm(AlarmMode alarm)
        {
            RealTimeAlarms.Remove(alarm);
        }

        #region Command 事件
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
           bool res =  await AlarmManager.Instance.AddAlarmAsync(new AlarmMode
                {
                AlarmId = Guid.NewGuid(),
                AlarmType = AlarmType.CalibrationAlarm,
                AlarmSource = AlarmSource.EFEM,
                AlarmLevel = AlarmLevel.EquipmentSafety,
                AlarmState = AlarmState.Set,
                Message = "测试报警",
                OccurTime = DateTime.Now
            });
            LogService.Instance.Info($"添加报警测试结果：{res}");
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
                bool res = await AlarmManager.Instance.ClearAsync(SelectedRealTimeAlarm);
                LogService.Instance.Info($"清除报警测试结果：{res}");
            }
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
    }
}
