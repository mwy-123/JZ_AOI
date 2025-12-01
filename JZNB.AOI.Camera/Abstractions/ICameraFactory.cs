using JZNB.AOI.Camera.Models;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Abstractions
{
    /// <summary>
    /// 相机工厂接口
    /// </summary>
    public interface ICameraFactory
    {
        /// <summary>
        /// 连接类型
        /// </summary>
        ConnectionType ConnectionType { get; }

        /// <summary>
        /// 枚举所有可用设备
        /// </summary>
        IReadOnlyList<ICameraConfig> EnumerateDevices();

        /// <summary>
        /// 创建相机实例
        /// </summary>
        ICamera CreateCamera(ICameraConfig info);

        /// <summary>
        /// 创建相机实例（通过索引）
        /// </summary>
        ICamera CreateCamera(uint cardIndex, uint cameraIndex);
    }
}
