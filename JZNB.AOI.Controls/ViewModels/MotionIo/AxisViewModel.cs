using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Model.MotionIo;
using JZNB.AOI.MotionIo.Motion;
using JZNB.AOI.MotionIo.Motion.ACS;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.MotionIo;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using static JZNB.AOI.MotionIo.Motion.MotionMgr;

namespace JZNB.AOI.Controls.ViewModels.AxisIo
{
    public partial class AxisViewModel : ViewModelBase
    {
        #region 变量
        bool _isProcessing = false;
        private DispatcherTimer _timer;

        Dictionary<string, int> AxisNum = new Dictionary<string, int>();

        /// <summary>
        /// 运动模式选择
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<bool> _IsMoveMode;

        [ObservableProperty]
        public AxisParams _AxisParam;

        [ObservableProperty]
        public AxisMonitorInfo _AxisInfo;

        [ObservableProperty]
        public ObservableCollection<string> _AxServo;

        IMotionService motion;
        #endregion

        public AxisViewModel(IMotionService iMotion)
        {
            this.motion = iMotion;
            IsMoveMode = new ObservableCollection<bool>() { false, true, false };
            AxisNum.Add("X", 0);
            AxisNum.Add("Y", 1);
            AxisNum.Add("Z", 2);
            AxisNum.Add("T", 3);
            AxisParam = new AxisParams
            {
                Speed = new double[] { 10, 10, 10, 10 },
                Pos = new double[] { 1, 1, 1, 1 }
            };
            AxServo = new ObservableCollection<string>();
            for (int i = 0; i < 4; i++)
            {
                AxServo.Add("svo on");
            }
            _AxisInfo = new AxisMonitorInfo();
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

        private void ReadAxisMonitorInfo()
        {
            foreach (var axisNum in AxisNum)
            {
                //if (motion == null)
                //{
                //    _timer.Stop();
                //    return;
                //}
                //Enum.TryParse<EnumAxis>(axisNum.Key, out EnumAxis axis);

                IMotion motionCard = MotionMgr.Instance.GetMotionCard(axisNum.Value);
                if (motionCard == null)
                {
                    _timer.Stop();
                    return;
                }
                ACSMotion acs = motionCard as ACSMotion;
                int i = axisNum.Value;
                acs.RefreshAxisStatus();
                _AxisInfo.AxCurPos[i] = acs.GetAxisEncPos();
                _AxisInfo.AxAlarm[i] = acs.ServoAlarm ? "#FF0AEF38" : "Gray";
                _AxisInfo.AxPEL[i] = acs.IsAxisPL ? "#FF0AEF38" : "Gray";
                _AxisInfo.AxMEL[i] = acs.IsAxisNL ? "#FF0AEF38" : "Gray";
                _AxisInfo.AxORG[i] = false ? "#FF0AEF38" : "Gray";
                _AxisInfo.AxEMG[i] = false ? "#FF0AEF38" : "Gray";
                _AxisInfo.AxHome[i] = true ? "#FF0AEF38" : "Gray";
                _AxisInfo.AxArrive[i] = acs.IsInPos ? "#FF0AEF38" : "Gray";
                _AxisInfo.AxServo[i] = acs.IsServoEnable ? "#FF0AEF38" : "Gray";
            }
        }
        /// <summary>
        /// 轴移动,可选择绝对、相对、
        /// </summary>
        /// <param name="nIndex">轴号</param>
        /// <param name="bPositive">方向 true正  false负</param>
        [RelayCommand]
        public void SingAxisMove(string strAxis)
        {
            if (IsMoveMode[0])
            {
                return;
            }
            if (MessageBoxResult.No == MessageBox.Show("请确认轴运动是否安全？", "提示", MessageBoxButton.YesNo, MessageBoxImage.Warning))
                return;

            try
            {
                Task.Run(() =>
                {
                    string axisName = strAxis[0].ToString();//轴名
                    bool axisDir = strAxis[1].ToString() == "+" ? true : false;//true为正方向

                    int nAxin = AxisNum[axisName];

                    //MotionMgr.GetHandler().SetVelocity(nAxin, mAxisParams.Speed[nAxin]);
                    if (motion != null && Enum.TryParse<EnumAxis>(axisName, out EnumAxis axis))
                    {

                        if (IsMoveMode[1] == true)
                        {
                            double pos = axisDir ? AxisParam.Pos[nAxin] : AxisParam.Pos[nAxin] * (-1);
                            motion.MoveRelative(axis, pos, AxisParam.Speed[nAxin]);
                        }
                        else if (IsMoveMode[2] == true)
                        {
                            motion.MoveAbsolute(axis, AxisParam.Pos[nAxin], AxisParam.Speed[nAxin]);
                        }
                    }
                });
            }
            catch (Exception)
            {
                throw;
            }
        }

        /// <summary>
        /// Jog运动模式
        /// </summary>
        /// <param name="strAxis"></param>
        [RelayCommand]
        public void SingAxisJogStop(string strAxis)
        {
            SingAxisJog(strAxis, false);
        }
        [RelayCommand]
        public void SingAxisJogStart(string strAxis)
        {
            SingAxisJog(strAxis, true);
        }
        public void SingAxisJog(string strAxis, bool bIsStart)
        {
            if (!IsMoveMode[0])
                return;
            Task.Run(() =>
            {
                string axisName = strAxis[0].ToString();//轴名
                bool axisDir = strAxis[1].ToString() == "+" ? true : false;//true为正方向

                int nAxin = AxisNum[axisName];
                
                //MotionMgr.GetHandler().SetVelocity(nAxin, mAxisParams.Speed[nAxin]);
                if (motion != null && Enum.TryParse<EnumAxis>(axisName, out EnumAxis axis))
                {
                    if (bIsStart)
                    {
                        double speed = axisDir ? AxisParam.Speed[nAxin] : AxisParam.Speed[nAxin] * (-1);
                        motion.Jog(axis,speed);
                    }
                    else
                    {
                        motion.Stop(axis);
                    }

                }
            });
        }

        [RelayCommand]
        private void Servo(string axisName)
        {
            int nAxin = AxisNum[axisName];
           
            if (motion != null&& Enum.TryParse<EnumAxis>(axisName, out EnumAxis axis))
            {
                if (true/*MotionMgr.GetHandler().CheckServoEnable(nAxin)*/)
                {
                    motion.Enable(axis,true);
                    AxServo[nAxin] = "svo on";
                }
                else
                {
                    motion.Enable(axis,true);
                    AxServo[nAxin] = "svo off";
                }
            }
        }
        [RelayCommand]
        private void AxisHome(string axisName)
        {
            int nAxin = AxisNum[axisName];
            
            if (motion != null&& Enum.TryParse<EnumAxis>(axisName, out EnumAxis axis))
            {
                motion.Home(axis);
            }
        }
        [RelayCommand]
        private void AxisClearError(string axis)
        {
            //StationBase sta = StationManager.GetInstance().GetStation(strStationName);

            //if (sta != null)
            //{
            //    int nStartIndex = Array.IndexOf(sta.strAxisName, axis);
            //    int nAxisNo = sta.GetAxisNo(nStartIndex);
            //    if (nAxisNo > 0)
            //    {
            //        MotionManager.GetInstance().ClearError(nAxisNo);
            //    }
            //}
        }
        [RelayCommand]
        private void AxisStop(string strAxis)
        {
            foreach (var item in AxisNum.Keys)
            {
                if (motion != null&&Enum.TryParse<EnumAxis>(item, out EnumAxis axis))
                {
                    motion.Stop(axis);
                }
            }
        }

    }
}
