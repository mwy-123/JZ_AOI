using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperResults
{
    /// <summary>
    /// 距离测量结果
    /// </summary>
    public class DistanceResult
    {
        /// <summary>
        /// 最小距离
        /// </summary>
        public double MinDistance { get; set; }

        /// <summary>
        /// 最大距离
        /// </summary>
        public double MaxDistance { get; set; }

        /// <summary>
        /// 平均距离
        /// </summary>
        public double AvgDistance { get; set; }

        /// <summary>
        /// 测量是否有效
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// 参考点1（行坐标）
        /// </summary>
        public double RefRow1 { get; set; }

        /// <summary>
        /// 参考点1（列坐标）
        /// </summary>
        public double RefColumn1 { get; set; }

        /// <summary>
        /// 参考点2（行坐标）
        /// </summary>
        public double RefRow2 { get; set; }

        /// <summary>
        /// 参考点2（列坐标）
        /// </summary>
        public double RefColumn2 { get; set; }
    }
}
