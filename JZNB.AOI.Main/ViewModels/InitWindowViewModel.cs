using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Ocl;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.EFEM;
using Microsoft.Extensions.DependencyInjection;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace JZNB.AOI.Main.ViewModels
{
    public partial class InitWindowViewModel : ViewModelBase
    {
        public string ModuleName { get; set; } = "Init Hardware";

        [ObservableProperty]
        private string eFEMInitMessage = "";
        [ObservableProperty]
        private bool isEFEMInitOK;

        [ObservableProperty]
        private string motionInitMessage = "";
        [ObservableProperty]
        private bool isMotionInitOK;



        List<Task<bool>> tasks = new List<Task<bool>>();

        [RelayCommand]
        private void Init(Window window)
        {
            var efemTask = Task.Run(() =>
            {               
                #region efem
                var str = "";
                var configInfo = BaseDBService<EFEMConfigInfo>.Instance!.AsQueryable().First();
                if (configInfo == null)
                {
                    str = Utils.TryFindResource("ReadEFEMConfigFailedStr", "Read EFEM Config Failed");
                    EFEMInitMessage = str;
                    LogService.Error(str, ModuleName);
                    return;
                }

                GlobalData.EFEM = configInfo;
                str = Utils.TryFindResource("StartInitEFEMStr", "Start To Init EFEM");
                LogService.Info(str, "EFEM");
                Utils.InvokeOnUIThread(() => EFEMInitMessage = str);
                var efem = NavService.Services?.GetRequiredService<BaseEFEMService>();
                string ip = GlobalData.EFEM.IP;
                var port = GlobalData.EFEM.Port;
                str = Utils.TryFindResource("ConnectStr", "Connect");
                Utils.InvokeOnUIThread(() => EFEMInitMessage = str);
                efem!.Connect(ip, port);
                if (!efem.IsConnected)
                {
                    str = Utils.TryFindResource("ConnectFailedStr", "Connect Failed");
                    LogService.Error(str, "EFEM");
                    Utils.InvokeOnUIThread(() => EFEMInitMessage = str);
                    return;
                }
                str = Utils.TryFindResource("EFEMConnectedStr", "EFEM connected");
                LogService.Info(str, "EFEM");
                Utils.InvokeOnUIThread(() => EFEMInitMessage = str);
                if (efem.HomeAll())
                {
                    str = Utils.TryFindResource("InitSucceedStr", "Init Succeed");
                    LogService.Info(str, "EFEM");
                    Utils.InvokeOnUIThread(() => EFEMInitMessage = str);
                    IsEFEMInitOK = true;
                }

                #endregion
            });
            var motionTask = Task.Run(() =>
            {
                MotionInitMessage = "Motion Init";
                Task.Delay(5000).Wait();//模拟
                MotionInitMessage = "Motion Init Succeed";
                IsMotionInitOK = true;
            });

            Task.WhenAll(efemTask, motionTask).ContinueWith(t =>
            {
                Task.Delay(2000).Wait();
                if (IsEFEMInitOK && IsMotionInitOK)
                {
                    Utils.InvokeOnUIThread(() =>
                    {
                        window.DialogResult = true;
                        window.Close();
                    });
                }
            });


        }
    }
}
