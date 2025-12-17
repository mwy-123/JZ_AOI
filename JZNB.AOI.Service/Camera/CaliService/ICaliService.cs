using HalconDotNet;
using JZNB.AOI.Model.Camera.NinePointCali;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Camera.CaliService
{
    public interface ICaliService
    {
        #region 九点标定
        /// <summary>
        /// 创建形状模板
        /// </summary>
        /// <param name="image">训练图像</param>
        /// <param name="region">训练区域 (ROI)</param>
        /// <param name="caliMode">标定模式对象</param>
        /// <returns>是否成功</returns>
        bool CreateShapeModel(HObject image, HObject region, CaliMode caliMode);

        /// <summary>
        /// 执行模板匹配
        /// </summary>
        /// <param name="image">搜索图像</param>
        /// <param name="caliMode">标定模式对象</param>
        /// <param name="row">匹配到的行坐标</param>
        /// <param name="col">匹配到的列坐标</param>
        /// <param name="angle">匹配到的角度</param>
        /// <param name="score">匹配分数</param>
        /// <returns>是否匹配成功</returns>
        bool FindShapeModel(HObject image, CaliMode caliMode,
            out double row, out double col, out double angle, out double score);

        /// <summary>
        /// 计算像素尺寸
        /// </summary>
        /// <param name="caliMode">包含点对数据的标定模式对象</param>
        /// <returns>标定结果</returns>
        PixelSizeCaliResult CalculatePixelSize(CaliMode caliMode);

        /// <summary>
        /// 像素坐标转世界坐标
        /// </summary>
        Task<(double worldX, double worldY)> PixelToWorld(
            double pixelRow, double pixelCol, CaliMode caliMode);

        /// <summary>
        /// 世界坐标转像素坐标
        /// </summary>
        Task<(double pixelRow, double pixelCol)> WorldToPixel(
            double worldX, double worldY, CaliMode caliMode);
        #endregion


        #region 旋转中心标定

        /// <summary>
        /// 创建旋转中心标定模板
        /// </summary>
        /// <param name="image">图像</param>
        /// <param name="region">ROI区域</param>
        /// <param name="caliMode">标定模式数据</param>
        /// <returns>是否成功</returns>
        bool CreateRotationCenterPattern(HObject image, HObject region, RotationCenterCaliMode caliMode);

        /// <summary>
        /// 查找旋转中心标定模板
        /// </summary>
        /// <param name="image">图像</param>
        /// <param name="caliMode">标定模式数据</param>
        /// <param name="row">匹配到的行坐标</param>
        /// <param name="col">匹配到的列坐标</param>
        /// <param name="angle">匹配角度</param>
        /// <param name="score">匹配分数</param>
        /// <returns>是否找到</returns>
        bool FindRotationCenterPattern(HObject image, RotationCenterCaliMode caliMode,
            out double row, out double col, out double angle, out double score);

        /// <summary>
        /// 计算旋转中心
        /// </summary>
        /// <param name="caliMode">包含标定点数据的标定模式</param>
        /// <param name="imageWidth">图像宽度（用于计算相对于图像中心的偏移）</param>
        /// <param name="imageHeight">图像高度</param>
        /// <param name="pixelSizeX">像素尺寸X (mm/pixel)</param>
        /// <param name="pixelSizeY">像素尺寸Y (mm/pixel)</param>
        /// <returns>标定结果</returns>
        RotationCenterCaliResult CalculateRotationCenter(
            RotationCenterCaliMode caliMode,
            int imageWidth, int imageHeight,
            double pixelSizeX, double pixelSizeY);

        /// <summary>
        /// 验证旋转中心标定结果
        /// </summary>
        /// <param name="caliMode">标定模式数据</param>
        /// <param name="result">标定结果</param>
        /// <returns>验证结果（各点到拟合圆的距离误差）</returns>
        double[] ValidateRotationCenter(RotationCenterCaliMode caliMode, RotationCenterCaliResult result);

        /// <summary>
        /// 生成拟合圆轮廓（用于可视化显示）
        /// </summary>
        /// <param name="result">标定结果</param>
        /// <returns>圆轮廓HObject</returns>
        HObject GenerateFitCircleContour(RotationCenterCaliResult result);

        /// <summary>
        /// 生成标定点轮廓（用于可视化显示）
        /// </summary>
        /// <param name="caliMode">标定模式数据</param>
        /// <returns>点轮廓HObject</returns>
        HObject GenerateCalibrationPointsContour(RotationCenterCaliMode caliMode);

        #endregion
    }
}
