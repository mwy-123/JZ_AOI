using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Motion;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class TTVAxisStateViewModel : ViewModelBase
    {
        #region 变量
        private string logModule = "AxisViewModel";
        private bool isTask = false;

        public ACSAxisState AxisStateX { get; set; }
       
        public ACSAxisState AxisStateR { get; set; }

        IMotionService motion;

        [ObservableProperty]
        private bool allEnableState;

        #endregion

        public TTVAxisStateViewModel(IMotionService iMotion)
        {
            this.motion = iMotion;
            AxisStateX = new ACSAxisState { AxisName = eAxisName.Stage_X.ToString() };
            AxisStateR = new ACSAxisState { AxisName = eAxisName.Stage_R.ToString() };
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
        private void Servo(string axisName)
        {
            Task.Run(() =>
            {
                try
                {
                    if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;
                    if (axisName switch
                    {
                        "Stage_X" => motion.AxisX!.EnableServo(!AxisStateX.AxisServo),
                      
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
        private void AxisHome(string axisName)
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;

            Task.Run(() =>
            {
                if (axisName switch
                {
                    "Stage_X" => motion.AxisX!.Home(),
                   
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
        private void FaultClear(string axisName)
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;

            Task.Run(() =>
            {
                if (axisName switch
                {
                    "Stage_X" => motion.AxisX!.FaultClear(),
                   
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
        private void AllEnable()
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;
            Task.Run(() =>
            {
                Servo(eAxisName.Stage_X.ToString());
                
                Servo(eAxisName.Stage_R.ToString());
            });
        }
        [RelayCommand]
        private void AllHome()
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;

            Task.Run(() =>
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
                        AllEnableState = AxisStateX.AxisServo && AxisStateR.AxisServo;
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
