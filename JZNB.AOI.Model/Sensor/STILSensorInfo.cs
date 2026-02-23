using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Sensor
{
    public class STILSensorInfo
    {
        /// <summary>
        /// 测量值
        /// </summary>
        public double measureValue { get; set; } = 0;
        /// <summary>
        /// 有效百分比
        /// </summary>
        public double effectivePercentage { get; set; } = 0;
    }
}
