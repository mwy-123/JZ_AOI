using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.filter;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Dialog;
using log4net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using LogInfo = JZNB.AOI.Logging.LogInfo;

namespace JZNB.AOI.Log.ViewModels
{
    public partial class LogViewModel : ViewModelBase
    {
        /// <summary>
        /// 用于 DataGrid 绑定的日志集合。
        /// </summary>
        public ObservableCollection<LogInfo> Logs { get; set; } = new ObservableCollection<LogInfo>();

        /// <summary>
        /// 类型为 ICollectionView ，是针对集合的“视图层”抽象，支持筛选、排序、分组等功能
        /// 通过 Filter 等机制控制界面显示哪些项
        /// </summary>
        public ICollectionView LogsView { get; }

        /// <summary>
        /// 日志类型选项集合（绑定到 ListBox 的 ItemsSource）
        /// </summary>
        public ObservableCollection<eLogType> LogTypeOptions { get; } = new ObservableCollection<eLogType>
    {
        eLogType.All,
        eLogType.Info,
        eLogType.Debug,
        eLogType.Warn,
        eLogType.Error
    };


        public ObservableCollection<LogInfo> AllLogs { get; } = new ObservableCollection<LogInfo>();

        private int pageSize = 14;
        /// <summary>
        /// 每页条数
        /// </summary>
        public int PageSize
        {
            get { return pageSize; }
            set { pageSize = value; }
        } 



        private int currentPage = 1;
        /// <summary>
        /// 当前页
        /// </summary>
        public int CurrentPage
        {
            get { return currentPage; }
            set { currentPage = value; OnPropertyChanged(); }
        }

        private int pageCount;
        /// <summary>
        /// 总页数
        /// </summary>
        public int PageCount
        {
            get { return pageCount; }
            set { pageCount = value; OnPropertyChanged(); }
        }

        private int totalCount;
        /// <summary>
        /// 过滤后的总记录数
        /// </summary>
        public int TotalCount
        {
            get { return totalCount; }
            set { totalCount = value; OnPropertyChanged(); }
        }

        private int nextPage;
        /// <summary>
        /// 兼容 UI，用于显示总页数
        /// </summary>
        public int NextPage
        {
            get { return nextPage; }
            set { nextPage = value; OnPropertyChanged(); }
        }


        private DateTime startTime;
        /// <summary>
        /// 日志查询开始时间
        /// </summary>
        public DateTime StartTime
        {
            get { return startTime; }
            set { startTime = value; OnPropertyChanged(); }
        }

        private DateTime endTime;
        /// <summary>
        /// 日志查询结束时间
        /// </summary>
        public DateTime EndTime
        {
            get { return endTime; }
            set { endTime = value; OnPropertyChanged(); }
        }

        private eLogType selectLogType;
        /// <summary>
        /// 显示界面日志类型
        /// </summary>
        public eLogType SelectLogType
        {
            get { return selectLogType; }
            set
            { 
                selectLogType = value;
                OnPropertyChanged();
                Application.Current.Dispatcher.InvokeAsync(() => ApplyFilterAndPaginate(true));
            }
        }

        public LogViewModel()
        {
            StartTime = DateTime.Now.AddDays(-1);
            EndTime = DateTime.Now;

            SelectLogType = eLogType.All;
            // 获取 Logs 集合的默认视图对象，即与 Logs 对应的 ICollectionView 实例
            //这个视图会跟随 Logs 的变更（新增/删除项），但可以独立应用筛选和排序
            LogsView = CollectionViewSource.GetDefaultView(Logs);
            LogsView.Filter = null;

            Application.Current.Dispatcher.InvokeAsync(() => ApplyFilterAndPaginate(true));
        }

        /// <summary>
        /// 决定某个项是否显示在 DataGrid
        /// </summary>
        /// <param name="obj"></param>
        /// <returns>当选中的日志级别为“全部”或与日志项的级别相同，则返回 true 显示该项，否则返回 false 过滤掉</returns>
        private bool MatchesFilter(LogInfo li)
        {
            if (li == null) return false;
            return SelectLogType == eLogType.All || li.LogType == SelectLogType;
        }

        private void ApplyFilterAndPaginate(bool resetPage)
        {
            var query = AllLogs.Where(MatchesFilter);
            TotalCount = query.Count();
            PageCount = (TotalCount + PageSize - 1) / PageSize;
            if (resetPage) CurrentPage = 1;
            CurrentPage = Math.Max(1, Math.Min(CurrentPage, Math.Max(PageCount, 1)));
            var start = (CurrentPage - 1) * PageSize;
            var pageItems = query.Skip(start).Take(PageSize).ToList();
            Logs.Clear();
            foreach (var item in pageItems) Logs.Add(item);
            NextPage = PageCount;
        }


        [RelayCommand]
        public void SelectValueChanged()
        {
            LogService.Instance.Info("SelectValueChanged");
        }

        [RelayCommand]
        public void AllLogClick()
        {
            SelectLogType = eLogType.All;
        }

        [RelayCommand]
        public async Task QueryLogClick()
        {
            var list = await LogDBService<LogInfo>.Instance!.QueryLogsAsync(StartTime, EndTime);
            AllLogs.Clear();
            foreach (var li in list) AllLogs.Add(li);
            ApplyFilterAndPaginate(true);
        }

        [RelayCommand]
        public async Task ExportLogClick()
        {
            var list = AllLogs.Where(MatchesFilter).ToList();
            if (list.Count == 0)
            {
                LogService.Instance.Warn("No data to export");
                NavService.Services?.GetRequiredService<IDialogService>().ShowDialog("Export Logs", "No data to export.");
                return;
            }

            var sfd = new SaveFileDialog
            {
                Filter = "Log files|*.log|CSV files|*.csv|All files|*.*",
                FileName = $"{SelectLogType.ToString()}日志_{StartTime:yyyyMMdd_HH-mm}至{EndTime:yyyyMMdd_HH-mm}",
                RestoreDirectory = true
            };
            if (sfd.ShowDialog() != true) return;

            var lines = list.Select(li => $"[{li.DateTime:yyyyMMdd-HH:mm:ss}] - [{li.LogType}] - {li.Message}");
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

        [RelayCommand]
        public void SuppressMouseWheel(System.Windows.Input.MouseWheelEventArgs e)
        {
            if (e != null) e.Handled = true;
        }

        [RelayCommand]
        public void SuppressKeyScroll(System.Windows.Input.KeyEventArgs e)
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

        [RelayCommand]
        public void SuppressBringIntoView(System.Windows.RequestBringIntoViewEventArgs e)
        {
            if (e != null) e.Handled = true;
        }
    }
}
