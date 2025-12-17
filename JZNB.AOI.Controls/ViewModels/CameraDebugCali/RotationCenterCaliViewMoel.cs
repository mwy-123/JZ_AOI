using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Resource.Converters;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Logging;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.Motion;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class RotationCenterCaliViewMoel : ViewModelBase
    {
        #region 字段

        private readonly Dispatcher dispatcher;
        private int roiNameCounter = 0;
        public string LogSource => "RotationCenterCaliViewMoel";

        /// <summary>
        /// 标定任务
        /// </summary>
        private Task? calibrationTask = null;

        /// <summary>
        /// 标定取消令牌
        /// </summary>
        private CancellationTokenSource? calibrationCts = null;

        #endregion

        #region 服务

        private readonly ICameraService? CameraService;
        private readonly IMotionService? MotionService;
        private readonly ICaliService? CaliService;

        #endregion

        #region 相机相关属性

        [ObservableProperty]
        private ObservableCollection<ICamera> cameras = new();

        private ICamera? selectedCamera;
        public ICamera? SelectedCamera
        {
            get => selectedCamera;
            set
            {
                if (selectedCamera != null)
                {
                    selectedCamera.FrameArrived -= FrameArrived;
                }

                if (SetProperty(ref selectedCamera, value))
                {
                    if (selectedCamera != null)
                    {
                        selectedCamera.FrameArrived += FrameArrived;
                    }
                    UpdateLensList();
                }
            }
        }


        /// <summary>
        /// 当前图像数据
        /// </summary>
        [ObservableProperty]
        private FrameData? currentFrameData;

        /// <summary>
        /// 已处理的帧数
        /// </summary>
        [ObservableProperty]
        private ulong frameCount;

        /// <summary>
        /// 已处理的帧数，用于计算FPS
        /// </summary>

        [ObservableProperty]
        private int frameCountForFps;

        [ObservableProperty]
        private bool isBusy;

        #endregion

        #region 镜头相关属性

        /// <summary>
        /// 镜头列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<LensConfig> lens = new();

        /// <summary>
        /// 选中的镜头
        /// </summary>
        private LensConfig? selectLens;
        public LensConfig? SelectLens
        {
            get => selectLens;
            set
            {
                if (SetProperty(ref selectLens, value))
                {
                    UpdateCurrentLensInfo();
                }
            }
        }

        #endregion

        #region ROI相关属性

        [ObservableProperty]
        private RoiType currentRoiType = RoiType.None;

        [ObservableProperty]
        private ObservableCollection<RoiItem> roiList = new();

        [ObservableProperty]
        private RoiItem? selectedRoi;

        [ObservableProperty]
        private bool isDrawingRoi;

        [ObservableProperty]
        private string templateSavePath = "";

        #endregion

        #region 标定相关属性

        /// <summary>
        /// 标定模式数据
        /// </summary>
        [ObservableProperty]
        private CaliMode caliMode = new();

        /// <summary>
        /// 计算得到的像元尺寸X (mm/pixel)
        /// </summary>
        [ObservableProperty]
        private double pixelSizeX;

        /// <summary>
        /// 计算得到的像元尺寸Y (mm/pixel)
        /// </summary>
        [ObservableProperty]
        private double pixelSizeY;

        /// <summary>
        /// RMS误差
        /// </summary>
        [ObservableProperty]
        private double rmsError;

        /// <summary>
        /// 旋转角度 (度)
        /// </summary>
        [ObservableProperty]
        private double rotationDeg;

        /// <summary>
        /// 模板显示区域
        /// </summary>
        [ObservableProperty]
        private HObject? patternRegion;

        /// <summary>
        /// 移动步距 (mm)
        /// </summary>
        [ObservableProperty]
        private double moveDistance = 0.5;

        /// <summary>
        /// 当前标定点索引
        /// </summary>
        [ObservableProperty]
        private int currentPointIndex;

        /// <summary>
        /// 总标定点数
        /// </summary>
        [ObservableProperty]
        private int totalPoints = 9;

        /// <summary>
        /// 标定状态信息
        /// </summary>
        [ObservableProperty]
        private string calibrationStatus = "就绪";

        /// <summary>
        /// 是否正在标定
        /// </summary>
        [ObservableProperty]
        private bool isCalibrating;

        /// <summary>
        /// 稳定等待时间 (ms)
        /// </summary>
        [ObservableProperty]
        private int stabilizationDelay = 200;

        /// <summary>
        /// 2D像素尺寸数据集合 (用于DataGrid显示)
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<PixelSize2DData> pixelSize2DCollection = new();

        /// <summary>
        /// 手动输入的像素尺寸值
        /// </summary>
        [ObservableProperty]
        private double manualPixelSizeInput;

        #endregion


        #region 公共方法
        /// <summary>
        /// 更新镜头列表（从当前选中相机的转塔获取）
        /// </summary>
        private void UpdateLensList()
        {
            try
            {
                dispatcher.Invoke(() =>
                {
                    Lens.Clear();
                    PixelSize2DCollection.Clear();

                    if (SelectedCamera is BopixelCamera bopixelCamera)
                    {
                        var turretConfig = bopixelCamera.MFTurret?.TurretConfig;
                        if (turretConfig?.LensList != null)
                        {
                            foreach (var lensConfig in turretConfig.EnabledLensList)
                            {
                                Lens.Add(lensConfig);

                                // 同时更新像素尺寸表格
                                var caliResult = lensConfig.PixelSizeCaliResult;
                                //LoadPixelSizeDataGrid(lensConfig);
                            }

                            // 默认选择当前镜头
                            SelectLens = turretConfig.CurrentLens ?? Lens.FirstOrDefault();
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"更新镜头列表失败: {ex.Message}", LogSource);
            }
        }
        /// <summary>
        /// 更新当前镜头信息显示
        /// </summary>
        private void UpdateCurrentLensInfo()
        {
            try
            {
                if (SelectLens?.PixelSizeCaliResult != null)
                {
                    var result = SelectLens.PixelSizeCaliResult;
                    PixelSizeX = result.PixelSizeX;
                    PixelSizeY = result.PixelSizeY;
                    RotationDeg = result.RotationDeg;
                    RmsError = result.RmsError;
                }
                else
                {
                    PixelSizeX = 0;
                    PixelSizeY = 0;
                    RotationDeg = 0;
                    RmsError = 0;
                }

                CalibrationStatus = SelectLens != null
                    ? $"当前镜头: {SelectLens.Magnification.GetDescription()}"
                    : "未选择镜头";
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"更新镜头信息失败: {ex.Message}", LogSource);
            }
        }

        #endregion

        #region 事件处理

        private void FrameArrived(object? sender, FrameData e)
        {
            CurrentFrameData = e;
        }

        #endregion
    }
}
