using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Service.Dialog;
using PHAI.SEMI.AOI.DAL.Batch;
using Secs4Net;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml;

namespace JZNB.AOI.Main.ViewModels
{
    /// <summary>
    /// 主窗体ViewModel
    /// </summary>
    public partial class MainWindowViewModel : ViewModelBase
    {
        /// <summary>
        /// EAP状态
        /// </summary>
        [ObservableProperty]
        private eEAPState _EAPState = eEAPState.OFFLINE;

        /// <summary>
        /// 当前的时间
        /// </summary>
        [ObservableProperty]
        private string _CurrentDateTime = "";

        /// <summary>
        /// 主区域内容
        /// </summary>
        [ObservableProperty]
        private UserControl? _MainContent;

        /// <summary>
        /// Log信息
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<LogInfo> _LogInfos = new ObservableCollection<LogInfo>();

        private QueueBatchWriter _logWriter;


        /// <summary>
        /// 切换模块显示
        /// </summary>
        /// <param name="viewName"></param>
        [RelayCommand]
        private void GoToModule(string viewName)
        {
            var assName = viewName.Substring(0, viewName.IndexOf("Views") - 1);
            var assembly = Assembly.LoadFrom($"{assName}.dll");
            if (assembly != null)
            {
                var type = assembly!.GetType(viewName);
                if (type != null)
                {
                    var uc = Activator.CreateInstance(type) as UserControl;
                    if (uc != null)
                    {
                        MainContent = uc;
                    }
                }
            }

        }

        /// <summary>
        /// 滚动Log到最下面委托
        /// </summary>
        public Action? ScrollToBottomRequested;

        public MainWindowViewModel(IDialogService service)
        {
            LogService.Instance.LogEvent += Instance_LogEvent;

            var sinks = new List<ILogSink>
            {
                new DbLogSink(),
                new FileLogSink (GlobalData.RootPath)
            };
            _logWriter = new QueueBatchWriter(sinks, maxQueueSize: 10000);
            Application.Current.Exit += (_, __) => _logWriter?.Stop();

            //默认显示Auto主窗体
            GoToModule("JZNB.AOI.Auto.Views.AutoMainUC");

            //更新时间显示
            Task.Run(() =>
            {
                while (!GlobalData.StopTimer)
                {
                    CurrentDateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    Task.Delay(1000).Wait();
                }
            });

            WeakReferenceMessenger.Default.Register<object, string>(this, Commons.TOKEN_UPDATE_HOST, (sender, data) =>
            {
                var state = (ConnectionState)data;
                switch (state)
                {
                    case ConnectionState.Selected:
                        EAPState = eEAPState.REMOTE;
                        Commons.EAPConnected = true;
                        break;
                    default:
                        EAPState = eEAPState.OFFLINE;
                        Commons.EAPConnected = false;
                        break;

                }
            });
            EAPEntry.Instance.StartAsync();
        }

        /// <summary>
        /// 显示Log
        /// </summary>
        /// <param name="logInfo"></param>
        private void Instance_LogEvent(LogInfo logInfo)
        {
            if (logInfo.LogType== eLogType.Info || logInfo.LogType==eLogType.Error||logInfo.LogType== eLogType.Warn)
            {
                _logWriter.Enqueue(logInfo);
                Utils.InvokeOnUIThread(() =>
                {
                    if (LogInfos.Count > 100)
                    {
                        LogInfos.Clear();
                    }
                    LogInfos.Add(logInfo);
                    ScrollToBottomRequested?.Invoke();
                });

            };
        }

        [RelayCommand]
        private void Minimize(Window win)
        {
            win.WindowState = WindowState.Minimized;
        }

        [RelayCommand]
        private void Maximize(Window win)
        {
            win.WindowState = WindowState.Maximized;
        }
    }
}
