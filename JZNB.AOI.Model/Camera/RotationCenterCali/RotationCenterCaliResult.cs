using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.RotationCenterCali
{
    public class RotationCenterCaliResult : ObservableObject
    {
        /// <summary>
        /// 主键ID
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int RotationCenterCaliID { get; set; }

        /// <summary>
        /// 是否标定成功
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string ErrorMessage { get; set; } = string.Empty;

        #region 旋转中心坐标（像素坐标系）

        /// <summary>
        /// 旋转中心 - 像素行坐标 (Row/Y)
        /// </summary>
        public double CenterRow { get; set; }

        /// <summary>
        /// 旋转中心 - 像素列坐标 (Col/X)
        /// </summary>
        public double CenterCol { get; set; }

        #endregion

        #region 旋转中心坐标（相对于图像中心的偏移，单位：mm）

        /// <summary>
        /// 旋转中心相对于图像中心的X偏移 (mm)
        /// <para>正值表示旋转中心在图像中心的右侧</para>
        /// </summary>
        public double OffsetX { get; set; }

        /// <summary>
        /// 旋转中心相对于图像中心的Y偏移 (mm)
        /// <para>正值表示旋转中心在图像中心的下方</para>
        /// </summary>
        public double OffsetY { get; set; }

        #endregion

        #region 拟合参数

        /// <summary>
        /// 拟合圆的半径 (pixel)
        /// </summary>
        public double FitRadius { get; set; }

        /// <summary>
        /// 拟合圆的半径 (mm)
        /// </summary>
        public double FitRadiusMm { get; set; }

        /// <summary>
        /// RMS拟合误差 (pixel)
        /// </summary>
        public double RmsError { get; set; }

        /// <summary>
        /// 最大拟合误差 (pixel)
        /// </summary>
        public double MaxError { get; set; }

        /// <summary>
        /// 标定点数量
        /// </summary>
        public int PointCount { get; set; }

        #endregion

        #region 标定参数记录

        /// <summary>
        /// 起始角度 (度)
        /// </summary>
        public double StartAngle { get; set; }

        /// <summary>
        /// 结束角度 (度)
        /// </summary>
        public double EndAngle { get; set; }

        /// <summary>
        /// 角度步长 (度)
        /// </summary>
        public double AngleStep { get; set; }

        /// <summary>
        /// 标定时使用的像素尺寸X (mm/pixel)
        /// </summary>
        public double PixelSizeX { get; set; }

        /// <summary>
        /// 标定时使用的像素尺寸Y (mm/pixel)
        /// </summary>
        public double PixelSizeY { get; set; }

        /// <summary>
        /// 标定时间
        /// </summary>
        public DateTime CalibrationTime { get; set; } = DateTime.Now;

        #endregion

        #region 标定点数据（用于验证和可视化）

        /// <summary>
        /// 各角度下的像素X坐标列表
        /// </summary>
        [SugarColumn(IsJson = true, ColumnDataType = "text", IsNullable = true)]
        public double[] PixelColList { get; set; }

        /// <summary>
        /// 各角度下的像素Y坐标列表
        /// </summary>
        [SugarColumn(IsJson = true, ColumnDataType = "text", IsNullable = true)]
        public double[] PixelRowList { get; set; }

        /// <summary>
        /// 各角度列表 (JSON存储)
        /// </summary>
        [SugarColumn(IsJson = true, ColumnDataType = "text", IsNullable = true)]
        public double[] AngleList { get; set; }

        #endregion
    }
}
