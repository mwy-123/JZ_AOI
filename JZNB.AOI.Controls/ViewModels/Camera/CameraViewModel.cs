using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.CaliperService;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.Light;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Turret;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace JZNB.AOI.Controls.ViewModels.Camera
{
    /// <summary>
    /// 相机视图模型
    /// </summary>
    public partial class CameraViewModel : CameraViewModelBase, IDisposable
    {
        #region 私有字段

        private bool disposed;
        private readonly object imageLock = new();
        private volatile bool isProcessingFrame;

        #endregion

        public override string LogSource => "CameraViewModel";

        #region 相机相关属性


        [ObservableProperty]
        private bool currentCameraIsConnected;


        [ObservableProperty]
        private int roiCounter;


        #endregion

        #region 枚举源

        public Array TriggerModes => Enum.GetValues(typeof(TriggerMode));
        public Array TriggerSources => Enum.GetValues(typeof(TriggerSource));
        public Array TriggerActivations => Enum.GetValues(typeof(LineInverter));
        public Array RoiTypes => Enum.GetValues(typeof(RoiType));

        public ObservableCollection<string> HardwareTriggerPorts { get; } = new()
        {
            "IIN11", "IIN12", "IIN13", "IIN14", "IIN21", "IIN22", "IIN23", "IIN24"
        };

        #endregion

        #region 构造函数

        public CameraViewModel()
        {
        }

        #endregion

        #region 模板操作命令

        /// <summary>
        /// 保存模板
        /// </summary>
        [RelayCommand]
        private void SaveTemplate()
        {
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先获取图像", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (RoiList.Count == 0)
            {
                MessageBox.Show("请先绘制ROI区域", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Shape Model|*.shm|所有文件|*.*",
                DefaultExt = ".shm",
                FileName = $"Template_{RoiList.Count}RoiList_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    List<RoiItem> roiItems = RoiList.ToList();
                    SaveTemplateToFile(dialog.FileName, roiItems);
                    TemplateSavePath = dialog.FileName;
                    MessageBox.Show("模板保存成功", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存模板失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"保存模板失败: {ex}", LogSource);
                }
            }
        }

        /// <summary>
        /// 保存模板到文件（一次性合并所有ROI区域，无需循环）
        /// </summary>
        private void SaveTemplateToFile(string filePath, List<RoiItem> roiList)
        {
            if (CurrentFrameData == null || roiList == null || roiList.Count == 0)
            {
                LogService.Instance.Warn("保存模板失败：图像为空或ROI列表为空", LogSource);
                return;
            }

            var validRoiRegions = roiList
                .Where(roi => roi.IsVisible && roi.Region != null)
                .Select(roi => new { Roi = roi, Region = roi.Region })
                .Where(x =>
                {
                    HOperatorSet.CountObj(x.Region, out HTuple objCount);
                    return objCount > 0;
                })
                .Select(x => x.Region)
                .ToList();

            if (validRoiRegions.Count == 0)
            {
                throw new Exception("无有效可见的ROI区域，无法合并创建模板");
            }

            lock (imageLock)
            {
                HObject mergedRegion = null;
                HObject reducedImage = null;

                try
                {
                    HOperatorSet.GenEmptyRegion(out mergedRegion);
                    foreach (var region in validRoiRegions)
                    {
                        HOperatorSet.Union2(mergedRegion, region, out HObject unionResult);
                        mergedRegion?.Dispose();
                        mergedRegion = unionResult;
                    }

                    HOperatorSet.CountObj(mergedRegion, out HTuple mergedObjCount);
                    if (mergedObjCount == 0)
                    {
                        throw new Exception("ROI区域合并后为空，无法创建模板");
                    }

                    HOperatorSet.ReduceDomain(CurrentFrameData.ToHObject(), mergedRegion, out reducedImage);

                    HOperatorSet.CreateShapeModel(reducedImage, "auto",
                        -0.39, 0.79, "auto", "auto", "use_polarity",
                        "auto", "auto", out HTuple modelId);

                    HOperatorSet.WriteShapeModel(modelId, filePath);
                    LogService.Instance.Info($"模板保存成功，一次性合并 {validRoiRegions.Count} 个ROI区域", LogSource);

                    HOperatorSet.ClearShapeModel(modelId);
                }
                finally
                {
                    mergedRegion?.Dispose();
                    reducedImage?.Dispose();
                }
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 更新状态信息
        /// </summary>
        public void UpdateStatusText()
        {
            if (SelectedCamera == null)
            {
                CurrentCameraIsConnected = false;

                StatusText = "未选择相机";
            }
            else if (SelectedCamera.IsGrabbing)
            {
                StatusText = "采集中";
            }
            else if (SelectedCamera.IsConnected)
            {
                CurrentCameraIsConnected = true;
                StatusText = "已连接";
            }
            else
            {
                CurrentCameraIsConnected = false;
                StatusText = "未连接";
            }
        }
        #endregion

        #region 相机选择变更命令

        /// <summary>
        /// 相机选择变更命令
        /// </summary>
        [RelayCommand]
        private void OnCameraSelectionChanged(RoutedPropertyChangedEventArgs<ICamera>? args)
        {
            UpdateStatusText();
            SetGrabState();
            if (args?.NewValue != null)
            {
                LogService.Instance.Info($"相机切换到: {args.NewValue.Config.Name}", LogSource);
            }
        }

        /// <summary>
        /// 连接状态变更命令
        /// </summary>
        [RelayCommand]
        private void OnConnectionStateChanged(RoutedPropertyChangedEventArgs<bool> e)
        {
            UpdateStatusText();
            SetGrabState();
        }

        #endregion

        #region 参数设置命令

        /// <summary>
        /// 读取参数
        /// </summary>
        [RelayCommand]
        private void ReadParameters()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    SelectedCamera.Config.ExposureTime = bopixelCamera.GetExposureTime();
                    SelectedCamera.Config.Gain = bopixelCamera.GetGain();
                    var roi = bopixelCamera.GetRoi();
                    SelectedCamera.Config.Width = roi.Width;
                    SelectedCamera.Config.Height = roi.Height;
                    break;
            }
        }

        /// <summary>
        /// 保存参数
        /// </summary>
        [RelayCommand]
        private void SaveParameters()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    CameraService?.SaveCameraConfig(SelectedCamera.Config);
                    break;
            }
        }

        #endregion

        #region 相机事件处理
        private void OnCameraAdded(object? sender, ICamera camera)
        {
            dispatcher.BeginInvoke(() =>
            {
                if (!Cameras.Contains(camera))
                    Cameras.Add(camera);
            });
        }

        private void OnCameraRemoved(object? sender, string cameraName)
        {
            dispatcher.BeginInvoke(() =>
            {
                var camera = Cameras.FirstOrDefault(c => c.Config.Name == cameraName);
                if (camera != null)
                {
                    Cameras.Remove(camera);
                    if (SelectedCamera == camera)
                        SelectedCamera = Cameras.Count > 0 ? Cameras[0] : null;
                }
            });
        }

        private void OnGlobalFrameArrived(object? sender, FrameGrabbedEventArgs e)
        {
            if (SelectedCamera == null || e.CameraName != SelectedCamera.Config.Name) return;
            if (isProcessingFrame) return;

            try
            {
                isProcessingFrame = true;
                // 处理帧逻辑
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"处理帧异常: {ex.Message}", LogSource);
            }
            finally
            {
                isProcessingFrame = false;
            }
        }

        private void OnGlobalErrorOccurred(object? sender, CameraErrorEvents e)
        {
            dispatcher.BeginInvoke(() =>
            {
                StatusText = $"错误: {e.ErrorMessage}";
            });
        }

        #endregion

        #region Dispose

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposed) return;

            if (disposing)
            {
                // 取消消息订阅
                WeakReferenceMessenger.Default.UnregisterAll(this);

                if (CameraService != null)
                {
                    CameraService.CameraAdded -= OnCameraAdded;
                    CameraService.CameraRemoved -= OnCameraRemoved;
                    CameraService.GlobalFrameArrived -= OnGlobalFrameArrived;
                    CameraService.GlobalErrorOccurred -= OnGlobalErrorOccurred;
                }

                foreach (var roi in RoiList)
                    roi.Dispose();
                RoiList.Clear();
            }

            disposed = true;
        }

        ~CameraViewModel()
        {
            Dispose(false);
        }

        #endregion
    }
}