using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.EFEMSimulator.Global;
using JZNB.AOI.EFEMSimulator.Model;
using JZNB.AOI.Logging;
using Microsoft.IdentityModel.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.EFEMSimulator.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        public string ModuleName { get; set; } = "Simu";

        [ObservableProperty]
        private string _title = "JZNB AOI EFEM Simulator";


        [ObservableProperty]
        private ObservableCollection<LogInfo> _Logs = new ObservableCollection<LogInfo>();



        private ObservableCollection<CommandInfo> _Commands=new ObservableCollection<CommandInfo>();
        public ObservableCollection<CommandInfo> Commands { get { return _Commands; } }



        /// <summary>
        /// 滚动Log到最下面委托
        /// </summary>
        public Action? LogScrollToBottomRequested;
        public Action? CommandScrollToBottomRequested;

        [RelayCommand]
        private void Reset()
        {
            Application.Current.Shutdown();
            string? exePath = Assembly.GetExecutingAssembly()?.Location.Replace(".dll", ".exe");
            Process.Start(exePath!);
        }

        public MainWindowViewModel()
        {
            LogService.Instance.LogEvent += Instance_LogEvent;

            WeakReferenceMessenger.Default.Register<CommandInfo>(this,(obj,cmd) =>
            {
                Utils.InvokeOnUIThread(() =>
                {
                    if (Commands.Count > 100)
                    {
                        Commands.Clear();
                    }
                    cmd.Command = cmd.Command?.Trim();
                    Commands.Add(cmd);
                    CommandScrollToBottomRequested?.Invoke();
                });
                
            });

            EFEMMessageCenter.Instance.Init();
        }

       
        private void Instance_LogEvent(LogInfo logInfo)
        {
            if (logInfo.LogType== eLogType.SimuInfo || logInfo.LogType==eLogType.SimuError)
            {
                Utils.InvokeOnUIThread(() =>
                {
                    if (Logs.Count > 100)
                    {
                        Logs.Clear();
                    }

                    Logs.Add(logInfo);
                    LogScrollToBottomRequested?.Invoke();
                });
            }
           
        }

       
    }
}
