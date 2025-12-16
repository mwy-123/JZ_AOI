using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using JZNB.AOI.Common;
using JZNB.AOI.Algo.Structs;

namespace JZNB.AOI.Algo
{
    public class MeasureAB1
    {
        //创建对象
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern IntPtr MeasureAB1_Create();

        //销毁对象
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_Delete(IntPtr pD);

        //设置每个die含有的site数量
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_SetSiteNum(IntPtr pD, int num);

        //设置位置参考die
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_SetPosDie(IntPtr pD, in JZMat posDie);

        //设置zone，所有zone都是检测区
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_AddZone(IntPtr pD, in JZMat posDie, string zoneName);

        //载入图档，实际过程按照相机扫描载入即可，参数分别为所属die的行列X，所属die的行列Y，所属site的编号，图片
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_LoadImg(IntPtr pD, SiteIndex sIdx, in JZMat img);

        //载入图档，实际过程按照相机扫描载入即可，参数分别为所属die的行列X，所属die的行列Y，所属site的编号，图片
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_LoadImgNoMat(IntPtr pD, EveryDieNoMat sIdx, in JZMat img);

        //检测site，参数分别为所属die的行列X，所属die的行列Y，所属site的编号，输出缺陷数量，输出缺陷指针（和Inspection一致）
        //此函数可以尝试多线程调用，但是实例只有一个线程
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_InspectImg(IntPtr pD, SiteIndex sIdx, out int defectNum, out IntPtr defects);

        //多张图片同步检测推栈
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_PushInspImgArr(IntPtr pD, int bufferIdx, SiteIndex sIdx);

        //多张图片同步检测
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_InspectImgArr(IntPtr pD, int bufferIdx, ref int imgNum, ref int[] defectNum, ref IntPtr defects);

        //清除缓存，根据实际情况来。建议检测完一行的die后将该行die的上一行销毁(使用什么函数自行选择）
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_ClearBuffer(IntPtr pD, SiteIndex sIdx);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_ClearBufferAllDie(IntPtr pD, int dieIdxX, int dieIdxY);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_ClearBufferAllRow(IntPtr pD, int dieIdxX);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_ClearBufferAllImg(IntPtr pD);

