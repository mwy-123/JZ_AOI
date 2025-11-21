using JZNB.AOI.Manual.Turret;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Media3D;

namespace JZNB.AOI.Manual.Camera
{
    /// <summary>
    /// 供相机工厂创建实例使用的相机品牌
    /// </summary>
    public enum CameraBrand : int
    {
        /// <summary>
        /// 目前主检相机用了
        /// </summary>
        Euresys = 0,
    }
    /// <summary>
    /// 供内部调用的相机ID
    /// </summary>
    public enum CameraID : int
    {
        InspectCamera,
        //默认值
        NotChoose
    }
    public class CameraParam
    {
        /// <summary>
        /// 是否启用相机
        /// </summary>
        private bool enable;
        public bool Enable
        {
            get { return enable; }
            set { enable = value; }
        }
        /// <summary>
        /// 相机厂商
        /// </summary>
        private CameraBrand cameraBrand;
        public CameraBrand CameraBrand
        {
            get { return cameraBrand; }
            set { cameraBrand = value; }
        }
        /// <summary>
        /// 相机ID(供内部调用)
        /// </summary>
        private CameraID cameraID;
        [CompareObjectKey]
        public CameraID CameraID
        {
            get { return cameraID; }
            set { cameraID = value; }
        }
        /// <summary>
        /// 默认宽度
        /// </summary>
        private int defaultWidth = 3008;
        public int DefaultWidth
        {
            get { return defaultWidth; }
            set { defaultWidth = value; }
        }
        /// <summary>
        /// 默认高度
        /// </summary>
        private int defaultHeight = 3072;
        public int DefaultHeight
        {
            get { return defaultHeight; }
            set { defaultHeight = value; }
        }

        /// <summary>
        /// 最大宽度
        /// </summary>
        private int maxWidth = 4096;
        public int MaxWidth
        {
            get { return maxWidth; }
            set { maxWidth = value; }
        }

        /// <summary>
        /// 最大高度
        /// </summary>
        private int maxHeight = 3072;
        public int MaxHeight
        {
            get { return maxHeight; }
            set { maxHeight = value; }
        }

        /// <summary>
        /// 最大曝光值
        /// </summary>
        private int dataBits = 50;
        public int DataBits
        {
            get { return dataBits; }
            set { dataBits = value; }
        }

        /// <summary>
        /// 最小曝光值
        /// </summary>
        private int minExposureTime = 1;
        public int MinExposureTime
        {
            get { return minExposureTime; }
            set { minExposureTime = value; }
        }

        /// <summary>
        /// 最大采集速度
        /// </summary>
        private int maxAcquisitionRate = 227;
        public int MaxAcquisitionRate
        {
            get { return maxAcquisitionRate; }
            set { maxAcquisitionRate = value; }
        }

        /// <summary>
        /// 最小采集速度
        /// </summary>
        private int minAcquisitionRate = 1;
        public int MinAcquisitionRate
        {
            get { return minAcquisitionRate; }
            set { minAcquisitionRate = value; }
        }

        /// <summary>
        /// X方向偏移值
        /// </summary>
        private int offsetX = 544;
        public int OffsetX
        {
            get { return offsetX; }
            set { offsetX = value; }
        }

        /// <summary>
        /// Y方向偏移值
        /// </summary>
        private int offsetY = 0;
        public int OffsetY
        {
            get { return offsetY; }
            set { offsetY = value; }
        }
        /// <summary>
        /// 相机逻辑增益
        /// </summary>
        private int gainAnalog = 1;
        public int GainAnalog
        {
            get { return gainAnalog; }
            set { gainAnalog = value; }
        }


        /// <summary>
        /// 相机数字增益
        /// </summary>
        private int gainDigital = 1;
        public int GainDigital
        {
            get { return gainDigital; }
            set { gainDigital = value; }
        }

        /// <summary>
        /// 相机扫描方向
        /// </summary>
        private string cameraScanDirection = "Forward";
        public string CameraScanDirection
        {
            get { return cameraScanDirection; }
            set { cameraScanDirection = value; }
        }

        /// <summary>
        /// 像素图片格式
        /// </summary>
        private string imagePixelFormat = "GRAY8";
        public string ImagePixelFormat
        {
            get { return imagePixelFormat; }
            set { imagePixelFormat = value; }
        }
    }
}
