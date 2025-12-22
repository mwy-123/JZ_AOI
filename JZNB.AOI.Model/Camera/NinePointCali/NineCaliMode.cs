using HalconDotNet;
using System;
using System.Collections.Generic;
using static OpenCvSharp.LineIterator;

namespace JZNB.AOI.Model.Camera.NinePointCali
{
    /// <summary>
    /// 标定模式数据 - 用于N点像素尺寸标定
    /// </summary>
    public class NineCaliMode : IDisposable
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
        /// 九点标定中心点的图像 中心行坐标
        /// </summary>
        public double PatternCenterRow { get; set; }

        /// <summary>
        /// 九点标定中心点的图像 中心列坐标
        /// </summary>
        public double PatternCenterCol { get; set; }
        #endregion

        #region 标定点对数据
        /// <summary>
        /// 九点标定中心点X轴位置
        /// </summary>
        public double CenterPosX { get; set; }


        /// <summary>
        /// 九点标定中心点Y轴位置
        /// </summary>
        public double CenterPosY { get; set; }



        /// <summary>
        /// 标定点对 - 世界坐标X (机械坐标，单位：mm)
        /// </summary>
        public List<double> WorldXList { get; set; } = new List<double>();

        /// <summary>
        /// 标定点对 - 世界坐标Y (机械坐标，单位：mm)
        /// </summary>
        public List<double> WorldYList { get; set; } = new List<double>();

        /// <summary>
        /// 标定点对 - 像素坐标X (Col)
        /// </summary>
        public List<double> PixelXList { get; set; } = new List<double>();

        /// <summary>
        /// 标定点对 - 像素坐标Y (Row)
        /// </summary>
        public List<double> PixelYList { get; set; } = new List<double>();

        #endregion

        #region 标定结果

        /// <summary>
        /// 仿射变换矩阵 (像素->世界)
        /// </summary>
        public HTuple HomMat2D { get; set; }

        /// <summary>
        /// 逆仿射变换矩阵 (世界->像素)
        /// </summary>
        public HTuple HomMat2DInverse { get; set; }

        /// <summary>
        /// 标定是否完成
        /// </summary>
        public bool IsCalibrated { get; set; } = false;

        #endregion

        #region 方法

        /// <summary>
        /// 清除标定点对
        /// </summary>
        public void ClearPointPairs()
        {
            WorldXList.Clear();
            WorldYList.Clear();
            PixelXList.Clear();
            PixelYList.Clear();
        }

        /// <summary>
        /// 添加标定点对
        /// </summary>
        public void AddPointPair(int pointIndex,double worldX, double worldY, double pixelRow, double pixelCol)
        {
            if (pointIndex == 1)
            {
                WorldXList.Add(0);
                WorldYList.Add(0);

                CenterPosX = worldX;
                CenterPosY = worldY;

                PixelXList.Add(pixelRow - PatternCenterRow);
                PixelYList.Add(pixelCol - PatternCenterCol);
            }

            else
            {
                WorldXList.Add(worldX - CenterPosX);
                WorldYList.Add(worldY - CenterPosY);


                PixelXList.Add(pixelRow - PatternCenterRow);
                PixelYList.Add(pixelCol - PatternCenterCol);

            }
        }

        /// <summary>
        /// 获取标定点数量
        /// </summary>
        public int PointCount => WorldXList.Count;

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
                // 释放Halcon资源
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

        ~NineCaliMode()
        {
            Dispose(false);
        }

        #endregion
    }
}