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

        private bool isTask = true;

        /// <summary>
        /// JOG运动模式选择
        /// </summary>
        [ObservableProperty]
        public bool isJogMode = false;
        /// <summary>
        /// 相对运动模式选择
        /// </summary>
        [ObservableProperty]
        public bool isRelativeMode = true;
        /// <summary>
        /// 绝对运动模式选择
        /// </summary>
        [ObservableProperty]
        public bool isAbsoluteMode = false;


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
        public string selectedUnit = "mm";

        /// <summary>
        /// 当选择位置
        /// </summary>
        [ObservableProperty]
        public string selectedPos = "1";

        /// <summary>
        /// x轴当前位置
        /// </summary>
        [ObservableProperty]
        public double axisCurPosX;
        /// <summary>
        /// Y轴当前位置
        /// </summary>
        [ObservableProperty]
        public double axisCurPosY;
        /// <summary>
        /// Z轴当前位置
        /// </summary>
        [ObservableProperty]
        public double axisCurPosZ;
        /// <summary>
        /// R轴当前位置
        /// </summary>
        [ObservableProperty]
        public double axisCurPosR;

        IMotionService motion;
        public SingleAxisViewModel(IMotionService motion)
        {
            this.motion = motion;
            Unit = new ObservableCollection<string>() { "um", "mm", "cm" };
            Pos = new ObservableCollection<string>() { "0.01", "0.1", "34.1997", "23.596", "0.5", "1", "3", "5", "10", "50", "100" };

        }


        private MotionAxis GetAxis(string axisName)
        {
            eAxisName axis = (eAxisName)Enum.Parse(typeof(eAxisName), axisName);
            switch (axis)
            {
                case eAxisName.X:
                    return motion!.AxisX!;
                case eAxisName.Y:
                    return motion!.AxisY!;
                case eAxisName.Z:
                    return motion!.AxisZ!;
                case eAxisName.R:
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

                    string nAxis = strAxis[0].ToString();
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
                        "cm" => dbpos * 10,
                        _ => dbpos
                    };
                    if (IsRelativeMode)
                    {
                        double pos = axisDir ? dbMovePos : dbMovePos * (-1);
                        axis.MoveRelative(pos);
                    }
                    else if (IsAbsoluteMode)
                    {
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
            Task.Run(() =>
            {
                string nAxis = strAxis[0].ToString();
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

            AxisCurPosX = Math.Round(motion.AxisX!.GetPosition(), 4);
            AxisCurPosY = Math.Round(motion.AxisY!.GetPosition(), 4);
            AxisCurPosZ = Math.Round(motion.AxisZ!.GetPosition(), 4);
            AxisCurPosR = Math.Round(motion.AxisR!.GetPosition(), 4);

        }
        /// <summary>
        /// 停止所有轴
        /// </summary>
        /// <param name="strAxis"></param>
        [RelayCommand]
        private void AxisStop(string strAxis)
        {
            if (motion == null || !motion.IsConnected || !GlobalData.CommonConfig.ACSEnable) return;
            motion.AxisX!.Stop();
            motion.AxisY!.Stop();
            motion.AxisZ!.Stop();
            motion.AxisR!.Stop();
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
                isTask = true;
                Task.Run(() =>
                {
                    while (isTask)
                    {
                        if (motion == null || !GlobalData.CommonConfig.ACSEnable || !motion.IsConnected) return;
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
