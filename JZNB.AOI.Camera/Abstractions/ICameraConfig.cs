using JZNB.AOI.Camera.Models;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using PixelFormat = JZNB.AOI.Common.PixelFormat;

namespace JZNB.AOI.Camera.Abstractions
{
    /// <summary>
    /// 相机参数接口
    /// </summary>
    public interface ICameraConfig
    {
        #region 基本参数
        /// <summary>
        /// 相机ID
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 用户自定义ID
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 设备ID
        /// </summary>
        public string DeviceId { get; set; }
        /// <summary>
        /// 厂商名称
        /// </summary>
        public string VendorName { get; set; }

        /// <summary>
        /// 型号名称
        /// </summary>
        public string ModelName { get; set; }

        /// <summary>
        /// 序列号
        /// </summary>
        public string SerialNumber { get; set; }

        /// <summary>
        /// 设备版本
        /// </summary>
        public string DeviceVersion { get; set; }

        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; set; }

        /// <summary>
        /// 连接类型
        /// </summary>
        public ConnectionType ConnectionType { get; set; }

        /// <summary>
        /// 传输层类型 (CXP/CL等)
        /// </summary>
        public string TransportLayerType { get; set; }

        /// <summary>
        /// 采集卡索引
        /// </summary>
        public uint CardIndex { get; set; }

        /// <summary>
        /// 相机索引
        /// </summary>
        public uint CameraIndex { get; set; }

        /// <summary>
        /// 是否可用
        /// </summary>
        public bool IsAvailable { get; set; }

        /// <summary>
        /// 访问状态
        /// </summary>
        public uint AccessStatus { get; set; }

        #endregion

        #region 图片参数

        /// <summary>
        /// 图像宽度
        /// </summary>
        long Width { get; set; }

        /// <summary>
        /// 图像高度
        /// </summary>
        long Height { get; set; }

        /// <summary>
        /// X偏移
        /// </summary>
        long OffsetX { get; set; }

        /// <summary>
        /// Y偏移
        /// </summary>
        long OffsetY { get; set; }

        /// <summary>
        /// 像素格式
        /// </summary>
        PixelFormat PixelFormat { get; set; }

        #endregion

        #region 曝光与增益

        /// <summary>
        /// 曝光时间(微秒)
        /// </summary>
        double ExposureTime { get; set; }

        /// <summary>
        /// 增益
        /// </summary>
        double Gain { get; set; }

        #endregion

        #region 触发设置

        /// <summary>
        /// 触发模式
        /// </summary>
        TriggerMode TriggerMode { get; set; }

        /// <summary>
        /// 触发源
        /// </summary>
        TriggerSource TriggerSource { get; set; }

        /// <summary>
        /// 触发激活方式
        /// </summary>
        TriggerActivation TriggerActivation { get; set; }

        #endregion
    }
}
