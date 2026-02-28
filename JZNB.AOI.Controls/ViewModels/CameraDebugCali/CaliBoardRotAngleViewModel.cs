using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using HandyControl.Controls;
using HandyControl.Tools.Extension;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.CaliBoard;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Service.VisionService;
using System.Collections.ObjectModel;
using System.Windows;
using MessageBox = HandyControl.Controls.MessageBox;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    /// <summary>
    /// 标定板 角度调整 ViewModel
    /// </summary>
    public partial class CaliBoardRotAngleViewModel : CameraViewModelBase
    {
        #region 字段

        public override string LogSource => "PixelSizeCaliViewModel";

        /// <summary>
        /// 模板创建的句柄
        /// </summary>
        private HTuple modelHandle = new HTuple();

        /// <summary>
        /// 模板创建的ROI
        /// </summary>
        private RoiItem CreateModelRoi { get; set; }
        #endregion

        #region 属性
        /// <summary>
        /// 是否正在标定
        /// </summary>
        [ObservableProperty]
        private bool isCalibrating;

        /// <summary>
        /// 显示的点位集合
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<CaliBoardAnglePos> caliBoardAnglePos = new();

        /// <summary>
        /// 当前显示点位
        /// </summary>
        [ObservableProperty]
        private CaliBoardAnglePos selectedCaliBoardAnglePos;


        private RowColumnPos crossCenterData = new RowColumnPos();

        /// <summary>
        /// 十字中心点位数据
        /// </summary>
        public RowColumnPos CrossCenterData
        {
            get { return crossCenterData; }
            set { crossCenterData = value; OnPropertyChanged(); }
        }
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
        /// 获取十字中心
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        private async Task GetCrossCenter()
        {
            await Task.Run(() =>
            {
                HTuple matchRow = new HTuple(), matchCol = new HTuple(), matchAngle = new HTuple(), matchScore = new HTuple();
                HObject ImageReduc = null;
                HObject ho_Edges = null;
                HObject ho_ContoursSplit = null;
                HObject ho_SelectedContours = null;
                HObject ho_Cross = null, ho_Cross1 = null;
                HObject Image = new HObject();
                HObject EmphaImage = new HObject();
                HTuple hv_HomMat2D = new HTuple();
                HObject hv_transRectangle2l = new HObject();
                HObject ho_RegionContour = new HObject();
                HObject ho_ContoursAffineTrans = new HObject();
            });
        }


        /// <summary>
        /// 创建模板
        /// </summary>
        [RelayCommand]
        private async Task CreatePattern()
        {
            await Task.Run(() =>
            {
                HObject ho_Image, ho_ROI_0, ho_ImageReduced;
                HObject EmphaImage = new HObject();

                // Local control variables 

                HTuple hv_WindowHandle = new HTuple(), hv_Row1 = new HTuple();
                HTuple hv_Column1 = new HTuple(), hv_Row2 = new HTuple();
                HTuple hv_Column2 = new HTuple(), hv_ModelID = new HTuple();
                // Initialize local and output iconic variables 
                HOperatorSet.GenEmptyObj(out ho_Image);
                HOperatorSet.GenEmptyObj(out ho_ROI_0);
                HOperatorSet.GenEmptyObj(out ho_ImageReduced);

                try
                {
                    if (CurrentFrameData == null)
                    {
                        MessageBox.Show("请先获取图像", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    if (ROILayers.SelectedROI == null || ROILayers.SelectedROI.Region == null)
                    {
                        MessageBox.Show("请先绘制ROI区域作为模板区域", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    if (CaliService == null)
                    {
                        MessageBox.Show("标定服务未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    IsBusy = true;

                    // 获取当前图像
                    using HObject image = CurrentFrameData.ToHObject();

                    // 使用选中的ROI作为模板区域
                    CreateModelRoi = ROILayers.SelectedROI;

                    ho_ImageReduced.Dispose();
                    HOperatorSet.Emphasize(image, out EmphaImage, 7, 7, 1.2);
                    HOperatorSet.ReduceDomain(EmphaImage, CreateModelRoi.Region, out ho_ImageReduced);

                    // 创建形状模板
                    HOperatorSet.CreateShapeModel(
                        ho_ImageReduced,
                        "auto",
                        -0.1,
                        0.2,
                        "auto",
                        "none",
                        "use_polarity",
                        "auto",
                        "auto",
                        out modelHandle);

                    LogService.Instance.Info("模板创建成功！");
                }
                catch (Exception ex)
                {

                    LogService.Instance.Error($"创建模板失败: {ex.Message}", LogSource);
                    MessageBox.Show($"创建模板失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsBusy = false;
                    ho_ROI_0.Dispose();
                    ho_ImageReduced.Dispose();

                    hv_WindowHandle.Dispose();
                    hv_Row1.Dispose();
                    hv_Column1.Dispose();
                    hv_Row2.Dispose();
                    hv_Column2.Dispose();
                    hv_ModelID.Dispose();
                }
            });
        }

        /// <summary>
        /// 添加点位
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        public void AddCurrentPos()
        {
            CaliBoardAnglePos caliBoardAnglePos = new CaliBoardAnglePos()
            {
                X = MotionService!.AxisX!.GetPosition(),
                Y = MotionService!.AxisY!.GetPosition(),
                Z = MotionService!.AxisZ!.GetPosition(),
                Index = CaliBoardAnglePos.Count + 1
            };

            CaliBoardAnglePos.Add(caliBoardAnglePos);
        }

        [RelayCommand]
        public void UpdateSelectedPos(CaliBoardAnglePos? position)
        {
            if (position == null) return;

            position.X = MotionService!.AxisX!.GetPosition();  // 获取当前X轴位置
            position.Y = MotionService!.AxisY!.GetPosition(); ;  // 获取当前Y轴位置
            position.Z = MotionService!.AxisZ!.GetPosition(); ;  // 获取当前Z轴位置
        }

        [RelayCommand]
        public void DelSelectedPos(CaliBoardAnglePos? position)
        {
            if (position == null) return;
            var selpos = CaliBoardAnglePos.Where(s => s.Index == position!.Index).First();
            if (selpos != null)
            {
                CaliBoardAnglePos.Remove(selpos);
            }
        }

        [RelayCommand]
        public void DelAllPos(CaliBoardAnglePos? position)
        {
            CaliBoardAnglePos.Clear();
        }


        /// <summary>
        /// 移动到该点位
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        [RelayCommand]
        public async Task MoveToSelectedPos(CaliBoardAnglePos? position)
        {
            // 优先使用传入的参数，否则使用选中项
            var targetPos = position ?? SelectedCaliBoardAnglePos;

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
                bool res = await Task.Run(() => MotionService!.AxesAbsMove3D(targetPos));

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
        #endregion
    }
}
