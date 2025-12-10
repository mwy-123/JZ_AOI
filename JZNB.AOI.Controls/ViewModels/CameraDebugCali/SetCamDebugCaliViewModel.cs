using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Light;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class SetCamDebugCaliViewModel : ViewModelBase
    {
        #region 字段
        private readonly Dispatcher dispatcher;

        public string LogSource => "SetCamDebugCaliViewModel";
        #endregion

        #region 服务

        private readonly ICameraService? CameraService;

        private ILightService lightService;

        public ILightService LightService
        {
            get
            {
                if (lightService == null)
                {
                    lightService = NavService.Services?.GetRequiredService<ILightService>();
                }
                return lightService;
            }
            set { lightService = value; OnPropertyChanged(); }
        }

        #endregion


        #region 相机相关属性

        [ObservableProperty]
        private ObservableCollection<ICamera> cameras = new();


        private ICamera selectedCamera;
        public ICamera SelectedCamera
        {
            get { return selectedCamera; }
            set
            {
                // 1. 先取消旧相机的事件订阅
                if (selectedCamera != null)
                {
                    selectedCamera.FrameArrived -= FrameArrived;
                }

                // 2. 设置新值
                selectedCamera = value;
                OnPropertyChanged();

                // 3. 订阅新相机的事件
                if (selectedCamera != null)
                {
                    selectedCamera.FrameArrived += FrameArrived;
                }
            }
        }

        [ObservableProperty]
        private FrameData? currentFrameData;

        [ObservableProperty]
        private ulong frameCount;

        [ObservableProperty]
        private int frameCountForFps;

        [ObservableProperty]
        private bool isBusy;

        #endregion


        #region 光源相关属性
        [ObservableProperty]
        private bool isLightOn;

        [ObservableProperty]
        private int intensity;

        [ObservableProperty]
        private bool isNormallyOnMode;

        [ObservableProperty]
        private bool isTriggerMode;
        #endregion


        public SetCamDebugCaliViewModel()
        {
            dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            CameraService = NavService.Services?.GetRequiredService<ICameraService>();

            if (CameraService != null)
            {
                dispatcher.Invoke(() =>
                {
                    Cameras.Clear();
                    foreach (var camera in CameraService.GetAllCameras())
                    {
                        Cameras.Add(camera);
                    }
                    if (Cameras.Count > 0)
                        SelectedCamera = Cameras[0];
                });
            }
        }


        /// <summary>
        /// 图像到达方法
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void FrameArrived(object? sender, FrameData e)
        {
            CurrentFrameData = e;
        }
    }
}
