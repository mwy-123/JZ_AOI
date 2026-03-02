using JZNB.AOI.Model.Sensor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Sensor
{
    public interface IThicknessMeasureSensorService
    {
        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected { get; }
        /// <summary>
        /// 连接
        /// </summary>
        /// <param name="ip">IP</param>
        bool Connect(string ip);

        /// <summary>
        /// 断开
        /// </summary>
        void Disconnect();
        /// <summary>
        /// 开始单次采集
        /// </summary>
        /// <returns></returns>
        STILSensorInfo StartOneAcquisition();

        /// <summary>
        /// 停止采集
        /// </summary>
        /// <returns></returns>
        bool StopAcquisition();

    }
}
