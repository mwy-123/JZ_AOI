using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using JZNB.AOI.Logging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using CommunityToolkit.Mvvm.ComponentModel;

namespace JZNB.AOI.Globals.Camera.Bopixels
{
    /// <summary>
    /// Bopixel 相机适配器（使用共享的SDK资源管理器）
    /// </summary>
    public class BopixelAdapter : ObservableObject,ICameraAdapter
    {
        #region 私有字段

        private readonly uint cardIndex;
        private readonly uint cameraIndex;
        private nint hCard = nint.Zero;
        private nint hCapture = nint.Zero;
        private bool isOpen;
        private bool isCapturing;
        private Bopixel.scap_callback? nativeCallback;
        private Action<FrameData>? frameCallback;
        private GCHandle callbackHandle;
        private bool disposed;

        /// <summary>
        /// 曝光模式：false=相机自曝光，true=CXP脉宽曝光
        /// </summary>
        private bool exposureCxp = false;

        #endregion

        #region 属性

        public string AdapterName => "Bopixel CXP Adapter";
        public bool IsInitialized => BopixelSdkManager.Instance.IsInitialized;
        public uint CardIndex => cardIndex;
        public uint CameraIndex => cameraIndex;
        public bool IsOpen => isOpen;
        public bool IsCapturing => isCapturing;
        public nint CaptureHandle => hCapture;
        public nint CardHandle => hCard;

        /// <summary>
        /// 曝光模式
        /// </summary>
        public bool ExposureCxpMode
        {
            get => exposureCxp;
            set => exposureCxp = value;
        }

        #endregion

        #region 构造函数

        public BopixelAdapter(uint cardIndex, uint cameraIndex)
        {
            this.cardIndex = cardIndex;
            this.cameraIndex = cameraIndex;
        }

        #endregion

        #region 初始化/释放

        public bool Initialize()
        {
            return BopixelSdkManager.Instance.EnsureInitialized();
        }

        public void Shutdown()
        {
            Close();
        }

        #endregion

        #region 打开/关闭设备

        /// <summary>
        /// 打开相机设备
        /// </summary>
        /// <param name="firmwareMode">固件模式</param>
        /// <param name="linkConfig">链路配置</param>
        public bool Open(string firmwareMode = "AAAA", string linkConfig = "Auto")
        {
                if (isOpen) return true;

                try
                {
                    // 从SDK管理器获取采集卡句柄（参考BoPixelSSW5M6X1的配置）
                    hCard = BopixelSdkManager.Instance.AcquireCard(cardIndex, firmwareMode, linkConfig);
                Thread.Sleep(1000);
                    // 创建相机句柄
                    hCapture = Bopixel.scap_create_by_camera(hCard, cameraIndex);
                    if (hCapture == nint.Zero)
                    {
                        var error = GetLastError();
                        LogService.Instance.Error($"[BopixelAdapter] 创建相机句柄失败: Card={cardIndex}, Cam={cameraIndex}, Error={error}", "Bopixel");
                        BopixelSdkManager.Instance.ReleaseCard(cardIndex);
                        hCard = nint.Zero;
                        return false;
                    }

                    isOpen = true;
                    LogService.Instance.Info($"[BopixelAdapter] 相机 Card{cardIndex}_Cam{cameraIndex} 打开成功", "Bopixel");
                    return true;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[BopixelAdapter] 打开相机异常: {ex.Message}", "Bopixel");
                    return false;
                }
        }

        public bool Open()
        {
            return Open("AAAA", "Auto");
        }

        public bool Close()
        {
                if (!isOpen) return true;

                try
                {
                    if (isCapturing)
                    {
                        StopCapture();
                    }

                    isOpen = false;
                    LogService.Instance.Info($"[BopixelAdapter] 相机 Card{cardIndex}_Cam{cameraIndex} 已关闭", "Bopixel");
                    return true;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[BopixelAdapter] 关闭相机异常: {ex.Message}", "Bopixel");
                    return false;
                }
        }

        #endregion

        #region 采集控制

