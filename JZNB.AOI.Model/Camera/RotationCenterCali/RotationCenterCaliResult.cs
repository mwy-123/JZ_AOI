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
        private bool success;

        [SugarColumn(IsNullable = true)]
        public bool Success
        {
            get { return success; }
            set { success = value;  OnPropertyChanged(); }
        }


        /// <summary>
        /// 错误信息
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string ErrorMessage { get; set; } = string.Empty;

        #region 旋转中心坐标
        /// <summary>
        /// 拟合圆圆心行坐标 机械坐标
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double CenterRow { get; set; }

        /// <summary>
        /// 拟合圆圆心列坐标 - 机械坐标
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double CenterCol { get; set; }

        #endregion

        #region 拟合参数
        /// <summary>
        /// 拟合圆的半径 (mm)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double FitRadiusMm { get; set; }

        [SugarColumn(IsNullable = true)]
        public double FitRadius { get; set; }

        /// <summary>
        /// RMS拟合误差 (pixel)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double RmsError { get; set; }

        /// <summary>
        /// 最大拟合误差 (pixel)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double MaxError { get; set; }

        /// <summary>
        /// 标定点数量
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public int PointCount { get; set; }

        #endregion

        #region 标定参数记录

        /// <summary>
        /// 起始角度 (度)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double StartAngle { get; set; }

        /// <summary>
        /// 结束角度 (度)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double EndAngle { get; set; }

        /// <summary>
        /// 角度步长 (度)
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double AngleStep { get; set; }

        /// <summary>
        /// 标定时间
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public DateTime CalibrationTime { get; set; } = DateTime.Now;

        #endregion
    }
}
