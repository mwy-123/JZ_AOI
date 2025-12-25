using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Model.VisionCalculate.CaliperResults;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.CaliperService
{
    public interface ICaliperService
    {
        /// <summary>
        /// 矩形卡尺获取交点
        /// </summary>
        /// <param name="Image">检测图片</param>
        /// <param name="shapeModeRoi">模板ROI</param>
        /// <param name="shapeModeHandle">模板句柄</param>
        /// <param name="caliperRoi">卡尺ROI</param>
        /// <param name="caliperCount">卡尺齿数</param>
        /// <returns></returns>
        (double x, double y) GetMarkeLocal(HObject Image, RoiItem shapeModeRoi, HTuple shapeModeHandle, List<RoiItem> caliperRoi, int caliperCount);

        /// <summary>
        /// 矩形卡尺获取交点
        /// </summary>
        /// <param name="Image">检测图片</param>
        /// <param name="caliperInfo">卡尺参数</param>
        /// <returns></returns>
        (double x, double y) GetMarkeLocal(HObject Image, CaliperInfo caliperInfo);


        /// <summary>
        /// 圆心卡尺获取圆心
        /// </summary>
        /// <param name="Image">图片</param>
        /// <param name="shapeModeRoi">模板ROI</param>
        /// <param name="shapeModeHandle">模板句柄</param>
        /// <param name="caliperRoi">卡尺ROI</param>
        /// <param name="caliperCount">卡尺齿数</param>
        /// <returns></returns>
        double GetCircleMarkeLocal(HObject Image, RoiItem shapeModeRoi, HTuple shapeModeHandle, List<RoiItem> caliperRoi, int caliperCount);
    }
}
