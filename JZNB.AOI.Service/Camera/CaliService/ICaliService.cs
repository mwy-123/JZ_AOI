using HalconDotNet;
using JZNB.AOI.Model.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Camera.CaliService
{
    public interface ICaliService
    {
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
    }
}