        /// <summary>
        /// 启动采集
        /// </summary>
        public bool StartCapture(uint bufferCount, Action<FrameData> frameCallback)
        {
                if (!isOpen)
                {
                    LogService.Instance.Error("[BopixelAdapter] 相机未打开，无法启动采集", "Bopixel");
                    return false;
                }

                if (isCapturing)
                {
                    LogService.Instance.Warn("[BopixelAdapter] 已在采集中", "Bopixel");
                    return true;
                }

                try
                {
                    this.frameCallback = frameCallback;

                    // 创建本机回调并防止GC回收
                    SubscribeCallback();
                    callbackHandle = GCHandle.Alloc(nativeCallback);

                    // 设置回调超时参数
                    var cbParam = new Bopixel.cxp_callback_param
                    {
                        i_timeout = 0xffffffffffffffff // 无限等待
                    };
                    Bopixel.scap_set_callback_param(hCapture, ref cbParam);

                    // 获取最小缓冲数
                    var dsInfo = new Bopixel.cxp_ds_info();
                    if (Bopixel.scap_get_data_stream_info(hCapture, ref dsInfo, true))
                    {
                        if (bufferCount < dsInfo.announce_min)
                        {
                            bufferCount = (uint)dsInfo.announce_min;
                        }
                    }

                    // 先停止采集（参考BoPixelSSW5M6X1）
                    Bopixel.scap_set_command(hCapture, Bopixel.scap_level.scap_camera, "AcquisitionStop");
                    Bopixel.scap_stop_capture(hCapture);

                    // 启动采集
                    bool result = Bopixel.scap_start_capture(
                        hCapture,
                        nativeCallback,
                        hCapture,
                        bufferCount,
                        0xffffffffffffffff, // 无限帧数
                        false               // 参考代码使用false
                    );

                    if (result)
                    {
                        // 发送采集开始命令
                        Bopixel.scap_set_command(hCapture, Bopixel.scap_level.scap_camera, "AcquisitionStart");

                        isCapturing = true;
                        LogService.Instance.Info($"[BopixelAdapter] 相机 Card{cardIndex}_Cam{cameraIndex} 开始采集 (BufferCount={bufferCount})", "Bopixel");
                    }
                    else
                    {
                        var error = GetLastError();
                        LogService.Instance.Error($"[BopixelAdapter] 启动采集失败: {error}", "Bopixel");
                        ReleaseCallback();
                    }

                    return result;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[BopixelAdapter] 启动采集异常: {ex.Message}", "Bopixel");
                    ReleaseCallback();
                    return false;
                }
        }

        /// <summary>
        /// 停止采集
        /// </summary>
        public bool StopCapture()
        {
                if (!isCapturing) return true;

                try
                {
                    // 先发送停止命令
                    Bopixel.scap_set_command(hCapture, Bopixel.scap_level.scap_camera, "AcquisitionStop");

                    bool result = Bopixel.scap_stop_capture(hCapture);
                    isCapturing = false;
                    ReleaseCallback();

                    LogService.Instance.Info($"[BopixelAdapter] 相机 Card{cardIndex}_Cam{cameraIndex} 停止采集", "Bopixel");
                    return result;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[BopixelAdapter] 停止采集异常: {ex.Message}", "Bopixel");
                    isCapturing = false;
                    ReleaseCallback();
                    return false;
                }
        }

        private void OnFrameCallback(nint pContext, nint hBuf, nint pBase, ulong size)
        {
            if (pContext == nint.Zero || pBase == nint.Zero || frameCallback == null)
                return;

            try
            {
                var bufInfo = new Bopixel.cxp_buf_info();
                if (!Bopixel.scap_get_buf_info(hCapture, hBuf, ref bufInfo, true))
                {
                    Bopixel.scap_back_buffer(hCapture, hBuf);
                    return;
                }

                var frameData = new FrameData
                {
                    Width = (int)bufInfo.width,
                    Height = (int)bufInfo.height,
                    OffsetX = (int)bufInfo.offset_x,
                    OffsetY = (int)bufInfo.offset_y,
                    PixelFormat = (int)bufInfo.format,
                    DataSize = size,
                    Timestamp = bufInfo.timestamp,
                    FrameId = bufInfo.frame_id,
                    CameraId = $"Card{cardIndex}_Cam{cameraIndex}",
                    CaptureTime = DateTime.Now
                };

                // 拷贝图像数据
                frameData.Data = new byte[size];
                Marshal.Copy(pBase, frameData.Data, 0, (int)size);

                // 归还缓冲
                Bopixel.scap_back_buffer(hCapture, hBuf);

                // 回调通知
                frameCallback?.Invoke(frameData);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[BopixelAdapter] 帧回调处理异常: {ex.Message}", "Bopixel");
                Bopixel.scap_back_buffer(hCapture, hBuf);
            }
        }

        /// <summary>
        /// 清除回调引用
        /// </summary>
        public void ReleaseCallback()
        {
            nativeCallback = null;
            frameCallback = null;

            if (callbackHandle.IsAllocated)
            {
                callbackHandle.Free();
            }
        }

        /// <summary>
        /// 订阅帧回调   
        /// </summary>
        public void SubscribeCallback()
        {
            nativeCallback = new Bopixel.scap_callback(OnFrameCallback);
        }

        #endregion

        #region 软触发

