using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// 卡尺辅助工具类
    /// </summary>
    public static class CaliperHelper
    {
        #region 角度转换

        /// <summary>
        /// 角度转弧度
        /// </summary>
        public static double DegreeToRadian(double degree)
        {
            return degree * Math.PI / 180.0;
        }

        /// <summary>
        /// 弧度转角度
        /// </summary>
        public static double RadianToDegree(double radian)
        {
            return radian * 180.0 / Math.PI;
        }

        #endregion

        #region 几何计算

        /// <summary>
        /// 计算两点之间的距离
        /// </summary>
        public static double CalculateDistance(double row1, double col1, double row2, double col2)
        {
            return Math.Sqrt(Math.Pow(row2 - row1, 2) + Math.Pow(col2 - col1, 2));
        }

        /// <summary>
        /// 计算两点连线与X轴的夹角（弧度）
        /// </summary>
        public static double CalculateAngle(double row1, double col1, double row2, double col2)
        {
            return Math.Atan2(row2 - row1, col2 - col1);
        }

        /// <summary>
        /// 计算点到直线的距离
        /// </summary>
        public static double DistancePointToLine(double pointRow, double pointCol,
            double lineRow1, double lineCol1, double lineRow2, double lineCol2)
        {
            double dx = lineCol2 - lineCol1;
            double dy = lineRow2 - lineRow1;
            double len = Math.Sqrt(dx * dx + dy * dy);

            if (len < 1e-10)
                return CalculateDistance(pointRow, pointCol, lineRow1, lineCol1);

            return Math.Abs(dy * pointCol - dx * pointRow + lineCol2 * lineRow1 - lineCol1 * lineRow2) / len;
        }

        /// <summary>
        /// 计算旋转矩形边的中点坐标
        /// </summary>
        public static void GetRectangle2EdgeMidpoints(double centerRow, double centerCol, double phi,
            double length1, double length2,
            out double[] rows, out double[] cols)
        {
            rows = new double[4];
            cols = new double[4];

            double cos = Math.Cos(phi);
            double sin = Math.Sin(phi);

            // 上边中点
            rows[0] = centerRow - length2 * cos;
            cols[0] = centerCol - length2 * sin;

            // 右边中点
            rows[1] = centerRow + length1 * sin;
            cols[1] = centerCol + length1 * cos;

            // 下边中点
            rows[2] = centerRow + length2 * cos;
            cols[2] = centerCol + length2 * sin;

            // 左边中点
            rows[3] = centerRow - length1 * sin;
            cols[3] = centerCol - length1 * cos;
        }

        #endregion

        #region Halcon字符串转换

        /// <summary>
        /// 边缘极性枚举转Halcon字符串
        /// </summary>
        public static string TransitionToString(EdgeTransition transition)
        {
            return transition switch
            {
                EdgeTransition.Positive => "positive",
                EdgeTransition.Negative => "negative",
                _ => "all"
            };
        }

        /// <summary>
        /// 边缘选择枚举转Halcon字符串
        /// </summary>
        public static string SelectToString(EdgeSelect select)
        {
            return select switch
            {
                EdgeSelect.First => "first",
                EdgeSelect.Last => "last",
                EdgeSelect.Max => "max",
                _ => "all"
            };
        }

        /// <summary>
        /// 拟合类型枚举转Halcon字符串
        /// </summary>
        public static string FitTypeToString(FitType fitType)
        {
            return fitType switch
            {
                FitType.LeastSquares => "regression",
                FitType.Tukey => "tukey",
                FitType.Huber => "huber",
                FitType.Ransac => "ransac",
                _ => "tukey"
            };
        }

        #endregion

    }
}
