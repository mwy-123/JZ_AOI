using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.NinePointCali
{
    /// <summary>
    /// 九点标定结果
    /// </summary>
    public class PixelSizeCaliResult
    {
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int PixelSizeCaliID { get; set; }
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// X方向像素尺寸 (mm/pixel)
        /// </summary>
        public double PixelSizeX { get; set; }

        /// <summary>
        /// Y方向像素尺寸 (mm/pixel)
        /// </summary>
        public double PixelSizeY { get; set; }

        /// <summary>
        /// 旋转角度 (度)
        /// </summary>
        public double RotationDeg { get; set; }

        /// <summary>
        /// RMS误差 (pixel)
        /// </summary>
        public double RmsError { get; set; }

        /// <summary>
        /// 最大误差 (pixel)
        /// </summary>
        public double MaxError { get; set; }

        /// <summary>
        /// 仿射变换矩阵
        /// </summary>
        [SugarColumn(IsJson = true, ColumnDataType = "text", IsNullable = true)]
        public double[] HomMat2D { get; set; }

        /// <summary>
        /// 标定点数量
        /// </summary>
        public int PointCount { get; set; }
    }
}
