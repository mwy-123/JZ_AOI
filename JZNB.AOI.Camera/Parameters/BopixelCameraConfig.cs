using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Cameras.FrameGrabber;
using JZNB.AOI.Camera.Models;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Media;
using PixelFormat = JZNB.AOI.Common.PixelFormat;

namespace JZNB.AOI.Camera.Parameters
{
    public class BopixelCameraConfig : ICameraConfig
    {
        #region 基本参数
        //[SugarColumn]：SQLSugar 的特性，用于配置该属性与数据库表字段的映射关系。
        //IsIdentity = true：表示该字段是 自增列（数据库会自动为新记录分配唯一值，无需手动插入）。
        //IsPrimaryKey = true：表示该字段是 主键（唯一标识一条记录，确保数据唯一性）。
        /// <summary>
        /// 相机ID
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { get; set; }

        /// <summary>
        /// 相机自定义名称
        /// </summary>
        public string Name { get; set; }="";

        /// <summary>
        /// 设备ID
        /// </summary>
        public string DeviceId { get; set; } = "";
        /// <summary>
        /// 厂商名称
        /// </summary>
        public string VendorName { get; set; } = "";

        /// <summary>
        /// 型号名称
        /// </summary>
        public string ModelName { get; set; } = "";

        /// <summary>
        /// 序列号
        /// </summary>
        public string SerialNumber { get; set; } = "";

        /// <summary>
        /// 设备版本
        /// </summary>
        public string DeviceVersion { get; set; } = "";

        /// <summary>
        /// 显示名称
        /// </summary>
        public string DisplayName { get; set; } = "";

        /// <summary>
        /// 连接类型
        /// </summary>
        public ConnectionType ConnectionType { get; set; }

        /// <summary>
        /// 传输层类型 (CXP/CL等)
        /// </summary>
        public string TransportLayerType { get; set; } = "";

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

        public long Width { get; set; }


        public long Height { get; set; }

        public long OffsetX { get; set; }

        public long OffsetY { get; set; }

        public PixelFormat PixelFormat { get; set; }

        #endregion

        #region 曝光与增益
        public double ExposureTime { get; set; }

        public double Gain { get; set; }

        #endregion

        #region 触发设置

        public TriggerMode TriggerMode { get; set; }

        public TriggerSource TriggerSource { get; set; }

        public TriggerActivation TriggerActivation { get; set; }

        #endregion

        #region 设备层触发参数

        /// <summary>
        /// 触发周期(微秒)
        /// </summary>
        public double DeviceFramePeriod { get; set; } = 10000.0;

        /// <summary>
        /// 设备曝光时间(微秒)
        /// </summary>
        public double DeviceExposureTime { get; set; } = 1000.0;

        /// <summary>
        /// 触发脉冲数量
        /// </summary>
        public long DevicePulseNumber { get; set; } = 1;

        /// <summary>
        /// 硬触发输入端口
        /// </summary>
        public string HardwareTriggerInput { get; set; } = "IIN11";

        /// <summary>
        /// 去毛刺时间(微秒)
        /// </summary>
        public double GlitchFilterTime { get; set; } = 1.0;

        #endregion
    }
}
