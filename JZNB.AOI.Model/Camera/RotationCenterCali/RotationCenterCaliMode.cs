using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.RotationCenterCali
{
    /// <summary>
    /// 旋转中心标定模式数据 - 用于标定过程
    /// </summary>
    public class RotationCenterCaliMode : ObservableObject, IDisposable
    {
        #region 模板相关

        /// <summary>
        /// 形状模板句柄
        /// </summary>
        public HTuple ShapeModelID { get; set; }

        /// <summary>
        /// 模板是否已训练
        /// </summary>
        public bool IsPatternTrained { get; set; } = false;

        /// <summary>
        /// 模板训练图像
        /// </summary>
        public HObject TrainImage { get; set; }

        /// <summary>
        /// 模板训练区域
        /// </summary>
        public HObject TrainRegion { get; set; }

        /// <summary>
        /// 模板中心行坐标
        /// </summary>
        public double PatternCenterRow { get; set; }

        /// <summary>
        /// 模板中心列坐标
        /// </summary>
        public double PatternCenterCol { get; set; }

        #endregion

        #region 标定参数

        /// <summary>
        /// 起始角度 (度)
        /// </summary>
        public double StartAngle { get; set; } = 0;

        /// <summary>
        /// 结束角度 (度)
        /// </summary>
        public double EndAngle { get; set; } = 360;

        /// <summary>
        /// 角度步长 (度)
        /// </summary>
        public double AngleStep { get; set; } = 30;

        /// <summary>
        /// 每个位置的稳定等待时间 (ms)
        /// </summary>
        public int StabilizationDelay { get; set; } = 300;

        #endregion

        #region 标定点数据

        /// <summary>
        /// R轴旋转角度列表 (度)
        /// </summary>
        public List<double> RotationAngles { get; set; } = new List<double>();

        /// <summary>
        /// 特征点像素行坐标列表 (Row/Y)
        /// </summary>
        public List<double> PixelRows { get; set; } = new List<double>();

        /// <summary>
        /// 特征点像素列坐标列表 (Col/X)
        /// </summary>
        public List<double> PixelCols { get; set; } = new List<double>();

        /// <summary>
        /// 匹配分数列表
        /// </summary>
        public List<double> MatchScores { get; set; } = new List<double>();

        #endregion

        #region 标定结果

        /// <summary>
        /// 标定是否完成
        /// </summary>
        public bool IsCalibrated { get; set; } = false;

        /// <summary>
        /// 旋转中心行坐标 (pixel)
        /// </summary>
        public double CenterRow { get; set; }

        /// <summary>
        /// 旋转中心列坐标 (pixel)
        /// </summary>
        public double CenterCol { get; set; }

        /// <summary>
        /// 拟合圆半径 (pixel)
        /// </summary>
        public double FitRadius { get; set; }

        #endregion

        #region 方法

        /// <summary>
        /// 清除标定点数据
        /// </summary>
        public void ClearPoints()
        {
            RotationAngles.Clear();
            PixelRows.Clear();
            PixelCols.Clear();
            MatchScores.Clear();
            IsCalibrated = false;
        }

        /// <summary>
        /// 添加标定点
        /// </summary>
        public void AddPoint(double angle, double row, double col, double score)
        {
            RotationAngles.Add(angle);
            PixelRows.Add(row);
            PixelCols.Add(col);
            MatchScores.Add(score);
        }

        /// <summary>
        /// 获取标定点数量
        /// </summary>
        public int PointCount => RotationAngles.Count;

        /// <summary>
        /// 计算需要的标定点数量
        /// </summary>
        public int GetTotalPointCount()
        {
            if (AngleStep <= 0) return 0;
            //计算总步数（向上取整后+1）
            return (int)Math.Ceiling((EndAngle - StartAngle) / AngleStep) + 1;
        }

        #endregion

        #region IDisposable

        private bool _disposed = false;

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                if (ShapeModelID != null && ShapeModelID.Length > 0)
                {
                    try
                    {
                        HOperatorSet.ClearShapeModel(ShapeModelID);
                    }
                    catch { }
                }

                TrainImage?.Dispose();
                TrainRegion?.Dispose();
            }

            _disposed = true;
        }

        ~RotationCenterCaliMode()
        {
            Dispose(false);
        }

        #endregion
    }
}
