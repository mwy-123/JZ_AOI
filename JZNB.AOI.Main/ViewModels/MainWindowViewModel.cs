using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.Views;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.Job.EAP;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Batch;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.DbService.Batch;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.EAP;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.User;
using Microsoft.Extensions.DependencyInjection;
using OpenCvSharp;
using Secs4Net;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using System.Xml;
using Window = System.Windows.Window;

namespace JZNB.AOI.Main.ViewModels
{
    /// <summary>
    /// 主窗体ViewModel
    /// </summary>
    public partial class MainWindowViewModel : ViewModelBase
    {
        public string ModuleName { get; set; } = "Main";

        /// <summary>
        /// ControlState状态
        /// </summary>
        [ObservableProperty]
        private eControlState controlState = eControlState.OFFLINE;

        /// <summary>
        /// 当前的时间
        /// </summary>
        [ObservableProperty]
        private string currentDateTime = "";

        /// <summary>
        /// 主区域内容
        /// </summary>
        [ObservableProperty]
        private UserControl? mainContent;


        public string CurrentUserName => GlobalData.CurrentUser?.UserName ?? "Unknown";


        /// <summary>
        /// Log信息
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<LogInfo> logInfos = new ObservableCollection<LogInfo>();

        private QueueBatchWriter _logWriter;

        #region 权限控制属性

        /// <summary>
        /// 是否可以访问 Manual 模块
        /// </summary>
        [ObservableProperty]
        private bool canAccessManual;

        /// <summary>
        /// 是否可以访问 Recipe 模块
        /// </summary>
        [ObservableProperty]
        private bool canAccessRecipe;

        /// <summary>
        /// 是否可以访问 History 模块
        /// </summary>
        [ObservableProperty]
        private bool canAccessHistory;

        /// <summary>
        /// 是否可以访问 Config 模块
        /// </summary>
        [ObservableProperty]
        private bool canAccessConfig;
        #endregion

        IUserService UserService { get; }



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
        /// 切换用户命令
        /// </summary>
        [RelayCommand]
        private void SwitchUser(Window currentWindow)
        {
            try
            {
                // 创建新的登录窗口
                var loginWindow = new LoginWindow();
                loginWindow.Owner = currentWindow;
                loginWindow.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                loginWindow.RefreshForSwitchUser();

                if (loginWindow.ShowDialog() == true)
                {
                    // 事件会自动触发更新 
                    LogService.Instance?.Info($"User switched to: {GlobalData.CurrentUser?.UserName}", "Main");
                }
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"SwitchUser Error: {ex.Message}", "Main");
            }
        }

        /// <summary>
        /// 登出当前用户
        /// </summary>
        [RelayCommand]
        private void Logout(Window currentWindow)
        {
            try
            {
                var currentUserName = GlobalData.CurrentUser?.UserName;

                // 调用登出
                UserService.Logout();

                // 更新界面
                OnPropertyChanged(nameof(CurrentUserName));
                RefreshPermissions();

                // 记录日志
                LogService.Instance?.Info($"User '{currentUserName}' logged out", ModuleName);

                // 弹出登录窗口
                SwitchUser(currentWindow);
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"Logout Error: {ex.Message}", ModuleName);
            }
        }


        /// <summary>
        /// 滚动Log到最下面委托
        /// </summary>
        public Action? ScrollToBottomRequested;
        EAPService eap;
        public MainWindowViewModel(IDialogService service,EAPService eap)
        { 
            this.eap = eap;

            UserService = NavService.Services?.GetRequiredService<IUserService>()!;           

            LogService.Instance.LogEvent += Instance_LogEvent;

            var sinks = new List<ILogSink>
            {
                new DbLogSink(),
                new FileLogSink (GlobalData.RootPath)
            };
            _logWriter = new QueueBatchWriter(sinks, maxQueueSize: 10000);
            Application.Current.Exit += (_, __) => _logWriter?.Stop();

            try
            {
                // 默认显示Auto主窗体
                GoToModule("JZNB.AOI.Auto.Views.AutoMainUC");
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to load Auto module: {ex.Message}", "Main");
                // 模块加载失败时不要崩溃，可以显示空白或错误提示
            }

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
                ControlState = (eControlState)data;
                LogService.Debug($"ControlState is {ControlState}");

                eap.ReportControlStateChange(ControlState);
            });

            try
            {
                EAPEntry.Instance.StartAsync();
                GlobalData.EAPVariables = JobDBService<VariableInfo>.Instance!.AsQueryable().ToList();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to initialize EAP: {ex.Message}", "Main");
            }
            if (!GlobalData.CommonConfig.CheckEFEMIOEnable)
            {
                LogService.Instance.Warn($"CheckEFEMIOEnable is {GlobalData.CommonConfig.CheckEFEMIOEnable}");
            };
            // 订阅登录状态变化事件
            UserService.LoginStatusChanged += OnLoginStatusChanged;
            Application.Current.Exit += (_, __) => UserService.LoginStatusChanged -= OnLoginStatusChanged;
            // 初始化权限状态
            UpdatePermissions();

            OnPropertyChanged(nameof(CurrentUserName));
        }


        /// <summary>
        /// 登录状态变化事件处理
        /// </summary>
        private void OnLoginStatusChanged(object? sender, UserInfo? user)
        {
            // 确保在UI线程执行
            Application.Current?.Dispatcher?.Invoke(() =>
            {
                OnPropertyChanged(nameof(CurrentUserName));
                UpdatePermissions();
            });
        }


        /// <summary>
        /// 更新权限状态
        /// </summary>
        private void UpdatePermissions()
        {
            CanAccessManual = UserService.CanAccessManual();
            CanAccessRecipe = UserService.CanAccessRecipe();
            CanAccessHistory = UserService.CanAccessHistory();
            CanAccessConfig = UserService.CanAccessConfig();
        }


        /// <summary>
        /// 手动刷新权限（供外部调用）
        /// </summary>
        public void RefreshPermissions()
        {
            OnPropertyChanged(nameof(CurrentUserName));
            UpdatePermissions();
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
        private void ChangeControlState()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            if (ControlState != eControlState.OFFLINE)
            {
                EAPEntry.Instance.StopAsync();               
                ControlState = eControlState.OFFLINE;
            }
            else
            {
                EAPEntry.Instance.StartAsync();
                ControlState = eControlState.ONLINE;
            }
            LogService.Instance.Info($"ControlState is {ControlState}", ModuleName);
        }

        [RelayCommand]
        private void Minimize(Window win)
        {
            win.WindowState = WindowState.Minimized;
        }

        [RelayCommand]
        private void ChangeDisplay(Window win)
        {
            if (win.WindowState == WindowState.Maximized)
            {
               
                WindowChrome chome = new WindowChrome()
                {
                    CaptionHeight = 30,
                    ResizeBorderThickness = new Thickness(6),
                    CornerRadius = new CornerRadius(0),
                    UseAeroCaptionButtons = false

                };
                WindowChrome.SetWindowChrome(win,chome);
                win.WindowState = WindowState.Normal;
                LogService.Instance.Info($"WindowState is {win.WindowState}",ModuleName);
            }
            else
            {
                win.WindowState = WindowState.Maximized;
                LogService.Instance.Info($"WindowState is {win.WindowState}", ModuleName);
            }
               

        }


        [RelayCommand]
        private void CloseWindow()
        {
            // 关闭主窗口时退出应用
            Application.Current.Shutdown();
        }

    }
}