        //获取原始图片
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_GetRawImage(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        //获取原始及相邻图片
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_GetNeighborImage(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        //获取缺陷图片
        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_GetDefectImage(IntPtr pD, in int defectNum, in IntPtr defectInfors, in JZMat image, out JZMat defectImage);


        ////获取原始及相邻图片
        //[DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int DefectDetectSetParam0(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        ////获取原始及相邻图片
        //[DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int DefectDetectSetParam1(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        ////获取原始及相邻图片
        //[DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int DefectDetectSetParam2(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        ////获取原始及相邻图片
        //[DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int DefectDetectSetParam3(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        ////获取原始及相邻图片
        //[DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int DefectDetectSetParam4(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        ////获取原始及相邻图片
        //[DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int DefectDetectSetParam5(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);


        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int JZMat2Mat(JZMat jzmat, IntPtr mat);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int Mat2JZMat(IntPtr mat, out JZMat jzmat);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int DefectDetectSetParam0(IntPtr pD, out globlePara m_globle_para);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int DefectDetectSetParam1(IntPtr pD, out DieShiftPara detect_param);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int DefectDetectSetParam(IntPtr pD, string jsonFile);


        //[DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int MeasureAB1_parse_json_str(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_DefectDetectExecute_DieShift(IntPtr pD, EveryDieNoMat[] sIdx, JZMat[] img, int len, double[] ArrayXToCenter, double[] ArrayYToCenter, int LenOut);


        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_DefectDetectExecute_SOH(IntPtr pD, point3d[] ptsInput0, point3d[] ptsInput1, point3d[] ptsInput2, int len, out IntPtr ptsoutputSOH);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_GenarateDataMeasureSOH(IntPtr pD, out IntPtr ArrayS0, out IntPtr ArrayS1, out IntPtr ArrayS2, int len);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_DefectDetectExecute_TTV(IntPtr pD, point3d[] ptsInput0, point3d[] ptsInput1, int len, out IntPtr ptsoutputSOH);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_GenarateDataMeasureTTV(IntPtr pD, out IntPtr pts_ttv_up, out IntPtr pts_ttv_down, int len);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_DefectDetectExecute_Warpage(IntPtr pD, point3d[] pts, point3d[] ptsInput0, point3d[] ptsInput1, int len, out double ptsoutputWarpage);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_GenarateDataMeasureWarpage(IntPtr pD, out IntPtr pts, out IntPtr pts1up, out IntPtr pts2down, int len);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_DefectDetectExecute_Gap(IntPtr pD, EveryDieNoMat[] sIdx, JZMat[] img, int len, double[] gapHeightSiteRow0SiteCol0, int LenOut);

        ////获取原始及相邻图片
        //[DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        //public static extern int MeasureAB1_DefectDetectExecute_Crack(IntPtr pD, SiteIndex sIdx, out JZMat defectImage);

        [DllImport("MeasureAB1.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AddTest(int a, int b, ref int output);


        [DllImport("MeasureAB1.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AddTestArray(int[] array, int length, int[] output);


        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestMat(IntPtr pD, IntPtr imgIn, IntPtr imgOut);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestJZMat(IntPtr pD, IntPtr imgIn, IntPtr imgOut);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestMatArray(IntPtr pD, IntPtr imgIn, out IntPtr imgOut, int len);


        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestJZMatArray(IntPtr pD, JZMat[] imgIn, out IntPtr imgOut, int len);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestStructArray(IntPtr pD, EveryDieNoMat[] imgIn, out IntPtr imgOut, int len);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestPoint3dArray(IntPtr pD, point3d[] ptsIn, out IntPtr ptsOut, int len);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestCreateTemplate(IntPtr pD, EveryDieNoMat sIdx, JZMat img, JZRect rect, ModePara modelpara, JZMat JZtemplate_0_/*, out  IntPtr shape_model_0_*/);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestFindTemplate(IntPtr pD, EveryDieNoMat sIdx, JZMat img, in JZMat JZtemplate_0_,  /*IntPtr shape_model_0_,*/out double x, out double y);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestCreateTemplateNCCH(IntPtr pD, JZMat img, JZRect rect,
            string level, double AngleStart, double AngleExtent, string AngleStep, string Metric, string outputModelFileName);


        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestFindTemplateNCCH(IntPtr pD, JZMat img, string inputModelFileName,
                double AngleStart, double AngleExtent, double MinScore, double NumMatch, double MaxOverlap,
               string SubPixel, double NumLevels, ref double x, ref double y, ref double angle, ref double score);

        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestCreateTemplateShapeH(IntPtr pD, JZMat img, JZRect rect,
    string level, double AngleStart, double AngleExtent, string AngleStep, string Metric, string Optimization,
    double Contrast, double MinContrast, string outputModelFileName);


        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]
        public static extern int MeasureAB1_TestFindTemplateShapeH(IntPtr pD, JZMat img, string inputModelFileName,
                double AngleStart, double AngleExtent, double MinScore, double NumMatch, double MaxOverlap,
               string SubPixel, double NumLevels, double Greediness, ref double x, ref double y, ref double angle, ref double score);


        [DllImport("MeasureAB1.dll", CharSet = CharSet.Auto, CallingConvention = CallingConvention.Cdecl)]

        //MeasureAB1_DefectDetectExecute_DieShift(IntPtr pD, EveryDieNoMat[] sIdx, JZMat[] img, int len, double[] ArrayXToCenter, double[] ArrayYToCenter, int LenOut);

        public static extern int MeasureAB1_CalBigImgAndAllRowsCols(IntPtr pD, JZMat[] img, int len, double[] JiX, double[] JiY,

    double scale, double pixelsize, double overlap, IntPtr outBigImg, double[] AllRows, double[] AllCols);

    }
}
