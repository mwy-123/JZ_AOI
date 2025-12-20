using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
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
    public class PixelSizeCaliResult: ObservableObject
    {

        private int pixelSizeCaliID;

        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int PixelSizeCaliID
        {
            get { return pixelSizeCaliID; }
            set { pixelSizeCaliID = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 是否成功
        /// </summary>
        private bool success;

        public bool Success
        {
            get { return success; }
            set { success = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 错误信息
        /// </summary>
        private string errorMessage = string.Empty;

        [SugarColumn(IsNullable = true)]
        public string ErrorMessage
        {
            get { return errorMessage; }
            set { errorMessage = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// X方向像素尺寸 (mm/pixel)
        /// </summary>
        private double pixelSizeX;

        public double PixelSizeX
        {
            get { return pixelSizeX; }
            set { pixelSizeX = value;  OnPropertyChanged(); }
        }


        /// <summary>
        /// Y方向像素尺寸 (mm/pixel)
        /// </summary>
        private double pixelSizeY;

        public double PixelSizeY
        {
            get { return pixelSizeY; }
            set { pixelSizeY = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 旋转角度 (度)
        /// </summary>
        private double rotationDeg;

        public double RotationDeg
        {
            get { return rotationDeg; }
            set { rotationDeg = value;  OnPropertyChanged(); }
        }


        /// <summary>
        /// RMS误差 (pixel)
        /// </summary>
        private double rmsError;

        public double RmsError
        {
            get { return rmsError; }
            set { rmsError = value;  OnPropertyChanged(); }
        }


        /// <summary>
        /// 最大误差 (pixel)
        /// </summary>

        private double maxError;

        public double MaxError
        {
            get { return maxError; }
            set { maxError = value;  OnPropertyChanged(); }
        }


        private double[] homMat2D;

        /// <summary>
        /// 仿射变换矩阵 -> 九点标定得到的二维仿射变换矩阵
        /// </summary>
        [SugarColumn(IsJson = true, ColumnDataType = "text", IsNullable = true)]
        public double[] HomMat2D
        {
            get { return homMat2D; }
            set { homMat2D = value; OnPropertyChanged(); }
        }



        private HTuple mat2D;
        /// <summary>
        /// 九点标定拿到的句柄
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public HTuple Mat2D
        {
            get { return mat2D; }
            set { mat2D = value;  OnPropertyChanged(); }
        }



        /// <summary>
        /// 标定点数量
        /// </summary>
        private int pointCount;

        public int PointCount
        {
            get { return pointCount; }
            set { pointCount = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 将 double[] 数组转换为 HTuple 仿射变换矩阵
        /// </summary>
        /// <returns>HTuple类型的仿射变换矩阵</returns>
        public HTuple DoublesToMat2D()
        {
            // 检查数据有效性
            if (HomMat2D == null || HomMat2D.Length != 6)
            {
                throw new ArgumentException("仿射变换矩阵数据无效，必须包含6个元素");
            }

            if (Mat2D == null)
            {
                // 方法1：直接使用 HTuple 构造函数（推荐，最简洁）
                Mat2D = new HTuple(HomMat2D);
            }

            return Mat2D;
        }
    }
}
