using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.Global;
using JZNB.AOI.Model.DbModel;
using JZNB.AOI.Service.Dialog;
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
    public partial class MainWindowViewModel : ViewModelBase
    {

        public string ModuleName { get; set; } = "Main";
        [ObservableProperty]
        private eEAPState _EAPState = eEAPState.OFFLINE;

        [ObservableProperty]
        private string _CurrentDateTime = "";

        [ObservableProperty]
        private UserControl? _MainContent;

        [ObservableProperty]
        private ObservableCollection<LogInfo> _LogInfos = new ObservableCollection<LogInfo>();

        public UserInfo? CurrentUser { get => Globals.CurrentUser; }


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

        public Action? ScrollToBottomRequested;



        public MainWindowViewModel(IDialogService service)
        {
            LogService.Instance.LogEvent += Instance_LogEvent;

            GoToModule("JZNB.AOI.Auto.Views.AutoMainUC");
            //测试代码
            //Title = "JZNB MainWindow";
            //bool? result = service.ShowDialog("Notice", "Open pressure failed");


            Task.Run(() =>
            {
                while (!Globals.StopTimer)
                {
                    CurrentDateTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    Task.Delay(1000).Wait();
                }
            });
        }

        private void Instance_LogEvent(LogInfo logInfo)
        {
            Utils.InvokeOnUIThread(() =>
            {
                if (LogInfos.Count > 100)
                {
                    LogInfos.Clear();
                }
                LogInfos.Add(logInfo);
                ScrollToBottomRequested?.Invoke();
            });


        }
    }
}
