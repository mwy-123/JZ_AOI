using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Model.Camera;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.VisionService
{
    public class VisionProService
    {
        /// <summary>
        /// 生成图像文件名
        /// </summary>
        /// <param name="x">列索引</param>
        /// <param name="y">行索引</param>
        /// <returns>图像文件名</returns>
        public static string GenerateImageName(int x,int y)
        {
            return GoldenTemplate.GenerateImageName(x, y);
        }

        /// <summary>
        /// 创建拿到Crack算法句柄
        /// </summary>
        /// <returns></returns>
        public static IntPtr CreateVisionProTool()
        {
            IntPtr visionProTool = GoldenTemplate.GoldenTemplate_Create();
            return visionProTool;
        }

        /// <summary>
        /// 消除掉Crack算法句柄
        /// </summary>
        /// <param name="visionProTool">句柄指针</param>
        /// <returns></returns>
        public static int  DeleteVisionProTool(IntPtr visionProTool)
        {
            int ret = GoldenTemplate.GoldenTemplate_Delete(visionProTool);
            return ret;
        }


        /// <summary>
        /// 设置参考 Die 图像
        /// </summary>
        /// <param name="gt">黄金模板对象指针</param>
        /// <param name="roughDie">粗略的 Die 图像（通常是 Site 划分时拼接的完整 Die 图）</param>
        /// <returns>是否成功</returns>
        public static int GoldenTemplate_SetRoughDie(IntPtr gt, JZMat roughDie)
        { 
            return GoldenTemplate.GoldenTemplate_SetRoughDie(gt, roughDie);
        }


        /// <summary>
        /// 设置匹配阈值
        /// </summary>
        /// <param name="gt">黄金模板对象指针</param>
        /// <param name="thresh">匹配阈值（0~1），越高要求越严格</param>
        /// <returns></returns>
        public static int GoldenTemplate_SetGoldThresh(IntPtr gt, double thresh)
        {
            return GoldenTemplate.GoldenTemplate_SetGoldThresh(gt, thresh);
        }


        /// <summary>
        /// 设置对位区域
        /// </summary>
        /// <param name="gt">黄金模板对象指针</param>
        /// <param name="roughZone">对位区域的二值图（白色区域用于对位）</param>
        /// <returns></returns>
        public static int GoldenTemplate_SetPosZone(IntPtr gt, JZMat posZone)
        {
            return GoldenTemplate.GoldenTemplate_SetPosZone(gt, posZone);
        }


        /// <summary>
        /// 推送 Site 图像
        /// </summary>
        /// <param name="gt">黄金模板对象指针</param>
        /// <param name="offsetX">这张图在大图中的 X 偏移位置（像素）</param>
        /// <param name="offsetY">这张图在大图中的 Y 偏移位置（像素）</param>
        /// <param name="srcImg">要推送的图像（JZMat格式） </param>
        /// <param name="mode"> mode =1:     形状匹配法   mode = 2    形状匹配法;      mode = 3    优先使用形状匹配法，当分数较低时使用平移变化法</param>
        /// <returns></returns>
        public static int GoldenTemplate_PushRoughDie(IntPtr gt, int offsetX, int offsetY, JZMat srcImg, int mode)
        { 
            return GoldenTemplate.GoldenTemplate_PushRoughDie(gt, offsetX, offsetY, srcImg, mode);
        }


        /// <summary>
        /// 生成拼接大图
        /// </summary>
        /// <param name="gt">黄金模板对象指针（包含之前 Push 的所有图像）</param>
        /// <param name="width">期望输出大图的宽度（像素）</param>
        /// <param name="height">期望输出大图的高度（像素）</param>
        /// <param name="srcImg">拼接完成后的结果图像</param>
        /// <returns></returns>
        public static int GoldenTemplate_GenerateRoughDie(IntPtr gt, int width, int height, out JZMat srcImg)
        {
            return GoldenTemplate.GoldenTemplate_GenerateRoughDie(gt, width, height, out srcImg);
        }

        public static int InitializeVecForGoldenDie(IntPtr gt)
        {
            return GoldenTemplate.InitializeVecForGoldenDie(gt);
        }


        /// <summary>
        /// 初始化训练参数
        /// </summary>
        /// <param name="gt">黄金模板对象指针</param>
        /// <param name="dieNum">用于训练的 Die 数量 × Site 数量（总图像数）</param>
        /// <param name="padNm">填充像素数量，用于图像边缘处理</param>
        /// <param name="highGddRatio">高阈值比率（用于灰度处理）</param>
        /// <param name="lowGddRatio">低阈值比率（用于灰度处理）</param>
        /// <returns></returns>
        public static int InitilizeGoldenDieVecSomeDie(IntPtr gt, int dieNum, int padNm, double highGddRatio, double lowGddRatio)
        { 
            return GoldenTemplate.InitilizeGoldenDieVecSomeDie(gt, dieNum, padNm, highGddRatio, lowGddRatio);
        }


        /// <summary>
        /// 生成黄金模板
        /// </summary>
        /// <param name="gt">黄金模板对象指针（包含之前推送的所有训练图像）</param>
        /// <returns>生成的黄金模板图像</returns>
        public static FrameData GoldenTemplate_GenerateLargeGoldenDie(IntPtr gt)
        {
            JZMat mat = GoldenTemplate.GoldenTemplate_GenerateLargeGoldenDie(gt);
            FrameData frame = FrameData.FromJZMat(mat);
            return frame;
        }


        /// <summary>
        /// 推送训练 Die 图像
        /// </summary>
        /// <param name="gt">黄金模板对象指针</param>
        /// <param name="offsetX">这张 Site 图在 Die 中的 X 偏移位置</param>
        /// <param name="offsetY">这张 Site 图在 Die 中的 Y 偏移位置</param>
        /// <param name="imageName">图像名称（用于调试，可为空</param>
        /// <param name="srcImg">要推送的 Site 图像</param>
        /// <returns></returns>
        public static int GenerateVecForLargeGoldenDie(IntPtr gt, int offsetX, int offsetY, string imageName, JZMat srcImg)
        { 
            return GoldenTemplate.GenerateVecForLargeGoldenDie(gt, offsetX, offsetY, imageName, srcImg);
        }

        /// <summary>
        /// X 方向模糊
        /// </summary>
        /// <param name="srcImg">原始图像</param>
        /// <param name="kernelSize">模糊核大小（1~20），越大越模糊</param>
        /// <param name="img">处理后的图像</param>
        /// <returns></returns>
        public static int AxisXBlur(JZMat srcImg, int kernelSize, out JZMat img)
        {
            return GoldenTemplate.AxisXBlur(srcImg, kernelSize, out img);
        }

        /// <summary>
        /// Y 方向模糊
        /// </summary>
        /// <param name="srcImg">原始图像</param>
        /// <param name="kernelSize">模糊核大小（1~20），越大越模糊</param>
        /// <param name="img">处理后的图像</param>
        /// <returns></returns>
        public static int AxisYBlur(JZMat srcImg, int kernelSize, out JZMat img)
        {
            return GoldenTemplate.AxisYBlur(srcImg, kernelSize, out img);
        }
    }
}