        public bool SoftwareTrigger()
        {
            if (hCapture == nint.Zero || !isCapturing)
            {
                LogService.Instance.Warn("[BopixelAdapter] 无法触发：相机未在采集中", "Bopixel");
                return false;
            }

            return Bopixel.scap_set_command(hCapture, Bopixel.scap_level.scap_device, "DeviceTriggerStart");
        }

        #endregion

        #region 曝光控制

        /// <summary>
        /// 设置曝光时间（根据曝光模式自动选择）
        /// </summary>
        public bool SetExposureTime(double exposureUs)
        {
            if (hCapture == nint.Zero) return false;

            bool result;
            if (exposureCxp)
            {
                // CXP脉宽曝光
                result = Bopixel.scap_set_float(hCapture, Bopixel.scap_level.scap_device, "DeviceExposureTime", exposureUs);
            }
            else
            {
                // 相机自曝光
                result = Bopixel.scap_set_float(hCapture, Bopixel.scap_level.scap_camera, "ExposureTime", exposureUs);
            }

            if (!result)
            {
                LogService.Instance.Error($"[BopixelAdapter] 设置曝光时间失败: {GetLastError()}", "Bopixel");
            }

            return result;
        }

        /// <summary>
        /// 获取曝光时间（根据曝光模式自动选择）
        /// </summary>
        public bool GetExposureTime(out double exposureUs)
        {
            exposureUs = 0;
            if (hCapture == nint.Zero) return false;

            if (exposureCxp)
            {
                return Bopixel.scap_get_float(hCapture, Bopixel.scap_level.scap_device, "DeviceExposureTime", ref exposureUs);
            }
            else
            {
                return Bopixel.scap_get_float(hCapture, Bopixel.scap_level.scap_camera, "ExposureTime", ref exposureUs);
            }
        }

        #endregion

        #region 参数设置

        public bool SetInteger(string feature, long value, ParameterLevel level = ParameterLevel.Camera)
        {
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_set_integer(hCapture, ConvertLevel(level), feature, value);
        }

        public bool GetInteger(string feature, out long value, ParameterLevel level = ParameterLevel.Camera)
        {
            value = 0;
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_get_integer(hCapture, ConvertLevel(level), feature, ref value);
        }

        public bool SetFloat(string feature, double value, ParameterLevel level = ParameterLevel.Camera)
        {
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_set_float(hCapture, ConvertLevel(level), feature, value);
        }

        public bool GetFloat(string feature, out double value, ParameterLevel level = ParameterLevel.Camera)
        {
            value = 0;
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_get_float(hCapture, ConvertLevel(level), feature, ref value);
        }

        public bool SetString(string feature, string value, ParameterLevel level = ParameterLevel.Camera)
        {
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_set_string(hCapture, ConvertLevel(level), feature, value);
        }

        public bool GetString(string feature, out string value, ParameterLevel level = ParameterLevel.Camera)
        {
            value = string.Empty;
            if (hCapture == nint.Zero) return false;

            ulong size = 256;
            var sb = new StringBuilder(256);
            bool result = Bopixel.scap_get_string(hCapture, ConvertLevel(level), feature, sb, ref size);

            if (result)
            {
                value = sb.ToString();
            }

            return result;
        }

        public bool ExecuteCommand(string command, ParameterLevel level = ParameterLevel.Device)
        {
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_set_command(hCapture, ConvertLevel(level), command);
        }

        public bool LoadParametersFromFile(string filePath, ParameterLevel level)
        {
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_set_param_by_file(hCapture, ConvertLevel(level), filePath);
        }

        private static Bopixel.scap_level ConvertLevel(ParameterLevel level)
        {
            return level switch
            {
                ParameterLevel.Interface => Bopixel.scap_level.scap_interface,
                ParameterLevel.Device => Bopixel.scap_level.scap_device,
                ParameterLevel.Camera => Bopixel.scap_level.scap_camera,
                _ => Bopixel.scap_level.scap_camera
            };
        }

        #endregion

        #region 错误处理

        public string GetLastError()
        {
            return BopixelSdkManager.Instance.GetLastError();
        }

        #endregion

        #region 设备信息

        public bool GetCameraInfo(out Bopixel.cxp_std_features cameraInfo)
        {
            cameraInfo = new Bopixel.cxp_std_features();
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_get_camera_info(hCapture, ref cameraInfo, true);
        }

        public bool GetDataStreamInfo(out Bopixel.cxp_ds_info dsInfo)
        {
            dsInfo = new Bopixel.cxp_ds_info();
            if (hCapture == nint.Zero) return false;
            return Bopixel.scap_get_data_stream_info(hCapture, ref dsInfo, true);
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
                Close();
            }

            disposed = true;
        }

        ~BopixelAdapter()
        {
            Dispose(false);
        }

        #endregion
    }
}