using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Logging;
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
            get
            {
                if (mat2D == null)
                {
                    // 检查数据有效性
                    if (HomMat2D == null || HomMat2D.Length != 6)
                    {
                        LogService.Instance.Error("仿射变换矩阵数据无效，必须包含6个元素");
                        return null;
                    }
                    mat2D = new HTuple(HomMat2D);
                }
                return mat2D; 
            }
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
                LogService.Instance.Error("仿射变换矩阵数据无效，必须包含6个元素");
                return null;
            }

            if (Mat2D == null)
            {
                // 方法1：直接使用 HTuple 构造函数（推荐，最简洁）
                Mat2D = new HTuple(HomMat2D);
            }

            return Mat2D;
        }

        /// <summary>
        /// 像素坐标转换为机械坐标
        /// </summary>
        /// <param name="pixelRow">像素行坐标 (Y方向)</param>
        /// <param name="pixelCol">像素列坐标 (X方向)</param>
        /// <param name="imageCenterRow">图像中心行坐标 (Height/2)</param>
        /// <param name="imageCenterCol">图像中心列坐标 (Width/2)</param>
        /// <param name="currentMachineX">当前机械X坐标</param>
        /// <param name="currentMachineY">当前机械Y坐标</param>
        /// <returns>转换后的机械坐标 (X, Y)</returns>
        public (double X, double Y) PixelPosToMachinePos(
            double pixelRow,
            double pixelCol,
            double imageCenterRow,
            double imageCenterCol,
            double currentMachineX,
            double currentMachineY)
        {
            // 确保仿射变换矩阵已初始化
            DoublesToMat2D();

            // 计算像素坐标相对于图像中心的偏移量，并进行仿射变换
            HOperatorSet.AffineTransPoint2d(
                Mat2D,
                pixelRow - imageCenterRow,
                pixelCol - imageCenterCol,
                out HTuple resMachineX,
                out HTuple resMachineY);

            // 当前机械坐标减去偏移量得到目标机械坐标
            double machineX = currentMachineX - resMachineX;
            double machineY = currentMachineY - resMachineY;

            resMachineX.Dispose();
            resMachineY.Dispose();

            return (machineX, machineY);
        }

        /// <summary>
        /// 像素坐标转换为机械坐标（使用图像）
        /// </summary>
        /// <param name="pixelRow">像素行坐标 (Y方向)</param>
        /// <param name="pixelCol">像素列坐标 (X方向)</param>
        /// <param name="Image">图像</param>
        /// <param name="currentMachineX">当前机械X坐标</param>
        /// <param name="currentMachineY">当前机械Y坐标</param>
        /// <returns></returns>
        public (double X, double Y) PixelPosToMachinePos(
            double pixelRow,
            double pixelCol,
            HObject Image,
            double currentMachineX,
            double currentMachineY)
        {
            HTuple imageWidth, imageHeight;

            HOperatorSet.GetImageSize(Image, out  imageWidth, out  imageHeight);
            double imageCenterRow = imageHeight / 2.0;
            double imageCenterCol = imageWidth / 2.0;

            return PixelPosToMachinePos(
                pixelRow,
                pixelCol,
                imageCenterRow,
                imageCenterCol,
                currentMachineX,
                currentMachineY);
        }
    }
}
