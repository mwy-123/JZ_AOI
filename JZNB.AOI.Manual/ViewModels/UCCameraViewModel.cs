using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace JZNB.AOI.Manual.ViewModels
{
    public partial class UCCameraViewModel : ViewModelBase, INotifyPropertyChanged
    {
        //private IntPtr _hCamera;
        //private bool _isGrabbing = false;
        //private Thread _grabThread;
        //private HObject _srcImageObser;
        //private string _statusMessage = "未连接";
        //private readonly Dispatcher _dispatcher;

        //public event PropertyChangedEventHandler PropertyChanged;

        //[ObservableProperty]
        //public double _GetExposure;
        //[ObservableProperty]
        //public double _GetGain;
        //[ObservableProperty]
        //public double _SetExposure;
        //[ObservableProperty]
        //public double _SetGain;



        //public UCCameraViewModel()
        //{
        //    // 获取UI线程的Dispatcher
        //    _dispatcher = Application.Current.Dispatcher;

        //}
        //public HObject SrcImageObser
        //{
        //    get => _srcImageObser;
        //    set
        //    {
        //        // 释放之前的图像
        //        _srcImageObser?.Dispose();
        //        _srcImageObser = value;
        //        OnPropertyChanged();

        //        // 图像设置后可以在这里添加处理逻辑
        //        if (_srcImageObser != null && _srcImageObser.IsInitialized())
        //        {
        //            System.Diagnostics.Debug.WriteLine("图像已设置并通知UI更新");
        //        }
        //    }
        //}

        //public string StatusMessage
        //{
        //    get => _statusMessage;
        //    set
        //    {
        //        if (_dispatcher.CheckAccess())
        //        {
        //            _statusMessage = value;
        //            OnPropertyChanged(nameof(StatusMessage));
        //        }
        //        else
        //        {
        //            _dispatcher.Invoke(() =>
        //            {
        //                _statusMessage = value;
        //                OnPropertyChanged(nameof(StatusMessage));
        //            });
        //        }
        //    }
        //}

        //public bool IsGrabbing
        //{
        //    get => _isGrabbing;
        //    set
        //    {
        //        if (_dispatcher.CheckAccess())
        //        {
        //            _isGrabbing = value;
        //            OnPropertyChanged(nameof(IsGrabbing));
        //        }
        //        else
        //        {
        //            _dispatcher.Invoke(() =>
        //            {
        //                _isGrabbing = value;
        //                OnPropertyChanged(nameof(IsGrabbing));
        //            });
        //        }
        //    }
        //}

        //// 初始化相机
        //public bool Initialize(uint cardIndex = 0, uint cameraIndex = 0)
        //{
        //    try
        //    {
        //        if (!CameraMgr.GetHandler().OpenCamera(CameraID.InspectCamera))
        //        {
        //            StatusMessage = "库初始化失败";
        //            return false;
        //        }
        //        StatusMessage = "相机初始化成功";
        //        return true;
        //    }
        //    catch (Exception ex)
        //    {
        //        StatusMessage = $"初始化失败: {ex.Message}";
        //        return false;
        //    }
        //}

        //// 开始采集
        //public bool StartGrabbing()
        //{
        //    if (!CameraMgr.GetHandler().GetCameraConnect(CameraID.InspectCamera))
        //    {
        //        StatusMessage = "相机未初始化";
        //        return false;
        //    }

        //    try
        //    {
        //        // 启动采集
        //        IsGrabbing = true;
        //        _grabThread = new Thread(GrabThreadFunction);
        //        _grabThread.IsBackground = true;
        //        _grabThread.Start();

        //        StatusMessage = "开始采集";
        //        return true;
        //    }
        //    catch (Exception ex)
        //    {
        //        StatusMessage = $"启动采集失败: {ex.Message}";
        //        return false;
        //    }
        //}

        //// 停止采集
        //public void StopGrabbing()
        //{
        //    IsGrabbing = false;

        //    if (_hCamera != IntPtr.Zero)
        //    {
        //        LibScap.scap_stop(_hCamera);
        //    }

        //    _grabThread?.Join(1000);
        //    StatusMessage = "停止采集";
        //}

        //// 采集线程函数
        //private void GrabThreadFunction()
        //{
        //    while (IsGrabbing)
        //    {
        //        HImage curImage = new HImage();
        //        curImage = CameraMgr.GetHandler().StartGrabingByHardwareTrigger(CameraID.InspectCamera);
        //        curImage = CameraMgr.GetHandler().StartGrabingByHardwareTrigger(CameraID.InspectCamera);
        //        if (curImage != null && curImage.IsInitialized())
        //        {
        //            SrcImageObser = curImage;
        //        }
        //        Thread.Sleep(1);
        //    }

        //}

        //// 释放资源
        //public void Dispose()
        //{
        //    StopGrabbing();

        //    if (_hCamera != IntPtr.Zero)
        //    {
        //        LibScap.scap_close_by_camera(_hCamera);
        //        _hCamera = IntPtr.Zero;
        //    }

        //    LibScap.scap_done();
        //}

        //protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        //{
        //    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        //}

        ////public void SetExposure(double ExpoTime)
        ////{
        ////    double value = 0;
        ////    bool bRet = LibScap.scap_set_float(_hCamera, LibScap.scap_level.scap_device, "DeviceExposureTime", ExpoTime);//使用CXP脉宽作为曝光时间
        ////    bRet = LibScap.scap_get_float(_hCamera, LibScap.scap_level.scap_device, "DeviceExposureTime", ref value);//使用CXP脉宽作为曝光时间
        ////}
        ////public void SetGain(double gain)
        ////{
        ////    double value = 0;
        ////    //选择模拟增益
        ////    string gain_mode = "AnalogAll";
        ////    //选择数字增益
        ////    //gain_mode = "DigitalAll";
        ////    //设置增益模式
        ////    bool bRet = LibScap.scap_set_string(_hCamera, LibScap.scap_level.scap_camera, "GainSelector", gain_mode);

        ////    //设置增益
        ////    bRet = LibScap.scap_set_float(_hCamera, LibScap.scap_level.scap_camera, "Gain", gain);

        ////    bRet = LibScap.scap_get_float(_hCamera, LibScap.scap_level.scap_camera, "Gain", ref value);
        ////}
        //[RelayCommand]
        //public void btnInitialize_Click()
        //{
        //    try
        //    {
        //        if (Initialize(0, 0))
        //        {

        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        MessageBox.Show($"初始化失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        //    }
        //}
        //[RelayCommand]
        //public void btnStart_Click()
        //{
        //    if (!StartGrabbing())
        //    {

        //    }
        //}
        //[RelayCommand]
        //public void btnStop_Click()
        //{
        //    StopGrabbing();
        //}
        //[RelayCommand]
        //public void GetExposure_Click()
        //{
        //    double exposure = 0;
        //    CameraMgr.GetHandler().GetExposure(CameraID.InspectCamera, ref exposure);
        //    GetExposure = exposure;
        //}
        //[RelayCommand]
        //public void GetGain_Click()
        //{
        //    double gain = 0;
        //    CameraMgr.GetHandler().GetGain(CameraID.InspectCamera, ref gain);
        //    GetGain = gain;
        //}
        //[RelayCommand]
        //public void SetExposure_Click()
        //{
        //    CameraMgr.GetHandler().SetExposure(CameraID.InspectCamera, SetExposure);
        //}
        //[RelayCommand]
        //public void SetGain_Click()
        //{
        //    CameraMgr.GetHandler().SetGain(CameraID.InspectCamera, SetGain);
        //}
    }
}
