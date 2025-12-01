using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Models;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using JZNB.AOI.Logging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Cameras.FrameGrabber
{
    /// <summary>
    /// Bopixel 相机适配器（使用共享的SDK资源管理器）
    /// </summary>
    public class BopixelAdapter : ICameraAdapter
    {
        #region 私有字段
        /// <summary>
        /// 采集卡索引
        /// </summary>
        private readonly uint _cardIndex;
        /// <summary>
        /// 相机索引
        /// </summary>
        private readonly uint _cameraIndex;

        /// <summary>
        /// 采集卡句柄
        /// </summary>
        private nint _hCard = nint.Zero;

        /// <summary>
        /// 相机句柄
        /// </summary>
        private nint _hCapture = nint.Zero;

        /// <summary>
        /// 是否已打开
        /// </summary>
        private bool _isOpen;

        /// <summary>
        /// 是否已开始采集
        /// </summary>
        private bool _isCapturing;

        /// <summary>
        /// 采集回调函数
        /// </summary>
        private Bopixel.scap_callback? _nativeCallback;

        /// <summary>
        /// 采集回调函数的包装器
        /// </summary>
        private Action<FrameData>? _frameCallback;

        /// <summary>
        /// 采集回调函数的包装器的句柄
        /// </summary>
        private GCHandle _callbackHandle;
        
        /// <summary>
        /// lock锁
        /// </summary>
        private readonly object _lockObject = new();

        /// <summary>
        /// 是否已释放
        /// </summary>
        private bool _disposed;

        #endregion


        #region 属性
        /// <summary>
        /// 适配器名称
        /// </summary>
        public string AdapterName => "Bopixel CXP Adapter";

        /// <summary>
        /// 是否已初始化
        /// </summary>
        public bool IsInitialized => BopixelSdkManager.Instance.IsInitialized;
        /// <summary>
        /// 采集卡索引
        /// </summary>
        public uint CardIndex => _cardIndex;
        /// <summary>
        /// 相机索引
        /// </summary>
        public uint CameraIndex => _cameraIndex;
        /// <summary>
        /// 是否已打开
        /// </summary>
        public bool IsOpen => _isOpen;
        /// <summary>
        /// 是否已开始采集
        /// </summary>
        public bool IsCapturing => _isCapturing;

        /// <summary>
        /// 相机采集句柄（供高级操作使用）
        /// </summary>
        public nint CaptureHandle => _hCapture;

        #endregion


        #region 构造函数

        /// <summary>
        /// 
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <param name="cameraIndex">相机索引</param>
        public BopixelAdapter(uint cardIndex, uint cameraIndex)
        {
            _cardIndex = cardIndex;
            _cameraIndex = cameraIndex;
        }

        #endregion

        #region 初始化/释放
        /// <summary>
        /// 初始化适配器
        /// </summary>
        /// <returns>是否初始化成功</returns>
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
        /// <returns>是否打开成功</returns>
        public bool Open()
        {
            lock (_lockObject)
            {
                if (_isOpen) return true;

                try
                {
                    // 从SDK管理器获取采集卡句柄（自动复用）
                    _hCard = BopixelSdkManager.Instance.AcquireCard(_cardIndex);

                    // 创建相机句柄
                    _hCapture = Bopixel.scap_create_by_camera(_hCard, _cameraIndex);
                    if (_hCapture == nint.Zero)
                    {
                        var error = GetLastError();
                        LogService.Instance.Error($"[BopixelAdapter] 创建相机句柄失败: Card={_cardIndex}, Cam={_cameraIndex}, Error={error}", "Bopixel");
                        BopixelSdkManager.Instance.ReleaseCard(_cardIndex);
                        _hCard = nint.Zero;
                        return false;
                    }

                    _isOpen = true;
                    LogService.Instance.Info($"[BopixelAdapter] 相机 Card{_cardIndex}_Cam{_cameraIndex} 打开成功", "Bopixel");
                    return true;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[BopixelAdapter] 打开相机异常: {ex.Message}", "Bopixel");
                    return false;
                }
            }
        }

        public bool Close()
        {
            lock (_lockObject)
            {
                if (!_isOpen) return true;

                try
                {
                    // 停止采集
                    if (_isCapturing)
                    {
                        StopCapture();
                    }

                    // 关闭相机句柄
                    if (_hCapture != nint.Zero)
                    {
                        Bopixel.scap_close_by_camera(_hCapture);
                        _hCapture = nint.Zero;
                    }

                    // 释放采集卡引用
                    if (_hCard != nint.Zero)
                    {
                        BopixelSdkManager.Instance.ReleaseCard(_cardIndex);
                        _hCard = nint.Zero;
                    }

                    _isOpen = false;
                    LogService.Instance.Info($"[BopixelAdapter] 相机 Card{_cardIndex}_Cam{_cameraIndex} 已关闭", "Bopixel");
                    return true;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[BopixelAdapter] 关闭相机异常: {ex.Message}", "Bopixel");
                    return false;
                }
            }
        }

        #endregion


        #region 采集控制
        /// <summary>
        /// 启动采集
        /// </summary>
        /// <param name="bufferCount">采集缓冲区数量</param>
        /// <param name="frameCallback">帧回调函数</param>
        /// <returns>是否启动成功</returns>
        public bool StartCapture(uint bufferCount, Action<FrameData> frameCallback)
        {
            lock (_lockObject)
            {
                if (!_isOpen)
                {
                    LogService.Instance.Error("[BopixelAdapter] 相机未打开，无法启动采集", "Bopixel");
                    return false;
                }

                if (_isCapturing)
                {
                    LogService.Instance.Warn("[BopixelAdapter] 已在采集中", "Bopixel");
                    return true;
                }

                try
                {
                    _frameCallback = frameCallback;

                    // 创建本机回调并防止GC回收
                    _nativeCallback = new Bopixel.scap_callback(OnFrameCallback);
                    _callbackHandle = GCHandle.Alloc(_nativeCallback);

                    // 设置回调超时参数
                    var cbParam = new Bopixel.cxp_callback_param
                    {
                        i_timeout = 0xffffffffffffffff // 无限等待
                    };
                    Bopixel.scap_set_callback_param(_hCapture, ref cbParam);

                    // 获取最小缓冲数
                    var dsInfo = new Bopixel.cxp_ds_info();
                    if (Bopixel.scap_get_data_stream_info(_hCapture, ref dsInfo, true))
                    {
                        if (bufferCount < dsInfo.announce_min)
                        {
                            bufferCount = (uint)dsInfo.announce_min;
                        }
                    }

                    // 启动采集
                    bool result = Bopixel.scap_start_capture(
                        _hCapture,
                        _nativeCallback,
                        _hCapture,
                        bufferCount,
                        0xffffffffffffffff, // 无限帧数
                        true                // 包含控制
                    );

                    if (result)
                    {
                        _isCapturing = true;
                        LogService.Instance.Info($"[BopixelAdapter] 相机 Card{_cardIndex}_Cam{_cameraIndex} 开始采集", "Bopixel");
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
        }

        /// <summary>
        /// 停止采集
        /// </summary>
        /// <returns>是否停止成功</returns>
        public bool StopCapture()
        {
            lock (_lockObject)
            {
                if (!_isCapturing) return true;

                try
                {
                    bool result = Bopixel.scap_stop_capture(_hCapture);
                    _isCapturing = false;
                    ReleaseCallback();
                    LogService.Instance.Info($"[BopixelAdapter] 相机 Card{_cardIndex}_Cam{_cameraIndex} 停止采集", "Bopixel");
                    return result;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[BopixelAdapter] 停止采集异常: {ex.Message}", "Bopixel");
                    _isCapturing = false;
                    ReleaseCallback();
                    return false;
                }
            }
        }

        /// <summary>
        /// 帧回调函数
        /// </summary>
        /// <param name="pContext">上下文指针</param>
        /// <param name="hBuf">缓冲区句柄</param>
        /// <param name="pBase">图像数据指针</param>
        /// <param name="size">图像数据大小</param>
        private void OnFrameCallback(nint pContext, nint hBuf, nint pBase, ulong size)
        {
            if (pContext == nint.Zero || pBase == nint.Zero || _frameCallback == null)
                return;

            try
            {
                // 获取缓冲区信息
                var bufInfo = new Bopixel.cxp_buf_info();
                if (!Bopixel.scap_get_buf_info(_hCapture, hBuf, ref bufInfo, true))
                {
                    Bopixel.scap_back_buffer(_hCapture, hBuf);
                    return;
                }

                // 创建帧数据
                var frameData = new FrameData
                {
                    Width = bufInfo.width,
                    Height = bufInfo.height,
                    OffsetX = bufInfo.offset_x,
                    OffsetY = bufInfo.offset_y,
                    PixelFormat = bufInfo.format,
                    DataSize = size,
                    Timestamp = bufInfo.timestamp,
                    FrameId = bufInfo.frame_id,
                    CameraId = $"Card{_cardIndex}_Cam{_cameraIndex}",
                    CaptureTime = DateTime.Now
                };

                // 拷贝图像数据
                frameData.Data = new byte[size];
                Marshal.Copy(pBase, frameData.Data, 0, (int)size);

                // 归还缓冲
                Bopixel.scap_back_buffer(_hCapture, hBuf);

                // 回调通知
                _frameCallback?.Invoke(frameData);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[BopixelAdapter] 帧回调处理异常: {ex.Message}", "Bopixel");
                Bopixel.scap_back_buffer(_hCapture, hBuf);
            }
        }

/// <summary>
/// 释放回调函数
/// </summary>
        private void ReleaseCallback()
        {
            _nativeCallback = null;
            _frameCallback = null;

            if (_callbackHandle.IsAllocated)
            {
                _callbackHandle.Free();
            }
        }

        #endregion

        #region 软触发
        /// <summary>
        /// 触发相机软触发
        /// </summary>
        /// <returns>是否触发成功</returns>
        public bool SoftwareTrigger()
        {
            if (_hCapture == nint.Zero || !_isCapturing)
            {
                LogService.Instance.Warn("[BopixelAdapter] 无法触发：相机未在采集中", "Bopixel");
                return false;
            }

            return Bopixel.scap_set_command(_hCapture, Bopixel.scap_level.scap_device, "DeviceTriggerStart");
        }

        #endregion

        #region 参数设置
        /// <summary>
        /// 设置相机整数参数
        /// </summary>
        /// <param name="feature">参数名称</param>
        /// <param name="value">参数值</param>
        /// <param name="level">参数级别</param>
        /// <returns>是否设置成功</returns>
        public bool SetInteger(string feature, long value, ParameterLevel level = ParameterLevel.Camera)
        {
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_set_integer(_hCapture, ConvertLevel(level), feature, value);
        }

        /// <summary>
        /// 获取相机整数参数
        /// </summary>
        /// <param name="feature">参数名称</param>
        /// <param name="value">参数值</param>
        /// <param name="level">参数级别</param>
        /// <returns>是否获取成功</returns>
        public bool GetInteger(string feature, out long value, ParameterLevel level = ParameterLevel.Camera)
        {
            value = 0;
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_get_integer(_hCapture, ConvertLevel(level), feature, ref value);
        }

        /// <summary>
        /// 设置相机浮点数参数
        /// </summary>
        /// <param name="feature">参数名称</param>
        /// <param name="value">参数值</param>
        /// <param name="level">参数级别</param>
        /// <returns>是否设置成功</returns>
        public bool SetFloat(string feature, double value, ParameterLevel level = ParameterLevel.Camera)
        {
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_set_float(_hCapture, ConvertLevel(level), feature, value);
        }

        /// <summary>
        /// 获取相机浮点数参数
        /// </summary>
        /// <param name="feature">参数名称</param>
        /// <param name="value">参数值</param>
        /// <param name="level">参数级别</param>
        /// <returns>是否获取成功</returns>
        public bool GetFloat(string feature, out double value, ParameterLevel level = ParameterLevel.Camera)
        {
            value = 0;
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_get_float(_hCapture, ConvertLevel(level), feature, ref value);
        }

        /// <summary>
        /// 设置相机字符串参数
        /// </summary>
        /// <param name="feature">参数名称</param>
        /// <param name="value">参数值</param>
        /// <param name="level">参数级别</param>
        /// <returns>是否设置成功</returns>
        public bool SetString(string feature, string value, ParameterLevel level = ParameterLevel.Camera)
        {
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_set_string(_hCapture, ConvertLevel(level), feature, value);
        }

        /// <summary>
        /// 获取相机字符串参数
        /// </summary>
        /// <param name="feature">参数名称</param>
        /// <param name="value">参数值</param>
        /// <param name="level">参数级别</param>
        /// <returns>是否获取成功</returns>
        public bool GetString(string feature, out string value, ParameterLevel level = ParameterLevel.Camera)
        {
            value = string.Empty;
            if (_hCapture == nint.Zero) return false;

            ulong size = 256;
            var sb = new StringBuilder(256);
            bool result = Bopixel.scap_get_string(_hCapture, ConvertLevel(level), feature, sb, ref size);

            if (result)
            {
                value = sb.ToString();
            }

            return result;
        }

        /// <summary>
        /// 执行相机命令
        /// </summary>
        /// <param name="command">命令名称</param>
        /// <param name="level">参数级别</param>
        /// <returns>是否执行成功</returns>
        public bool ExecuteCommand(string command, ParameterLevel level = ParameterLevel.Device)
        {
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_set_command(_hCapture, ConvertLevel(level), command);
        }

        /// <summary>
        /// 从文件加载相机参数
        /// </summary>
        /// <param name="filePath">参数文件路径</param>
        /// <param name="level">参数级别</param>
        /// <returns>是否加载成功</returns>
        public bool LoadParametersFromFile(string filePath, ParameterLevel level)
        {
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_set_param_by_file(_hCapture, ConvertLevel(level), filePath);
        }

        /// <summary>
        /// 转换参数级别为Bopixel.scap_level
        /// </summary>
        /// <param name="level">参数级别</param>
        /// <returns>转换后的参数级别</returns> 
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

        /// <summary>
        /// 获取最后一个错误信息
        /// </summary>
        /// <returns>错误信息字符串</returns>
        public string GetLastError()
        {
            return BopixelSdkManager.Instance.GetLastError();
        }

        #endregion

        #region 设备信息

        /// <summary>
        /// 获取相机信息
        /// </summary>
        public bool GetCameraInfo(out Bopixel.cxp_std_features cameraInfo)
        {
            cameraInfo = new Bopixel.cxp_std_features();
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_get_camera_info(_hCapture, ref cameraInfo, true);
        }

        /// <summary>
        /// 获取数据流信息
        /// </summary>
        public bool GetDataStreamInfo(out Bopixel.cxp_ds_info dsInfo)
        {
            dsInfo = new Bopixel.cxp_ds_info();
            if (_hCapture == nint.Zero) return false;
            return Bopixel.scap_get_data_stream_info(_hCapture, ref dsInfo, true);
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
            if (_disposed) return;

            if (disposing)
            {
                Close();
            }

            _disposed = true;
        }

        ~BopixelAdapter()
        {
            Dispose(false);
        }

        #endregion
    }
}
