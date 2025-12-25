using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperResults
{
    /// <summary>
    /// 单个边缘点信息
    /// </summary>
    public class EdgePoint
    {
        /// <summary>
        /// 行坐标
        /// </summary>
        public double Row { get; set; }

        /// <summary>
        /// 列坐标
        /// </summary>
        public double Column { get; set; }

        /// <summary>
        /// 边缘幅度（梯度强度）
        /// </summary>
        public double Amplitude { get; set; }

        /// <summary>
        /// 到前一个边缘的距离
        /// </summary>
        public double Distance { get; set; }

        /// <summary>
        /// 是否为有效边缘
        /// </summary>
        public bool IsValid { get; set; } = true;

        /// <summary>
        /// 边缘索引
        /// </summary>
        public int Index { get; set; }

        public EdgePoint() { }

        public EdgePoint(double row, double column, double amplitude = 0, double distance = 0)
        {
            Row = row;
            Column = column;
            Amplitude = amplitude;
            Distance = distance;
            IsValid = true;
        }

        public override string ToString()
        {
            return $"({Row:F2}, {Column:F2}) Amp:{Amplitude:F2}";
        }
    }
}
