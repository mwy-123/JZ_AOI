using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Motion;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Windows.Threading;
using static Emgu.Util.Platform;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class SingleAxisViewModel : ViewModelBase
    {
        private bool _isProcessing;
        private DispatcherTimer? _timer;
        /// <summary>
        /// 运动模式选择
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<bool> _IsMoveMode;

        /// <summary>
        /// 运动单位集合
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _Unit;

        /// <summary>
        /// 运动位置集合
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _Pos;
        /// <summary>
        /// 当前选择单位
        /// </summary>
        [ObservableProperty]
        public string _SelectedUnit = "mm";

        /// <summary>
        /// 选择位置
        /// </summary>
        [ObservableProperty]
        public string _SelectedPos = "1";

        public double dbMovePos = 1;
        /// <summary>
        /// 轴当前位置
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<double> _AxCurPos;

        IMotionService motion;
        public SingleAxisViewModel(IMotionService motion)
        {
            this.motion = motion;
            Unit = new ObservableCollection<string>() { "um", "mm", "cm" };
            Pos = new ObservableCollection<string>() { "0.01", "0.1", "0.5", "1", "3", "5", "10", "50", "100" };
            IsMoveMode = new ObservableCollection<bool>() { false, true, false };
            AxCurPos = new ObservableCollection<double>() { 0, 0, 0, 0 };
            InitializeTimer();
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

        /// <summary>
        /// 轴移动,可选择绝对、相对、
        /// </summary>
        /// <param name="nIndex">轴号</param>
        /// <param name="bPositive">方向 true正  false负</param>
        [RelayCommand]
        public void SingAxisMove(string strAxis)
        {
            if (IsMoveMode[0])
                return;
            try
            {
                Task.Run(() =>
                {

                    int nAxis = Convert.ToInt32(strAxis[0].ToString());
                    var axis = GetAxis(nAxis);
                    bool axisDir = strAxis[1].ToString() == "+" ? true : false;//true为正方向

                    double dbPos = Convert.ToDouble(SelectedPos);

                    dbMovePos = SelectedUnit switch
                    {
                        "um" => dbPos / 1000,
                        "mm" => dbPos,
                        "cm" => dbPos * 10,
                        _ => dbPos
                    };

                    if (motion != null)
                    {
                        if (IsMoveMode[1] == true)
                        {
                            double pos = axisDir ? dbMovePos : dbMovePos * (-1);
                            axis.MoveRelative(pos);
                        }
                        else if (IsMoveMode[2] == true)
                        {
                            axis.MoveAbsolute(dbMovePos);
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
                int nAxis = Convert.ToInt32(strAxis[0].ToString());
                var axis = GetAxis(nAxis);
                bool axisDir = strAxis[1].ToString() == "+" ? true : false;//true为正方向

                if (motion != null)
                {
                    if (bIsStart)
                    {
                        axis.MoveJog(axisDir);
                    }
                    else
                    {
                        axis.Stop();
                    }
                }
            });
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
          
                AxCurPos[0] = Math.Round(motion.AxisX!.GetPosition(), 3);
                AxCurPos[1] = Math.Round(motion.AxisY!.GetPosition(), 3);
                AxCurPos[2] = Math.Round(motion.AxisZ!.GetPosition(), 3);
                AxCurPos[3] = Math.Round(motion.AxisR!.GetPosition(), 3);

        }
        /// <summary>
        /// 停止所有轴
        /// </summary>
        /// <param name="strAxis"></param>
        [RelayCommand]
        private void AxisStop(string strAxis)
        {
            motion.AxisX!.Stop();
            motion.AxisY!.Stop();
            motion.AxisZ!.Stop();
            motion.AxisR!.Stop();
        }

    }
}
