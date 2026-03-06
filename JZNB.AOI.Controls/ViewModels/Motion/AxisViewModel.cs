using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Ocl;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Motion;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Motion;
using JZNB.AOI.Globals.Turret;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Motion;
using LiveCharts.Wpf;
using MaterialDesignColors;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class AxisViewModel : ViewModelBase
    {


        #region 变量
        private string logModule = "AxisViewModel";
        private bool isTask = false;

        public ACSAxisState AxisStateX { get; set; }
        public ACSAxisState AxisStateY { get; set; }
        public ACSAxisState AxisStateZ { get; set; }
        public ACSAxisState AxisStateR { get; set; }

        IMotionService motion;

        [ObservableProperty]
        private bool allEnableState;

        #endregion

        public AxisViewModel(IMotionService iMotion)
        {
            this.motion = iMotion;
            AxisStateX = new ACSAxisState { AxisName = eAxisName.Stage_X.ToString() };
            AxisStateY = new ACSAxisState { AxisName = eAxisName.Stage_Y.ToString() };
            AxisStateZ = new ACSAxisState { AxisName = eAxisName.Stage_Z.ToString() };
            AxisStateR = new ACSAxisState { AxisName = eAxisName.Stage_R.ToString() };
        }

        private MotionAxis GetAxis(int axisNumber)
        {
            switch (axisNumber)
            {
                case 0:
                    return motion!.AxisX!;
                case 1:
                    return motion!.AxisY!;
                case 2:
                    return motion!.AxisZ!;
                case 3:
                    return motion!.AxisR!;
                default:
                    return motion!.AxisX!;

            }
        }

        private void ReadAxisMonitorInfo()
        {
            try
            {
                if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected)
                    return;

                long ret = motion.AxisX!.GetAxisState();
                AxisStateX.AxisServo = (0x0002 & ret) > 0;
                AxisStateX.AxisArrive = (0x0008 & ret) > 0;
                AxisStateX.AxisMEL = (0x0010 & ret) > 0;
                AxisStateX.AxisPEL = (0x0020 & ret) > 0;
                AxisStateX.AxisAlarm = (0x0040 & ret) > 0;
                ret = motion.AxisY!.GetAxisState();
                AxisStateY.AxisServo = (0x0002 & ret) > 0;
                AxisStateY.AxisArrive = (0x0008 & ret) > 0;
                AxisStateY.AxisMEL = (0x0010 & ret) > 0;
                AxisStateY.AxisPEL = (0x0020 & ret) > 0;
                AxisStateY.AxisAlarm = (0x0040 & ret) > 0;
                ret = motion.AxisZ!.GetAxisState();
                AxisStateZ.AxisServo = (0x0002 & ret) > 0;
                AxisStateZ.AxisArrive = (0x0008 & ret) > 0;
                AxisStateZ.AxisMEL = (0x0010 & ret) > 0;
                AxisStateZ.AxisPEL = (0x0020 & ret) > 0;
                AxisStateZ.AxisAlarm = false/* (0x0040 & ret) > 0*/;
                ret = motion.AxisR!.GetAxisState();
                AxisStateR.AxisServo = (0x0002 & ret) > 0;
                AxisStateR.AxisArrive = (0x0008 & ret) > 0;
                AxisStateR.AxisMEL = (0x0010 & ret) > 0;
                AxisStateR.AxisPEL = (0x0020 & ret) > 0;
                AxisStateR.AxisAlarm = (0x0040 & ret) > 0;
            }
            catch (Exception)
            {
                throw;
            }
        }
        [RelayCommand]
        private async Task Servo(string axisName)
        {
           await Task.Run(() =>
            {
                try
                {
                    if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;
                    if (axisName switch
                    {
                        "Stage_X" => motion.AxisX!.EnableServo(!AxisStateX.AxisServo),
                        "Stage_Y" => motion.AxisY!.EnableServo(!AxisStateY.AxisServo),
                        "Stage_Z" => motion.AxisZ!.EnableServo(!AxisStateZ.AxisServo, 3000),
                        "Stage_R" => motion.AxisR!.EnableServo(!AxisStateR.AxisServo),
                        _ => false
                    })
                    {
                        LogService.Info($"Aixs {axisName} servo success!", logModule);
                    }
                    else
                        LogService.Warn($"Aixs {axisName} servo fail!", logModule);
                }
                catch (Exception ex)
                {
                    LogService.Warn($"Aixs servo fail!" + ex.Message, logModule);
                }
            });
        }
        [RelayCommand]
        private async Task AxisHome(string axisName)
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;

           await Task.Run(() =>
            {
                if (axisName switch
                {
                    "Stage_X" => motion.AxisX!.Home(),
                    "Stage_Y" => motion.AxisY!.Home(),
                    "Stage_Z" => motion.AxisZ!.Home(),
                    "Stage_R" => motion.AxisR!.Home(),
                    _ => false
                })
                {
                    LogService.Info($"Aixs {axisName} home success!", logModule);
                }
                else
                    LogService.Warn($"Aixs {axisName} home fail!", logModule);
            });

        }
        [RelayCommand]
        private void SetSpeed(string type)
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;
            MotionParam? info = GlobalData.MotionParams.FirstOrDefault(a => a.AxisName == eAxisName.Stage_X.ToString() && a.Type == type);
            if (info == null)
                info = new MotionParam();
            motion.AxisX!.SetParam(info);

            info = GlobalData.MotionParams.FirstOrDefault(a => a.AxisName == eAxisName.Stage_Y.ToString() && a.Type == type);
            if (info == null)
                info = new MotionParam();
            motion.AxisY!.SetParam(info);

            info = GlobalData.MotionParams.FirstOrDefault(a => a.AxisName == eAxisName.Stage_Z.ToString() && a.Type == type);
            if (info == null)
                info = new MotionParam();
            motion.AxisZ!.SetParam(info);

            info = GlobalData.MotionParams.FirstOrDefault(a => a.AxisName == eAxisName.Stage_R.ToString() && a.Type == type);
            if (info == null)
                info = new MotionParam();
            motion.AxisR!.SetParam(info);

        }
        [RelayCommand]
        private async Task FaultClear(string axisName)
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;

           await Task.Run(() =>
            {
                if (axisName switch
                {
                    "Stage_X" => motion.AxisX!.FaultClear(),
                    "Stage_Y" => motion.AxisY!.FaultClear(),
                    "Stage_Z" => motion.AxisZ!.FaultClear(),
                    "Stage_R" => motion.AxisR!.FaultClear(),
                    _ => false
                })
                {
                    LogService.Info($"Aixs {axisName} FaultClear success!", logModule);
                }
                else
                    LogService.Warn($"Aixs {axisName} FaultClear fail!", logModule);
            });
        }
        [RelayCommand]
        private async Task AllEnable()
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;
            await Task.Run(() =>
            {
                Servo(eAxisName.Stage_X.ToString());
                Servo(eAxisName.Stage_Y.ToString());
                Servo(eAxisName.Stage_Z.ToString());
                Servo(eAxisName.Stage_R.ToString());
            });
        }
        [RelayCommand]
        private async Task AllHome()
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;

            await Task.Run(() =>
            {
                if (motion.HomeAllAxises())
                    LogService.Info($"All Aixs home success!", logModule);
                else
                    LogService.Warn($"All Aixs home fail!", logModule);
            });
        }


        [RelayCommand]
        public void Unloaded()
        {
            isTask = false;
        }
        [RelayCommand]
        public void Load()
        {
            try
            {
                if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected || isTask) return;
                isTask = true;
                Task.Run(() =>
                {
                    while (isTask)
                    {
                        ReadAxisMonitorInfo();
                        AllEnableState = AxisStateX.AxisServo && AxisStateY.AxisServo && AxisStateZ.AxisServo && AxisStateR.AxisServo;
                        Thread.Sleep(50);
                    }
                });
            }
            catch (Exception ex)
            {
                isTask = false;
                LogService.Info($"ReadAxisMonitorInfo  fail!", logModule);
            }
        }

    }
}
