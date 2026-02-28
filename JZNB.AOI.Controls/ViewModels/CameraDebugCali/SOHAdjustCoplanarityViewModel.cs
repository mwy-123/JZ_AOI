using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.CaliBoard;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using OpenCvSharp;
using SharpVectors.Dom.Svg;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Printing;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class SOHAdjustCoplanarityViewMode : CameraViewModelBase
    {
        #region 字段
        private ObservableCollection<string> direction;

        public ObservableCollection<string> MyProperty
        {
            get { return direction; }
            set { direction = value; }
        }

        /// <summary>
        /// 是否为X方向
        /// </summary>
        [ObservableProperty]
        private bool isXDirection;
        /// <summary>
        /// 是否为Y方向
        /// </summary>
        [ObservableProperty]
        private bool isYDirection;

        /// <summary>
        /// 移动次数
        /// </summary>
        [ObservableProperty]
        private int moveCount = 1;
        /// <summary>
        /// 步进距离，单位毫米
        /// </summary>
        [ObservableProperty]
        private double stepDistance = 1;

        /// <summary>
        /// 当前测高值
        /// </summary>
        [ObservableProperty]
        private double curMeasureValue = 0;

        HObject ho_Image;
        HTuple hv_ModelID;
        #endregion

        public override string LogSource => "SOHAdjustCoplanarityViewMode";

        /// <summary>
        /// 测高位置数据集合
        /// </summary>
        private ObservableCollection<SOHPos> sOHPosData;

        public ObservableCollection<SOHPos> SOHPosData
        {
            get { return sOHPosData; }
            set { sOHPosData = value; OnPropertyChanged(); }
        }

        private SOHPos currentSOHPos;

        public SOHPos CurrentSOHPos
        {
            get { return currentSOHPos; }
            set { currentSOHPos = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 十字中心点位集合
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<SOHPos> crossCenterPos;

        public SOHAdjustCoplanarityViewMode()
        {
            CrossCenterPos = new ObservableCollection<SOHPos>();
            SOHPosData = new ObservableCollection<SOHPos>();
            IsXDirection = true;
            //RegisterMessages();

        }

        [RelayCommand]
        public async Task GetSOH()
        {
            await Task.Run(() =>
            {
                double data = SensorService!.StartOneAcquisition().measureValue;
            });
        }

        /// <summary>
        /// 添加点位
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        public void AddCurrentPos()
        {
            SOHPos sohpos = new SOHPos()
            {
                Index = SOHPosData.Count + 1,
                X = 100.00000 /*MotionService!.AxisX!.GetPosition()*/,
                Y = 1 /*MotionService!.AxisY!.GetPosition()*/,
                Z = 1 /*MotionService!.AxisZ!.GetPosition()*/,
                SOHValue = 1000/*SensorService!.StartOneAcquisition()[0]*/
            };

            SOHPosData.Add(sohpos);
        }

        [RelayCommand]
        public void UpdateSelectedPos(SOHPos? position)
        {
            if (position == null) return;

            position.X = MotionService!.AxisX!.GetPosition();  // 获取当前X轴位置
            position.Y = MotionService!.AxisY!.GetPosition(); ;  // 获取当前Y轴位置
        }

        [RelayCommand]
        public void DelSelectedPos(SOHPos? position)
        {
            if (position == null) return;
            var selpos = SOHPosData.Where(s => s.Index == position!.Index).First();
            if (selpos != null)
            {
                SOHPosData.Remove(selpos);
            }
        }

        [RelayCommand]
        public void DelAllPos(SOHPos? position)
        {
            SOHPosData.Clear();
        }


        /// <summary>
        /// 移动到该点位
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        [RelayCommand]
        public async Task MoveToSelectedPos(SOHPos? position)
        {
            //优先使用传入的参数，否则使用选中项
            var targetPos = position ?? CurrentSOHPos;

            if (targetPos == null)
            {
                LogService.Instance.Error("未选择需要运动的点位", LogSource);
                MessageBox.Show("请选择要移动的点位", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                IsBusy = true;
                LogService.Instance.Info($"正在移动到点位 {targetPos.Index}...", LogSource);

                // 将同步的运动操作放到后台线程执行，不阻塞UI
                bool res = await Task.Run(() => MotionService!.AxesAbsMove2D(targetPos));

                if (res)
                {
                    LogService.Instance.Info($"成功移动到点位 {targetPos.Index}: Stage_X={targetPos.X:F3}, Stage_Y={targetPos.Y:F3}", LogSource);
                }
                else
                {
                    MessageBox.Show($"运动到点位 {targetPos.Index} 失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"运动到点位 {targetPos.Index} 失败", LogSource);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动到点位异常: {ex.Message}", LogSource);
                MessageBox.Show($"移动失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }


        /// <summary>
        /// 开始共面度测量
        /// </summary>
        [RelayCommand]
        private void StartCoplanarityMeasure()
        {
            for (int i = 0; i < MoveCount; i++)
            {
                MotionAxis motionAxis = IsXDirection ? MotionService!.AxisX! : MotionService!.AxisY!;
                motionAxis.MoveRelative(StepDistance * (i == 0 ? 0 : 1));
                Thread.Sleep(100);
                AddCurrentPos();
            }

        }

        /// <summary>
        /// 开始单点测量
        /// </summary>
        [RelayCommand]
        private void StartSingleMeasure()
        {
            CurMeasureValue = SensorService!.StartOneAcquisition().measureValue;
        }

        /// <summary>
        /// 创建十字模板
        /// </summary>
        [RelayCommand]
        private void CreateCrossMold()
        {
           
            ho_Image = CurrentFrameData!.ToHObject();
            HObject ho_ROI = ROILayers.ListROIs[0].Region!;
            HObject ho_ImageReduced;
            hv_ModelID = new HTuple();

            HOperatorSet.GenEmptyObj(out ho_ImageReduced);

            HOperatorSet.ReduceDomain(ho_Image, ho_ROI, out ho_ImageReduced);

            //创建边缘模板(精度高，易漏)
            HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -3.14, 6.28, "auto", "auto", "use_polarity", "auto", "auto", out hv_ModelID);

            ROILayers.ListROIs.Clear();


        }
        

        /// <summary>
        /// 开始角度矫正
        /// </summary>
        [RelayCommand]
        private void StartAngleRectify()
        {

        }

        [RelayCommand]
        private void CalculatorCrossPosition()
        {
            ho_Image = CurrentFrameData!.ToHObject();
            CrossCenterPos.Add(new SOHPos()
            {
                Index = CrossCenterPos.Count + 1,
                X = 10000.00/*MotionService!.AxisX!.GetPosition()*/,
                Y = 10000.00/*MotionService!.AxisY!.GetPosition()*/,
                Z = 10000.00/*MotionService!.AxisZ!.GetPosition()*/
            });


            HTuple hv_Row = new HTuple(), hv_Column = new HTuple();
            HTuple hv_Angle = new HTuple(), hv_Score = new HTuple();

            HOperatorSet.FindShapeModel(ho_Image, hv_ModelID, -0.39, 0.79, 0.5, 1, 0.5, "least_squares", 1, 0.9, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

            LogService.Info($"Row:{hv_Row } Column:{hv_Column} hv_Score:{hv_Score}", LogSource);
            // HalconService.CreateShapeModel(imgPath, tempelateSavePath, rect);
            //// 处理完成的ROI数据
            //var roi = message.RoiData as RectangleRoiData;
            //if (roi != null)
            //{
            //    // 在这里使用roi的数据创建模板
            //    LogService.Instance.Info($"已创建十字中心模板: X={roi.X}, Y={roi.Y}, Width={roi.Width}, Height={roi.Height}", LogSource);
            //}
        }

    }
}
