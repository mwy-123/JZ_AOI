using HalconDotNet;
using JZNB.AOI.Manual.Views;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using WindowsFormsApp1;
using WpfApp1;

namespace JZNB.AOI.Manual.Camera
{
    public class Camera_BoPixel : ICamera
    {
        bool isOpen = false;
        bool isLive = false;
        public string cameraSn = "";
        IntPtr h_scap = IntPtr.Zero;
        public Int64 m_width = 2560;
        public Int64 m_height = 2048;
        public bool IsConnected { get { return isOpen; } }

        public bool IsContinus { get { return isOpen && isLive; } }

        public string CameraSn { get { return cameraSn; } }

        public int CameraId { get; set; }
        public Camera_BoPixel(int nId)
        {
            CameraId = nId;
        }
        /// <summary>
        /// 根据序号打开相机
        /// </summary>
        /// <param name="Index">默认是0，只有在多相机且同个品牌下才需要使用大于0的数值</param>
        /// <returns>是否打开成功</returns>
        public bool OpenCamera()
        {
            uint card_index = 0;
            uint camera_index = (uint)CameraId;
            isOpen = false;
            try
            {
                //1, 打开0号卡
                IntPtr hCardA = LibScap.scap_create_card(card_index);
                if (hCardA == IntPtr.Zero)
                {
                    Console.WriteLine("Open capture card failed, press any key to exit!");
                    return false;
                }

                //1.1 配置采集卡-设备，链接模式
                //设置采集卡为"AAAA"，一卡一相机模式
                LibScap.scap_set_string(hCardA, LibScap.scap_level.scap_interface, "FirmwareMode", "AAAA");
                //设置连接速率为"Auto",建议使用“Default”模式，强连接根数检查
                bool res = LibScap.scap_set_integer(hCardA, LibScap.scap_level.scap_interface, "DeviceSelector", card_index);
                res = LibScap.scap_set_string(hCardA, LibScap.scap_level.scap_interface, "CxpLinkConfiguration", "Auto");

                //2.1 打开0号采集卡连接的0号相机，获取scap采集对象
                h_scap = LibScap.scap_create_by_camera(hCardA, camera_index);
                if (h_scap == IntPtr.Zero)
                {
                    //方法2，获取错误值和错误日志, 错误值 参考GC_ERROR
                    UInt64 err_len = 1024;
                    StringBuilder err_text = new StringBuilder(1024);
                    int error = LibScap.scap_get_last_error_info(err_text, ref err_len);
                    Console.WriteLine("scap_create_by_camera error is {0}, info:{1}\n", error, err_text);
                    Console.WriteLine("Open camera failed, press any key to exit!");
                    return false;
                }
                else
                {
                    LibScap.scap_get_integer(h_scap, LibScap.scap_level.scap_camera, "Width", ref m_width);
                    LibScap.scap_get_integer(h_scap, LibScap.scap_level.scap_camera, "Height", ref m_height);
                    isOpen = true;
                    return true;
                }
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        ///// <summary>
        ///// 根据SN打开相机
        ///// </summary>
        ///// <param name="SN">要打开的相机SN</param>
        ///// <returns>是否打开成功</returns>
        //bool OpenCamera(string SN);

        /// <summary>
        /// 关闭相机
        /// </summary>
        public void CloseCamera()
        {
            try
            {
                isOpen = false;
                isLive = false;
                LibScap.scap_close_by_card(h_scap);
                h_scap = IntPtr.Zero;
            }
            catch (Exception ex)
            {

            }
        }
        /// <summary>
        /// 设置为  硬件触发模式：外界输入信号来触发拍照，帧率由外部信号频率决定
        /// </summary>
        /// <param name="IsTrigger">是否为触发模式</param>
        public void SetHardwareTriggeMode()
        {

        }
        private bool IsGrabbing = false;
        private Thread _grabThread;
        /// <summary>
        /// 使用硬件触发模式来开始采集
        /// </summary>
        /// <param name="ImageDele"></param>
        public HImage StartGrabingByHardwareTrigger()
        {
            HImage hImage= null;
            if (!LibScap.scap_start(h_scap, 10)) // 10个缓冲区
            {
                return hImage;
            }
            IntPtr hBuf = IntPtr.Zero;
            IntPtr pBase = IntPtr.Zero;
            UInt64 bufSize = 0;

            // 获取图像缓冲区（100ms超时）
            if (LibScap.scap_get_buf(h_scap, 100, ref hBuf, ref pBase, ref bufSize) && hBuf != IntPtr.Zero)
            {
                LibScap.cxp_buf_info bufInfo = new LibScap.cxp_buf_info();

                if (LibScap.scap_get_buf_info(h_scap, hBuf, ref bufInfo, true))
                {
                    // 转换为 Halcon 图像
                     hImage = ImageConverter.ConvertToHImage(pBase, bufInfo);
                    LibScap.scap_back_buffer(h_scap, hBuf);
                    // 触发 Halcon 图像事件
                    //CameraMgr.GetHandler().ImageGrabbed?.Invoke(halconImage);

                    // 同时转换为 BitmapSource（如果需要）
                    //try
                    //{
                    //    BitmapSource bitmap = ImageConverter.ConvertHImageToBitmapSource(halconImage);
                    //    BitmapImageGrabbed?.Invoke(bitmap);
                    //}
                    //catch (Exception ex)
                    //{
                    //    Debug.WriteLine($"Bitmap 转换失败: {ex.Message}");
                    //}
                }
            }
            return hImage;
        }

        /// <summary>
        /// 设置为  FreeRun模式：使用设置的帧率自由采集
        /// </summary>
        public void SetFreeRunMode()
        {

        }
        /// <summary>
        /// 清除图像处理事件，并且停止采集(不管是硬件触发模式还是freerun模式都能停下来)
        /// </summary>
        public void StopGrabber()
        {

        }
        /// <summary>
        /// 采集单张，一般是使用软触发来即时采集
        /// </summary>
        /// <returns></returns>
        public void GrabOne()
        { }
        /// <summary>
        /// 获取某次硬件触发中收到的触发信号数量
        /// </summary>
        /// <returns></returns>
        public long GetTriggerCount()
        {
            return 0;
        }


        /// <summary>
        /// 设置相机ROI
        /// </summary>
        /// <param name="Width">宽度</param>
        /// <param name="Height">高度</param>
        /// <param name="XOffset">X方向偏移量</param>
        /// <param name="YOffset">Y方向偏移量</param>
        public void SetCameraROI(long Width, long Height, long XOffset = 0, long YOffset = 0)
        {

        }
        /// <summary>
        /// 设置曝光
        /// </summary>
        /// <param name="ExpoTime"></param>
        public bool SetExposure(double ExpoTime)
        {
            return LibScap.scap_set_float(h_scap, LibScap.scap_level.scap_device, "DeviceExposureTime", ExpoTime);
        }

        /// <summary>
        /// 设置增益
        /// </summary>
        /// <remarks>
        /// 使用中一般增益都是1，很少设置
        /// </remarks>
        /// <param name="gain"></param>
        public bool SetGain(double gain)
        {
            string gain_mode = "AnalogAll";
            //选择数字增益
            //gain_mode = "DigitalAll";
            //设置增益模式
            bool bRet = LibScap.scap_set_string(h_scap, LibScap.scap_level.scap_camera, "GainSelector", gain_mode);

            //设置增益
            bRet = LibScap.scap_set_float(h_scap, LibScap.scap_level.scap_camera, "Gain", gain);
            return bRet;
        }

        /// <summary>
        /// 获取相机当前的曝光以及曝光的最大、最小值
        /// </summary>
        /// <param name="curExp">当前曝光</param>
        /// <returns>0表示成功，非0表示失败</returns>
        public bool GetExpTimeRange(ref double curExp)
        {
            return LibScap.scap_get_float(h_scap, LibScap.scap_level.scap_device, "DeviceExposureTime", ref curExp);
        }

        /// <summary>
        /// 获取相机当前的增益值以及最大、最小值
        /// </summary>
        /// <param name="curGain">当前增益值</param>
        /// <returns>0表示成功，非0表示失败</returns>
        public bool GetGainRange(ref double curGain)
        {
            return LibScap.scap_get_float(h_scap, LibScap.scap_level.scap_camera, "Gain", ref curGain); ;
        }
        public double GetProgramGain()
        {
            return 0;
        }

        public void SetProgramGain(double pogramGain)
        {

        }

        public long GetRate()
        {
            return 0;
        }

        public void SetRate(double rate)
        {

        }
    }
}
