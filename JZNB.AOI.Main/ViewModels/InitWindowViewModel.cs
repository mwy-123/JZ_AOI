using CommunityToolkit.HighPerformance;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using Emgu.CV.Ocl;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.Turret;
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

        [ObservableProperty]
        private string cameraInitMessage = "";
        [ObservableProperty]
        private bool isCameraInitOK;

        [ObservableProperty]
        private string redTurretInitMessage = "";
        [ObservableProperty]
        private bool isRedTurretInitOK;

        [ObservableProperty]
        private string whiteTurretInitMessage = "";
        [ObservableProperty]
        private bool isWhiteTurretInitOK;

        [ObservableProperty]
        private string sensorInitMessage = "";
        [ObservableProperty]
        private bool isSensorInitOK;

        [NotifyCanExecuteChangedFor(nameof(InitCommand))]
        [ObservableProperty]
        private bool isBusy;

        private bool CanExecute()
        {
            return !IsBusy;
        }

        List<Task<bool>> tasks = new List<Task<bool>>();

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void Init(Window window)
        {
            IsBusy = true;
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

                str = Utils.TryFindResource("WaitForReadyStr", "Wait For Ready");
                Utils.InvokeOnUIThread(() => EFEMInitMessage = str);
                if (!efem.IsReady())
                {
                    str = Utils.TryFindResource("EFEMIsNotReadyStr", "EFEM Is Not Ready");
                    LogService.Error(str, "EFEM");
                    Utils.InvokeOnUIThread(() => EFEMInitMessage = str);
                    return;
                }

                str = Utils.TryFindResource("StartInitEFEMStr", "Start To Init EFEM");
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

            #region motion
            var motionTask = Task.Run(() =>
            {
                MotionInitMessage = "Motion Init";
                IsMotionInitOK = false;
                if (GlobalData.CommonConfig.ACSEnable)
                {
                    GlobalData.MotionParams = BaseDBService<MotionParam>.Instance!.AsQueryable().ToList();
                    GlobalData.AxisInfos = BaseDBService<AxisInfo>.Instance!.AsQueryable().ToList();
                    var motion = NavService.Services?.GetRequiredService<IMotionService>();
                    if (!motion!.Connect("10.0.0.100"))
                    {
                        LogService.Error("ACS Connected Failed", "ACS");
                        return;
                    }
                    //var tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eStageAxis.Stage_X.toString());
                    //if (tmp == null)
                    //{
                    //    LogService.Error("Can not find axis Stage_X infomation");
                    //    return;
                    //}
                    //var axisX = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);


                    //tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eStageAxis.Stage_Y.toString());
                    //if (tmp == null)
                    //{
                    //    LogService.Error("Can not find axis Stage_Y infomation");
                    //    return;
                    //}

                    //var axisY1 = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);

                    //tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eStageAxis.Stage_Y2.toString());
                    //if (tmp == null)
                    //{
                    //    LogService.Error("Can not find axis Stage_Y infomation");
                    //    return;
                    //}
                    //var axisY2 = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);

                    //tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eStageAxis.Stage_Z.toString());
                    //if (tmp == null)
                    //{
                    //    LogService.Error("Can not find axis Stage_Z infomation");
                    //    return;
                    //}

                    //var axisZ = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);

                    //tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eStageAxis.Stage_R.toString());
                    //if (tmp == null)
                    //{
                    //    LogService.Error("Can not find axis Stage_R infomation");
                    //    return;
                    //}

                    //var axisR = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);
                    motion.SetAllAxises();

                    var para = GlobalData.MotionParams.FirstOrDefault(m => m.AxisName == eAxisName.Stage_X.toString() && m.Type == eType.HIGH.toString());
                    if (para == null)
                    {
                        LogService.Error("Can not find axis Stage_X parameter");
                        return;
                    }
                    motion!.AxisX!.SetParam(para);
                    para = GlobalData.MotionParams.FirstOrDefault(m => m.AxisName == eAxisName.Stage_Y.toString() && m.Type == eType.HIGH.toString());
                    if (para == null)
                    {
                        LogService.Error("Can not find axis Stage_Y parameter");
                        return;
                    }
                    motion!.AxisY!.SetParam(para);
                    motion!.AxisY2!.SetParam(para);
                    para = GlobalData.MotionParams.FirstOrDefault(m => m.AxisName == eAxisName.Stage_Z.toString() && m.Type == eType.HIGH.toString());
                    if (para == null)
                    {
                        LogService.Error("Can not find axis Stage_Z parameter");
                        return;
                    }
                    motion!.AxisZ!.SetParam(para);
                    para = GlobalData.MotionParams.FirstOrDefault(m => m.AxisName == eAxisName.Stage_R.toString() && m.Type == eType.HIGH.toString());
                    if (para == null)
                    {
                        LogService.Error("Can not find axis Stage_R parameter");
                        return;
                    }
                    motion!.AxisR!.SetParam(para);
                }
                MotionInitMessage = "Motion Init Succeed";
                IsMotionInitOK = true;
            });
            #endregion

            #region Camera

            var cameraTask = Task.Run(() =>
            {
                CameraInitMessage = "Camera Init";

                IsCameraInitOK = true;
                CameraInitMessage = "Camera Init Succeed";
            });

            #endregion

            #region RedTurret
            var redTurretTask = Task.Run(() =>
            {
                RedTurretInitMessage = "Red Turret Init";

                ITurretService? turret = null;
                if (GlobalData.CommonConfig.RedSwitcherEnable)
                {
                    turret = NavService.Services?.GetRequiredService<ITurretService>();
                    IsRedTurretInitOK = turret!.Connect(CameraType.RedLightCamera);
                }
                else
                {
                    IsRedTurretInitOK = true;
                }
                RedTurretInitMessage = IsRedTurretInitOK ? "Red Turret Init Succeed" : "Red Turret Init Fail";
            });

            #endregion
            #region WhiteTurret
            var whiteTurretTask = Task.Run(() =>
            {
                WhiteTurretInitMessage = "White Turret Init";
                ITurretService? turret = null;
                if (GlobalData.CommonConfig.WhiteSwitcherEnable)
                {
                    turret = NavService.Services?.GetRequiredService<ITurretService>();
                    IsWhiteTurretInitOK = turret!.Connect(CameraType.WhiteLightCamera);
                }
                else
                {
                    IsWhiteTurretInitOK = true;
                }
                WhiteTurretInitMessage = IsWhiteTurretInitOK ? "White Turret Init Succeed" : "White Turret Init Fail";
            });

            #endregion

            #region Sensor
            var sensorTask = Task.Run(() =>
            {
                SensorInitMessage = "Sensor Init";
                if (GlobalData.CommonConfig.STILSensorEnable)
                {
                    var sensor = NavService.Services?.GetRequiredService<IHeightMeasureSensorService>();
                    IsSensorInitOK = sensor!.Connect("192.168.81.150");
                }
                else
                {
                    IsSensorInitOK = true;
                }

                SensorInitMessage = "Sensor Init Succeed";
            });

            #endregion


            Task.WhenAll(efemTask, motionTask, redTurretTask, whiteTurretTask, sensorTask).ContinueWith(t =>
            {
                Task.Delay(1000).Wait();
                if (IsEFEMInitOK && IsMotionInitOK && IsCameraInitOK && IsRedTurretInitOK && IsWhiteTurretInitOK && IsSensorInitOK)
                {
                    GlobalData.IsAllInitOK = true;
                    Utils.InvokeOnUIThread(() =>
                    {
                        window.DialogResult = true;
                        window.Close();
                    });
                }
                Utils.InvokeOnUIThread(() =>
                {
                    IsBusy = false;
                });


            });
        }
    }
}
