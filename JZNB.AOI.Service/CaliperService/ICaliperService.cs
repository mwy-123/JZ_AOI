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


        /// <summary>
        /// 对旋转矩形进行仿射变换，返回变换后的矩形参数
        /// </summary>
        /// <param name="homMat2D">仿射变换矩阵</param>
        /// <param name="rectRow">原始矩形中心Row</param>
        /// <param name="rectCol">原始矩形中心Col</param>
        /// <param name="rectPhi">原始矩形角度(弧度)</param>
        /// <param name="rectLength1">原始矩形主轴半长</param>
        /// <param name="rectLength2">原始矩形副轴半长</param>
        /// <param name="newRow">输出：新矩形中心Row</param>
        /// <param name="newCol">输出：新矩形中心Col</param>
        /// <param name="newPhi">输出：新矩形角度(弧度)</param>
        /// <param name="newLength1">输出：新矩形主轴半长</param>
        /// <param name="newLength2">输出：新矩形副轴半长</param>
        void TransformRectangle2(
           HTuple homMat2D,
           double rectRow, double rectCol, double rectPhi, double rectLength1, double rectLength2,
           out double newRow, out double newCol, out double newPhi, out double newLength1, out double newLength2);
    }
}
