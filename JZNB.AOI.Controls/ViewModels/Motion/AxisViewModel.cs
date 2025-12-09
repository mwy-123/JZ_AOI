using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Ocl;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Motion;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Motion;
using LiveCharts.Wpf;
using PHAI.SEMI.AOI.DAL;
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

        private readonly BaseDBService<MotionParam>? _motionInfoDb;

        Dictionary<string, int> AxisNum = new Dictionary<string, int>();

        /// <summary>
        /// 运动模式选择
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<bool> _IsMoveMode;



        /// <summary>
        /// 使能
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxServo = new ObservableCollection<string>();

        /// <summary>
        /// 轴当前位置
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<double> _AxCurPos = new ObservableCollection<double>();

        /// <summary>
        /// 轴报警
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxAlarm = new ObservableCollection<string>();

        /// <summary>
        /// 正限位信号
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxPEL = new ObservableCollection<string>();
        /// <summary>
        /// 负限位信号
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxMEL = new ObservableCollection<string>();
        /// <summary>
        /// 在运行
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxProRun = new ObservableCollection<string>();

        /// <summary>
        /// 到达
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxArrive = new ObservableCollection<string>();

        /// <summary>
        /// 移动位置
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<double> _Pos = new ObservableCollection<double>();

        /// <summary>
        /// 上下使能
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _BtnAxServo = new ObservableCollection<string>();


        private string onColor = "#FF0AEF38";
        private string OffColor = "Gray";


        IMotionService motion;
        #endregion

        public AxisViewModel(IMotionService iMotion)
        {
            this.motion = iMotion;
            motion.Connect("", 0);
            IsMoveMode = new ObservableCollection<bool>() { false, true, false };
            AxisNum.Add("X", 0);
            AxisNum.Add("Y", 1);
            AxisNum.Add("Z", 2);
            AxisNum.Add("T", 3);
            for (int i = 0; i < 4; i++)
            {
                AxServo.Add(OffColor);
                AxCurPos.Add(0);
                AxAlarm.Add(OffColor);
                AxPEL.Add(OffColor);
                AxMEL.Add(OffColor);
                AxProRun.Add(OffColor);
                AxArrive.Add(OffColor);
                BtnAxServo.Add("sev on");
                Pos.Add(1);
            }
            MotionParam? high = GlobalData.MotionParams.FirstOrDefault(e => e.Type == eType.HIGH.ToString() && e.AxisName == eAxisName.X.ToString());

            motion!.AxisX!.SetParam(high);
            motion!.AxisY!.SetParam(high);
            motion!.AxisZ!.SetParam(high);
            motion!.AxisR!.SetParam(high);

            //motion.SetAxisParam();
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
            foreach (var axisNum in AxisNum.Values)
            {
                
                long ret = GetAxis(axisNum).GetAxisState();
                AxAlarm[axisNum] = (0x0040 & ret) > 0 ? onColor : OffColor;
                AxPEL[axisNum] = (0x0020 & ret) > 0 ? onColor : OffColor;
                AxMEL[axisNum] = (0x0010 & ret) > 0 ? onColor : OffColor;
                AxProRun[axisNum] = (0x0001 & ret) > 0 ? onColor : OffColor;
                AxArrive[axisNum] = (0x0008 & ret) > 0 ? onColor : OffColor;
                AxServo[axisNum] = (0x0002 & ret) > 0 ? onColor : OffColor;
            }
        }
        [RelayCommand]
        private void Servo(string axisName)
        {
            int nAxin = AxisNum[axisName];
            var axis = GetAxis(nAxin);

            if (motion != null)
            {
                if (!axis.CheckServoEnable())
                {
                    axis.EnableServo(true);
                    AxServo[nAxin] = "svo off";
                }
                else
                {
                    axis.EnableServo(false);
                    AxServo[nAxin] = "svo on";
                }
            }
        }
        [RelayCommand]
        private void AxisHome(string axisName)
        {
            int nAxin = AxisNum[axisName];
            var axis = GetAxis(nAxin);
            if (motion != null)
            {
                axis.Home();
            }
        }
        [RelayCommand]
        private void SetSpeed(string type)
        {
           

            //foreach (var num in AxisNum)
            //{
            //    var axis = GetAxis(num);
            //    MotionInfo? info = GlobalData.MotionInfos.FirstOrDefault(a => a.AxisName == axis.Key && a.Type == type);
            //    if (info == null)
            //        info = new MotionInfo();
            //    motion.SetAxisParam(axis.Value, info);
            //}
        }
        

    }
}
