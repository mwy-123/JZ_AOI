using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Motion;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Windows;
using System.Windows.Threading;
using static Emgu.Util.Platform;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class SingleAxisViewModel : ViewModelBase
    {

        private bool isTask = false;

        /// <summary>
        /// JOG运动模式选择
        /// </summary>
        [ObservableProperty]
        private bool isJogMode = false;
        /// <summary>
        /// 相对运动模式选择
        /// </summary>
        [ObservableProperty]
        private bool isRelativeMode = true;
        /// <summary>
        /// 绝对运动模式选择
        /// </summary>
        [ObservableProperty]
        private bool isAbsoluteMode = false;


        /// <summary>
        /// 运动单位集合
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string> _Unit;

        /// <summary>
        /// 运动位置集合
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string> _Pos;

        /// <summary>
        /// 当前选择单位
        /// </summary>
        [ObservableProperty]
        private string selectedUnit = "mm";

        /// <summary>
        /// 当选择位置
        /// </summary>
        [ObservableProperty]
        private string selectedPos = "1";

        /// <summary>
        /// x轴当前位置
        /// </summary>
        [ObservableProperty]
        private double axisCurPosX;
        /// <summary>
        /// Y轴当前位置
        /// </summary>
        [ObservableProperty]
        private double axisCurPosY;
        /// <summary>
        /// Y2轴当前位置
        /// </summary>
        [ObservableProperty]
        private double axisCurPosY2;
        /// <summary>
        /// Z轴当前位置
        /// </summary>
        [ObservableProperty]
        private double axisCurPosZ;
        /// <summary>
        /// R轴当前位置
        /// </summary>
        [ObservableProperty]
        private double axisCurPosR;

        IMotionService motion;
        MotionSafetyController? motionSafety;


        public SingleAxisViewModel(IMotionService motion, MotionSafetyController motionSafety)
        {
            this.motion = motion;
            this.motionSafety = motionSafety;
            Unit = new ObservableCollection<string>() { "um", "mm", "°" };
            Pos = new ObservableCollection<string>() { "0.01", "0.1", "0.5", "1", "3", "5", "10", "50", "100" };
        }


        private MotionAxis GetAxis(string axisName)
        {
            eAxisName axis = (eAxisName)Enum.Parse(typeof(eAxisName), axisName);
            switch (axis)
            {
                case eAxisName.Stage_X:
                    return motion!.AxisX!;
                case eAxisName.Stage_Y:
                    return motion!.AxisY!;
                case eAxisName.Stage_Z:
                    return motion!.AxisZ!;
                case eAxisName.Stage_R:
                    return motion!.AxisR!;
                default:
                    return motion!.AxisX!;

            }
        }

        /// <summary>
        /// 轴移动,可选择绝对、相对、
        /// </summary>
        [RelayCommand]
        public void SingAxisMove(string strAxis)
        {
            if (motion == null || IsJogMode || !motion.IsConnected || !GlobalData.CommonConfig.ACSEnable)
                return;

            try
            {
                Task.Run(() =>
                {

                    string nAxis = "Stage_" + strAxis[0].ToString();

                    if (nAxis == eAxisName.Stage_R.ToString())
                    {
                        SelectedUnit = "°";
                    }
                    else if (SelectedUnit == "°" && nAxis != eAxisName.Stage_R.ToString())
                    {
                        SelectedUnit = "um";
                    }
                    var axis = GetAxis(nAxis);
                    if (!axis.CheckServoEnable())
                    {
                        axis.EnableServo(true);
                    }
                    bool axisDir = strAxis[1].ToString() == "+" ? true : false;//true为正方向

                    if (!Double.TryParse(SelectedPos, out double dbpos))
                    {
                        MessageBox.Show("输入的移动距离异常，请重新输入", "警告", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    double dbMovePos = SelectedUnit switch
                    {
                        "um" => dbpos / 1000,
                        "mm" => dbpos,
                        "°" => dbpos,
                        _ => dbpos
                    };



                    if (IsRelativeMode)
                    {
                        if (!motionSafety!.CheckTopPinCylinder(dbMovePos))
                        {
                            return;
                        }
                        double pos = axisDir ? dbMovePos : dbMovePos * (-1);
                        pos = double.NaN;
                        axis.MoveRelative(pos);
                    }
                    else if (IsAbsoluteMode)
                    {
                        if (!motionSafety!.CheckTopPinCylinder())
                            return;

                        axis.MoveAbsolute(dbMovePos);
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
            if (!IsJogMode || motion == null || !motion.IsConnected || !GlobalData.CommonConfig.ACSEnable)
                return;
            if (!motionSafety!.CheckTopPinCylinder())
            {
                return;
            }
            Task.Run(() =>
            {
                string nAxis = "Stage_" + strAxis[0].ToString();
                var axis = GetAxis(nAxis);
                if (!axis.CheckServoEnable())
                {
                    axis.EnableServo(true);
                }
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

        private void ReadAxisMonitorInfo()
        {
            if (motion == null || !motion.IsConnected || !GlobalData.CommonConfig.ACSEnable)
                return;

            AxisCurPosX = Math.Round(motion.AxisX!.GetPosition(), 5);

            AxisCurPosY = Math.Round(motion.AxisY!.GetPosition(), 5);
            AxisCurPosY2 = Math.Round(motion.AxisY2!.GetPosition(), 5);

            AxisCurPosZ = Math.Round(motion.AxisZ!.GetPosition(), 5);
            AxisCurPosR = Math.Round(motion.AxisR!.GetPosition(), 5);

        }
        /// <summary>
        /// 停止所有轴
        /// </summary>
        /// <param name="strAxis"></param>
        [RelayCommand]
        private void AxisStop(string strAxis)
        {
            if (motion == null || !motion.IsConnected || !GlobalData.CommonConfig.ACSEnable) return;
            Task.Run(() =>
            {
                motion.AxisX!.Stop();
                motion.AxisY!.Stop();
                motion.AxisZ!.Stop();
                motion.AxisR!.Stop();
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
                        Thread.Sleep(50);
                    }
                });
            }
            catch (Exception ex)
            {
                isTask = false;
            }
        }
    }
}
