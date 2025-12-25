using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.CaliBoard;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    /// <summary>
    /// 标定板 角度调整 ViewModel
    /// </summary>
    public partial class CaliBoardRotAngleViewModel : CameraViewModelBase
    {
        #region 字段

        public  override string LogSource => "PixelSizeCaliViewModel";
        #endregion

        #region 属性
        /// <summary>
        /// 是否正在标定
        /// </summary>
        [ObservableProperty]
        private bool isCalibrating;

        [ObservableProperty]
        private ObservableCollection<CaliBoardAnglePos> caliBoardAnglePos;

        [ObservableProperty]
        private CaliBoardAnglePos selectedCaliBoardAnglePos;
        #endregion


        #region 构造函数
        /// <summary>
        /// 构造函数
        /// </summary>
        public CaliBoardRotAngleViewModel()
        {
        }
        #endregion

        #region 普通方法

        /// <summary>
        /// 添加点位
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        public void AddCurrentPos()
        {
            double x = 
            double y = MotionService!.AxisY!.GetPosition();
            double z = MotionService!.AxisZ!.GetPosition();

            CaliBoardAnglePos caliBoardAnglePos = new CaliBoardAnglePos()
            {
                X = MotionService!.AxisX!.GetPosition(),
                Y = MotionService!.AxisY!.GetPosition(),
                Z = MotionService!.AxisZ!.GetPosition()
                i
            };

            CaliBoardAnglePos.Add()

            RotationCenterCaliMode.AddPoint(x, y);
        }

        [RelayCommand]
        public void UpdateSelectedPos(RotaionCenterThickPos? position)
        {
            if (position == null) return;

            position.X = MotionService!.AxisX!.GetPosition();  // 获取当前X轴位置
            position.Y = MotionService!.AxisY!.GetPosition(); ;  // 获取当前Y轴位置
        }

        [RelayCommand]
        public void DelSelectedPos(RotaionCenterThickPos? position)
        {
            if (position == null) return;
            var selpos = RotationCenterCaliMode.ThickCaliPos.Where(s => s.Index == position!.Index).First();
            if (selpos != null)
            {
                RotationCenterCaliMode.ThickCaliPos.Remove(selpos);
            }
        }

        [RelayCommand]
        public void DelAllPos(RotaionCenterThickPos? position)
        {
            RotationCenterCaliMode.ThickCaliPos.Clear();
        }
        #endregion
    }
}
