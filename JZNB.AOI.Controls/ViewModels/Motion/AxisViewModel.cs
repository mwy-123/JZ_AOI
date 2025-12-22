using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Ocl;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Motion;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Motion;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Motion;
using LiveCharts.Wpf;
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
        bool _isProcessing = false;
        private DispatcherTimer? _timer;

        public ACSAxisState AxisStateX { get; set; }
        public ACSAxisState AxisStateY { get; set; }
        public ACSAxisState AxisStateZ { get; set; }
        public ACSAxisState AxisStateR { get; set; }

        IMotionService motion;
        #endregion

        public AxisViewModel(IMotionService iMotion)
        {
            this.motion = iMotion;
            AxisStateX = new ACSAxisState();
            AxisStateY = new ACSAxisState();
            AxisStateZ = new ACSAxisState();
            AxisStateR = new ACSAxisState();
            
            InitializeTimer();
        }
        private void InitializeTimer()
        {
            _timer = new DispatcherTimer
            {
                // 设置时间间隔为50ms
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }
        /// <summary>
        /// io扫描定时器
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void Timer_Tick(object sender, EventArgs e)
        {
            if (_isProcessing)
                return;

            _isProcessing = true;
            try
            {
                await Task.Run(() =>
                {
                    ReadAxisMonitorInfo();
                });

            }
            finally
            {
                _isProcessing = false;
            }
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
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected)
            {
                _timer!.Stop();
                return;
            }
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
            AxisStateZ.AxisAlarm = (0x0040 & ret) > 0;
            ret = motion.AxisR!.GetAxisState();
            AxisStateR.AxisServo = (0x0002 & ret) > 0;
            AxisStateR.AxisArrive = (0x0008 & ret) > 0;
            AxisStateR.AxisMEL = (0x0010 & ret) > 0;
            AxisStateR.AxisPEL = (0x0020 & ret) > 0;
            AxisStateR.AxisAlarm = (0x0040 & ret) > 0;

        }
        [RelayCommand]
        private void Servo(string axisName)
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;
            if (axisName switch
            {
                "X" => motion.AxisX!.EnableServo(!AxisStateX.AxisServo),
                "Y" => motion.AxisY!.EnableServo(!AxisStateY.AxisServo),
                "Z" => motion.AxisZ!.EnableServo(!AxisStateZ.AxisServo),
                "R" => motion.AxisR!.EnableServo(!AxisStateR.AxisServo),
                _ => false
            })
            {
                LogService.Info($"Aixs {axisName} servo success!");
            }
            else
                LogService.Info($"Aixs {axisName} servo fail!");

        }
        [RelayCommand]
        private void AxisHome(string axisName)
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;

            Task.Run(() =>
            {
                if (axisName switch
                {
                    "X" => motion.AxisX!.Home(),
                    "Y" => motion.AxisY!.Home(),
                    "Z" => motion.AxisZ!.Home(),
                    "R" => motion.AxisR!.Home(),
                    _ => false
                })
                {
                    LogService.Info($"Aixs {axisName} home fail!");
                }
            });

        }
        [RelayCommand]
        private void SetSpeed(string type)
        {
            if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;
            MotionParam? info = GlobalData.MotionParams.FirstOrDefault(a => a.AxisName == eAxisName.X.ToString() && a.Type == type);
            if (info == null)
                info = new MotionParam();
            motion.AxisX!.SetParam(info);

            info = GlobalData.MotionParams.FirstOrDefault(a => a.AxisName == eAxisName.Y.ToString() && a.Type == type);
            if (info == null)
                info = new MotionParam();
            motion.AxisY!.SetParam(info);

            info = GlobalData.MotionParams.FirstOrDefault(a => a.AxisName == eAxisName.Z.ToString() && a.Type == type);
            if (info == null)
                info = new MotionParam();
            motion.AxisZ!.SetParam(info);

            info = GlobalData.MotionParams.FirstOrDefault(a => a.AxisName == eAxisName.R.ToString() && a.Type == type);
            if (info == null)
                info = new MotionParam();
            motion.AxisR!.SetParam(info);

        }


    }
}
