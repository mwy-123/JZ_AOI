using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Enums;
using JZNB.AOI.Camera.Models;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Services
{
    public class HIKCamera : ICamera
    {
        private System.Threading.Channels.Channel<ImageData>? _channel;
        private CancellationTokenSource? _cts;
        private Task? _dispatchLoop;

        public event EventHandler<ImageData>? FrameReceived;

        HIKConfig HIKConfig { get; set; }

        public HIKCamera(ICameraConfig config)
        {
            var hik = config as HIKConfig ?? throw new ArgumentException("Invalid config type");
            HIKConfig = hik;
        }

        public bool Close()
        {
            StopCapture();
            return true;
        }

        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public ICameraConfig GetCameraInfo()
        {
            throw new NotImplementedException();
        }

        public CameraState GetCameraState()
        {
            throw new NotImplementedException();
        }

        public long GetExposureTime()
        {
            throw new NotImplementedException();
        }

        public double GetFrameRate()
        {
            throw new NotImplementedException();
        }

        public double GetGain()
        {
            throw new NotImplementedException();
        }

        public System.Windows.Media.PixelFormat GetImageFormat()
        {
            throw new NotImplementedException();
        }

        public ImageData GrabSingleFrame()
        {
            throw new NotImplementedException();
        }

        public Task<ImageData> GrabSingleFrameAsync(CancellationToken token)
        {
            // 实际实现应调用 SDK 获取单帧；此处占位等待 Channel 中的下一帧
            if (_channel == null) throw new InvalidOperationException("Channel not initialized");
            return _channel.Reader.ReadAsync(token).AsTask();
        }

        public bool Init()
        {
            throw new NotImplementedException();
        }

        public bool Open(string SN)
        {
            throw new NotImplementedException();
        }

        public void RegisterFrameCallback(Action<ImageData> callback)
        {
            throw new NotImplementedException();
        }

        public void RegisterStatusCallback(Action<CameraState> callback)
        {
            throw new NotImplementedException();
        }

        public void SendSoftwareTrigger()
        {
            throw new NotImplementedException();
        }

        public void SetCameraState(CameraState cameraState)
        {
            throw new NotImplementedException();
        }

        public bool SetExposureTime(long microseconds)
        {
            throw new NotImplementedException();
        }

        public bool SetFrameRate(double fps)
        {
            throw new NotImplementedException();
        }

        public bool SetGain(double gainValue)
        {
            throw new NotImplementedException();
        }

        public bool SetTriggerMode(TriggerMode triggerMode)
        {
            throw new NotImplementedException();
        }

        public void StartCapture()
        {
            StartCapture(CancellationToken.None);
        }

        public void StopCapture()
        {
            var cts = _cts;
            _cts = null;
            cts?.Cancel();
            try { _dispatchLoop?.Wait(TimeSpan.FromSeconds(2)); } catch { }
            _dispatchLoop = null;
        }

        public void UnregisterFrameCallback()
        {
            throw new NotImplementedException();
        }

        public void StartCapture(CancellationToken token)
        {
            _channel ??= System.Threading.Channels.Channel.CreateBounded<ImageData>(new System.Threading.Channels.BoundedChannelOptions(256)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = System.Threading.Channels.BoundedChannelFullMode.DropOldest
            });

            _cts = CancellationTokenSource.CreateLinkedTokenSource(token);
            var linked = _cts.Token;

            _dispatchLoop = Task.Run(async () =>
            {
                try
                {
                    while (!linked.IsCancellationRequested)
                    {
                        var frame = await _channel.Reader.ReadAsync(linked);
                        FrameReceived?.Invoke(this, frame);
                    }
                }
                catch (OperationCanceledException) { }
            }, linked);

            // TODO: 这里应注册 SDK 回调，把采集到的帧写入 _channel.Writer
        }

        // 供 SDK 回调调用的占位方法
        private void OnSdkFrame(ImageData frame)
        {
            var ch = _channel;
            if (ch == null) return;
            ch.Writer.TryWrite(frame);
        }
    }
}
