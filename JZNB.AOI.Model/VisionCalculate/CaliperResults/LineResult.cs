using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperResults
{
    /// <summary>
    /// 直线拟合结果
    /// </summary>
    public class LineResult : CaliperResultBase
    {
        /// <summary>
        /// 起点行坐标
        /// </summary>
        public double Row1 { get; set; }

        /// <summary>
        /// 起点列坐标
        /// </summary>
        public double Column1 { get; set; }

        /// <summary>
        /// 终点行坐标
        /// </summary>
        public double Row2 { get; set; }

        /// <summary>
        /// 终点列坐标
        /// </summary>
        public double Column2 { get; set; }

        /// <summary>
        /// 直线角度（度）
        /// </summary>
        public double Angle => Math.Atan2(Row2 - Row1, Column2 - Column1) * 180.0 / Math.PI;

        /// <summary>
        /// 直线长度
        /// </summary>
        public double Length => Math.Sqrt(Math.Pow(Row2 - Row1, 2) + Math.Pow(Column2 - Column1, 2));

        /// <summary>
        /// 拟合是否有效
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// 用于拟合的点数
        /// </summary>
        public int PointCount { get; set; }

        /// <summary>
        /// 拟合残差
        /// </summary>
        public double Residual { get; set; }

        /// <summary>
        /// 直线XLD轮廓
        /// </summary>
        public HObject LineContour { get; set; }

        /// <summary>
        /// 计算点到直线的距离
        /// </summary>
        public double DistanceToPoint(double row, double column)
        {
            double dx = Column2 - Column1;
            double dy = Row2 - Row1;
            double len = Math.Sqrt(dx * dx + dy * dy);

            if (len < 1e-10) return Math.Sqrt(Math.Pow(row - Row1, 2) + Math.Pow(column - Column1, 2));

            return Math.Abs(dy * column - dx * row + Column2 * Row1 - Column1 * Row2) / len;
        }

        /// <summary>
        /// 计算两直线的夹角（弧度）
        /// </summary>
        public double AngleBetween(LineResult other)
        {
            if (other == null) return 0;
            double angle = Math.Abs(this.Angle - other.Angle);
            if (angle > Math.PI) angle = 2 * Math.PI - angle;
            return angle;
        }
    }
}
