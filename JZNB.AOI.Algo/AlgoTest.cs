using JZNB.AOI.Algo.Structs;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Size = OpenCvSharp.Size;

namespace JZNB.AOI.Algo
{
    public class AlgoTest
    {
        public void MeasureAB1DieShiftTest()
        {
            Debug.WriteLine("c#工程调用算法");

            IntPtr pD = MeasureAB1.MeasureAB1_Create();


            globlePara m_globle_para = new globlePara
            {
                switch_method = 1,
                print_flag = 0,
            };

            DieShiftPara m_AllDieShift_para = new DieShiftPara
            {
                print_flag = 0,
                ref_die_row_left = 26,
                ref_die_col_left = 4,
                ref_die_row_right = 26,
                ref_die_col_right = 52,
                TopLeftIndexSiteRow = 0,
                TopLeftIndexSiteCol = 0,
                BottomRightIndexSiteRow = 3,
                BottomRightIndexSiteCol = 3,


                XAxisDirectMechineImage = 1,  //x轴方向机械和图像一致
                YAxisDirectMechineImage = -1,//y轴方向机械和图像相反

                pixel_size = 0.0006,                       //像素当量mm/像素

                TopLeftMatchMethod = 0,                        //匹配定位算法分支流程选择
                TopLeftMatchMoveRow = 0,                    //匹配位置移动到目标位置的行像素数
                TopLeftMatchMoveCol = 0,                      //匹配位置移动到目标位置的列像素数
                TopLeftModelIndex = 0,
                TopLeftModelX = 0,                                 //模板匹配选取的矩形区域
                TopLeftModelY = 0,
                TopLeftModelWidth = 100,
                TopLeftModelHeight = 100,
                //string TopLeftModelPath;                               //模板文件路径和名称

                BottomRightMatchMethod = 0,               //匹配定位算法分支流程选择
                BottomRightMatchMoveRow = 0,            //匹配位置移动到目标位置的行像素数
                BottomRightMatchMoveCol = 0,              //匹配位置移动到目标位置的列像素数
                BottomRightModelIndex = 0,
                BottomRightModelX = 0,                          //模板匹配选取的矩形区域
                BottomRightModelY = 0,
                BottomRightModelWidth = 100,
                BottomRightModelHeight = 100,

            };

            MeasureAB1.DefectDetectSetParam0(pD, out m_globle_para);
            MeasureAB1.DefectDetectSetParam1(pD, out m_AllDieShift_para);


            Bitmap bitmap = new Bitmap("E:\\Backup\\项目\\ab1项目\\Algo\\img\\1.bmp");

            string imageDir = @"E:\Backup\项目\ab1项目\Algo\Image251212";


            //arrayAllDie = new List<EveryDieNoMat>();
            //arrayJZMat = new List<JZMat>();
            // 获取图像文件列表
            List<string> imageFiles = ImageProcessor.GetImageFiles(imageDir);

            if (imageFiles.Count == 0)
            {
                Debug.WriteLine($"在目录 {imageDir} 中未找到图像文件");
                return;
            }

            Debug.WriteLine($"找到 {imageFiles.Count} 个图像文件");

            // 按文件名排序
            //imageFiles.Sort();

            // 正则表达式模式
            Regex dieRowRegex = new Regex(@"dieRow_(\d+)_");
            Regex dieColRegex = new Regex(@"dieCol_(\d+)_");
            Regex siteRowRegex = new Regex(@"siteRow_(\d+)_");
            Regex siteColRegex = new Regex(@"siteCol_(\d+)_");
            Regex stageXRegex1 = new Regex(@"stageX-(-?\d*\.?\d+)_");  // stageX--格式
            Regex stageXRegex2 = new Regex(@"stageX-(-?\d*\.?\d+)_");  // stageX-格式
            Regex stageYRegex1 = new Regex(@"stageY-(-?\d*\.?\d+)");   // stageY--格式
            Regex stageYRegex2 = new Regex(@"stageY-(-?\d*\.?\d+)");   // stageY-格式


            if (ImageProcessor.ReadAllImage(imageDir, out List<EveryDieNoMat> allDie, out List<JZMat> allJZMat) == 0)
            {
                Debug.WriteLine($"成功处理 {allDie.Count} 个图像");

                // 可以在这里使用allDie列表进行后续处理
                for (int i = 0; i < allDie.Count; i = i + 1)
                {
                    EveryDieNoMat die = allDie[i];

                    Debug.WriteLine($"Index: {die.index}, " +
                    $"Row: {die.IndexRow}, Col: {die.IndexCol}, " +
                    $"SiteRow: {die.IndexSiteRow}, SiteCol: {die.IndexSiteCol}, " +
                    $"StageX: {die.IndexStageX}, StageY: {die.IndexStageY}");
                    //Mat mat = die.ImageDie;

                    EveryDieNoMat everydieNoMat;
                    everydieNoMat.print_flag = 0;
                    everydieNoMat.index = die.index;
                    everydieNoMat.IndexRow = die.IndexRow;
                    everydieNoMat.IndexCol = die.IndexCol;
                    everydieNoMat.IndexSiteRow = die.IndexSiteRow;
                    everydieNoMat.IndexSiteCol = die.IndexSiteCol;
                    everydieNoMat.IndexStageX = die.IndexStageX;
                    everydieNoMat.IndexStageY = die.IndexStageY;

                    //JZMat jzMat = (JZMat)Marshal.PtrToStructure(die.ImageDie, typeof(JZMat));
                    JZMat jzMat = allJZMat[i];

                    //MeasureAB1.MeasureAB1_LoadImgNoMat(pD, everydieNoMat, jzMat);
                }
            }
            Debug.WriteLine("所有图像数据加载完成");
            MeasureAB1.DefectDetectSetParam(pD, "3.json");

            Debug.WriteLine("c#解析完成");

            // List<EveryDieNoMat> allDie, out List<JZMat> allJZMat;
            // List<JZMat> m_LoadedImage = new JZMat[allDie.Count];
            //List<EveryDieNoMat> m_LoadedAllDie = new EveryDieNoMat[allDie.Count];

            EveryDieNoMat[] allDie2 = new EveryDieNoMat[allDie.Count];
            JZMat[] allJZMat2 = new JZMat[allJZMat.Count];
            for (int i = 0; i < allDie.Count; i++)
            {
                allDie2[i] = allDie[i];
                allJZMat2[i] = allJZMat[i];
            }
            List<Mat> list3 = new List<Mat>();
            Mat[] array3 = new Mat[allDie.Count];
            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                string filePath = imageFiles[index];

                // 读取图像
                Mat image = Cv2.ImRead(filePath, ImreadModes.Grayscale);
                JZMat jzmat;
                MeasureAB1.Mat2JZMat(image.CvPtr, out jzmat);
                //    allDie2[i] = allDie[i];
                allJZMat2[index] = jzmat;

                Cv2.ImWrite("d:\\new1\\" + index.ToString() + ".bmp", image);

                Mat image2 = new Mat();
                MeasureAB1.JZMat2Mat(jzmat, image2.CvPtr);
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", image2);
                list3.Add(image2.Clone());
                array3[index] = image2.Clone();
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", array3[index]);
            }
            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                Mat testmat = list3[index];//.
                //int kkk = testmat.Ptr<OpenCvSharp.Vec3b>(433, 391)[0];
                byte ttt = testmat.Get<byte>(433, 391);
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", array3[index]);
            }
            int LenOut = 113;
            double[] ArrayXToCenter = new double[LenOut];
            double[] ArrayYToCenter = new double[LenOut];
            JZMat[] allJZMat3 = new JZMat[allJZMat.Count];
            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                //Mat testmat = array3[index];//.
                MeasureAB1.Mat2JZMat(array3[index].CvPtr, out allJZMat3[index]);
            }
            int return_value = MeasureAB1.MeasureAB1_DefectDetectExecute_DieShift(pD, allDie2, allJZMat3, allDie.Count, ArrayXToCenter, ArrayYToCenter, LenOut);

            Debug.WriteLine("输出结果");
            for (int i = 0; i < 113; i++)
            {

                Debug.WriteLine($"ArrayXToCenter[i] =: {ArrayXToCenter[i]}");
                Debug.WriteLine($"ArrayYToCenter[i] =: {ArrayYToCenter[i]}");
                Debug.WriteLine("c#解析完成");
            }

            Debug.WriteLine("c#DieShift量测完成");



            MeasureAB1.MeasureAB1_Delete(pD);
        }

        public void MeasureAB1SOHTest()
        {
            Debug.WriteLine("c#工程调用SOH算法");

            IntPtr pD = MeasureAB1.MeasureAB1_Create();

            EveryDieNoMat[] structIn2 = new EveryDieNoMat[3];
            //EveryDieNoMat[] structOut2 = new EveryDieNoMat[3];
            //IntPtr structOut2;
            for (int i = 0; i < 3; i++)
            {
                structIn2[i].print_flag = 0;
                structIn2[i].index = i + 100;
                structIn2[i].IndexCol = i + 100;
                structIn2[i].IndexRow = i + 100;
                structIn2[i].IndexSiteCol = i + 100;
                structIn2[i].IndexSiteRow = i + 100;
                structIn2[i].IndexStageX = i + 100;
                structIn2[i].IndexStageY = i + 100;

            }
            //for (int i = 0; i < 3; i++)
            //{
            //    structOut2[i] = new EveryDieNoMat();
            //}

            // 分配非托管内存
            int structSize = Marshal.SizeOf(typeof(EveryDieNoMat));
            IntPtr structOut2 = Marshal.AllocHGlobal(structSize * 3);


            MeasureAB1.MeasureAB1_TestStructArray(pD, structIn2, out structOut2, 3);

            try
            {
                // 将非托管内存转换为结构体数组
                EveryDieNoMat[] structOut2Array = new EveryDieNoMat[3];
                for (int i = 0; i < 3; i++)
                {
                    IntPtr itemPtr = new IntPtr(structOut2.ToInt64() + structSize * i);
                    structOut2Array[i] = Marshal.PtrToStructure<EveryDieNoMat>(itemPtr);
                }

                // 输出结果
                for (int i = 0; i < 3; i++)
                {
                    Debug.WriteLine($"input[{i}]: index={structIn2[i].index}");
                }
                for (int i = 0; i < 3; i++)
                {
                    //Debug.WriteLine($"Output[{i}]: index={structOut2[i].index}");
                }
            }
            finally
            {
                Marshal.FreeHGlobal(structOut2); // 释放内存
            }




            point3d[] ptsIn = new point3d[3];
            //point3d[] ptsOut = new point3d[3];
            //IntPtr ptsOut;
            for (int i = 0; i < 3; i++)
            {
                ptsIn[i].x = i + 100;
                ptsIn[i].y = i + 100;
                ptsIn[i].z = i + 100;
            }
            //for (int i = 0; i < 3; i++)
            //{
            //    ptsOut[i] = new point3d();
            //}

            // 分配非托管内存
            int structSize2 = Marshal.SizeOf(typeof(point3d));
            IntPtr ptsOut = Marshal.AllocHGlobal(structSize2 * 3);


            MeasureAB1.MeasureAB1_TestPoint3dArray(pD, ptsIn, out ptsOut, 3);

            try
            {
                // 将非托管内存转换为结构体数组
                point3d[] ptsOutArray = new point3d[3];
                for (int i = 0; i < 3; i++)
                {
                    IntPtr itemPtr = new IntPtr(ptsOut.ToInt64() + structSize2 * i);
                    ptsOutArray[i] = Marshal.PtrToStructure<point3d>(itemPtr);
                }

                // 输出结果
                for (int i = 0; i < 3; i++)
                {
                    Debug.WriteLine($"input[{i}]: index={ptsIn[i].x}");
                }
                for (int i = 0; i < 3; i++)
                {
                    //Debug.WriteLine($"Output[{i}]: index={ptsOut[i].x}");
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptsOut); // 释放内存
            }












            //MeasureAB1.MeasureAB1_TestJZMatArray( pD, imgIn2,  out imgOut2,  len);



            Debug.WriteLine("所有图像数据加载完成");
            MeasureAB1.DefectDetectSetParam(pD, "3.json");

            Debug.WriteLine("c#解析完成");

            //// List<EveryDieNoMat> allDie, out List<JZMat> allJZMat;
            //// List<JZMat> m_LoadedImage = new JZMat[allDie.Count];
            ////List<EveryDieNoMat> m_LoadedAllDie = new EveryDieNoMat[allDie.Count];

            //EveryDieNoMat[] allDie2 = new EveryDieNoMat[allDie.Count];
            //JZMat[] allJZMat2 = new JZMat[allJZMat.Count];

            //double[] ArrayXToCenter = new double[113];
            //double[] ArrayYToCenter = new double[113];
            //int LenOut = 113;
            //for (int i = 0; i < allDie.Count; i++)
            //{
            //    allDie2[i] = allDie[i];
            //    allJZMat2[i] = allJZMat[i];
            //}
            //生成soh模拟数据
            int len = 10;
            point3d[] pts_soh0 = new point3d[len * len];
            point3d[] pts_soh1 = new point3d[len * len];
            point3d[] pts_soh2 = new point3d[len * len];
            point3d[] pts_outputsoh = new point3d[len * len];

            int structSize3 = Marshal.SizeOf(typeof(point3d));
            IntPtr pts_soh0ptr = Marshal.AllocHGlobal(structSize3 * len * len);
            IntPtr pts_soh1ptr = Marshal.AllocHGlobal(structSize3 * len * len);
            IntPtr pts_soh2ptr = Marshal.AllocHGlobal(structSize3 * len * len);
            MeasureAB1.MeasureAB1_GenarateDataMeasureSOH(pD, out pts_soh0ptr, out pts_soh1ptr, out pts_soh2ptr, len);

            for (int i = 0; i < len * len; i++)
            {
                IntPtr itemPtr0 = new IntPtr(pts_soh0ptr.ToInt64() + structSize2 * i);
                pts_soh0[i] = Marshal.PtrToStructure<point3d>(itemPtr0);

                IntPtr itemPtr1 = new IntPtr(pts_soh1ptr.ToInt64() + structSize2 * i);
                pts_soh1[i] = Marshal.PtrToStructure<point3d>(itemPtr1);

                IntPtr itemPtr2 = new IntPtr(pts_soh2ptr.ToInt64() + structSize2 * i);
                pts_soh2[i] = Marshal.PtrToStructure<point3d>(itemPtr2);

                Debug.WriteLine($"pts_soh0[i].x =: {pts_soh0[i].x}");
                Debug.WriteLine($"pts_soh0[i].y =: {pts_soh0[i].y}");
                Debug.WriteLine($"pts_soh0[i].z =: {pts_soh0[i].z}");

                Debug.WriteLine($"pts_soh1[i].x =: {pts_soh1[i].x}");
                Debug.WriteLine($"pts_soh1[i].y =: {pts_soh1[i].y}");
                Debug.WriteLine($"pts_soh1[i].z =: {pts_soh1[i].z}");

                Debug.WriteLine($"pts_soh2[i].x =: {pts_soh2[i].x}");
                Debug.WriteLine($"pts_soh2[i].y =: {pts_soh2[i].y}");
                Debug.WriteLine($"pts_soh2[i].z =: {pts_soh2[i].z}");
            }
            //OutputSOHResult outputSOH;
            len = 100;
            IntPtr pts_outputsohptr = Marshal.AllocHGlobal(structSize3 * len);
            int return_value = MeasureAB1.MeasureAB1_DefectDetectExecute_SOH(pD, pts_soh0, pts_soh1, pts_soh2, len, out pts_outputsohptr);

            Debug.WriteLine("输出结果");
            for (int i = 0; i < len; i++)
            {
                IntPtr itemPtr3 = new IntPtr(pts_outputsohptr.ToInt64() + structSize2 * i);
                pts_outputsoh[i] = Marshal.PtrToStructure<point3d>(itemPtr3);
                Debug.WriteLine($" i =: {i}");
                Debug.WriteLine($"pts_outputsoh[i].z =: {pts_outputsoh[i].z}");
            }

            Debug.WriteLine("c#端soh量测完成");



            MeasureAB1.MeasureAB1_Delete(pD);
        }

        public void MeasureAB1TTVTest()
        {
            Debug.WriteLine("c#工程调用TTV算法");

            IntPtr pD = MeasureAB1.MeasureAB1_Create();

            EveryDieNoMat[] structIn2 = new EveryDieNoMat[3];
            //EveryDieNoMat[] structOut2 = new EveryDieNoMat[3];
            //IntPtr structOut2;
            for (int i = 0; i < 3; i++)
            {
                structIn2[i].print_flag = 0;
                structIn2[i].index = i + 100;
                structIn2[i].IndexCol = i + 100;
                structIn2[i].IndexRow = i + 100;
                structIn2[i].IndexSiteCol = i + 100;
                structIn2[i].IndexSiteRow = i + 100;
                structIn2[i].IndexStageX = i + 100;
                structIn2[i].IndexStageY = i + 100;

            }
            //for (int i = 0; i < 3; i++)
            //{
            //    structOut2[i] = new EveryDieNoMat();
            //}

            // 分配非托管内存
            int structSize = Marshal.SizeOf(typeof(EveryDieNoMat));
            IntPtr structOut2 = Marshal.AllocHGlobal(structSize * 3);


            MeasureAB1.MeasureAB1_TestStructArray(pD, structIn2, out structOut2, 3);

            try
            {
                // 将非托管内存转换为结构体数组
                EveryDieNoMat[] structOut2Array = new EveryDieNoMat[3];
                for (int i = 0; i < 3; i++)
                {
                    IntPtr itemPtr = new IntPtr(structOut2.ToInt64() + structSize * i);
                    structOut2Array[i] = Marshal.PtrToStructure<EveryDieNoMat>(itemPtr);
                }

                // 输出结果
                for (int i = 0; i < 3; i++)
                {
                    Debug.WriteLine($"input[{i}]: index={structIn2[i].index}");
                }
                for (int i = 0; i < 3; i++)
                {
                    //Debug.WriteLine($"Output[{i}]: index={structOut2[i].index}");
                }
            }
            finally
            {
                Marshal.FreeHGlobal(structOut2); // 释放内存
            }




            point3d[] ptsIn = new point3d[3];
            //point3d[] ptsOut = new point3d[3];
            //IntPtr ptsOut;
            for (int i = 0; i < 3; i++)
            {
                ptsIn[i].x = i + 100;
                ptsIn[i].y = i + 100;
                ptsIn[i].z = i + 100;
            }
            //for (int i = 0; i < 3; i++)
            //{
            //    ptsOut[i] = new point3d();
            //}

            // 分配非托管内存
            int structSize2 = Marshal.SizeOf(typeof(point3d));
            IntPtr ptsOut = Marshal.AllocHGlobal(structSize2 * 3);


            MeasureAB1.MeasureAB1_TestPoint3dArray(pD, ptsIn, out ptsOut, 3);

            try
            {
                // 将非托管内存转换为结构体数组
                point3d[] ptsOutArray = new point3d[3];
                for (int i = 0; i < 3; i++)
                {
                    IntPtr itemPtr = new IntPtr(ptsOut.ToInt64() + structSize2 * i);
                    ptsOutArray[i] = Marshal.PtrToStructure<point3d>(itemPtr);
                }

                // 输出结果
                for (int i = 0; i < 3; i++)
                {
                    Debug.WriteLine($"input[{i}]: index={ptsIn[i].x}");
                }
                for (int i = 0; i < 3; i++)
                {
                    //Debug.WriteLine($"Output[{i}]: index={ptsOut[i].x}");
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptsOut); // 释放内存
            }












            //MeasureAB1.MeasureAB1_TestJZMatArray( pD, imgIn2,  out imgOut2,  len);



            Debug.WriteLine("所有图像数据加载完成");
            MeasureAB1.DefectDetectSetParam(pD, "3.json");

            Debug.WriteLine("c#解析完成");

            //// List<EveryDieNoMat> allDie, out List<JZMat> allJZMat;
            //// List<JZMat> m_LoadedImage = new JZMat[allDie.Count];
            ////List<EveryDieNoMat> m_LoadedAllDie = new EveryDieNoMat[allDie.Count];

            //EveryDieNoMat[] allDie2 = new EveryDieNoMat[allDie.Count];
            //JZMat[] allJZMat2 = new JZMat[allJZMat.Count];

            //double[] ArrayXToCenter = new double[113];
            //double[] ArrayYToCenter = new double[113];
            //int LenOut = 113;
            //for (int i = 0; i < allDie.Count; i++)
            //{
            //    allDie2[i] = allDie[i];
            //    allJZMat2[i] = allJZMat[i];
            //}
            //生成soh模拟数据
            int len = 100;
            point3d[] pts_ttv_up = new point3d[3600];
            point3d[] pts_ttv_down = new point3d[3600];
            point3d[] pts_ttv_output = new point3d[3600];

            int structSize3 = Marshal.SizeOf(typeof(point3d));
            IntPtr pts_ttv_up_ptr = Marshal.AllocHGlobal(structSize3 * 3600);
            IntPtr pts_ttv_down_ptr = Marshal.AllocHGlobal(structSize3 * 3600);
            MeasureAB1.MeasureAB1_GenarateDataMeasureTTV(pD, out pts_ttv_up_ptr, out pts_ttv_down_ptr, len);

            for (int i = 0; i < 3600; i++)
            {
                IntPtr itemPtr0 = new IntPtr(pts_ttv_up_ptr.ToInt64() + structSize2 * i);
                pts_ttv_up[i] = Marshal.PtrToStructure<point3d>(itemPtr0);

                IntPtr itemPtr1 = new IntPtr(pts_ttv_down_ptr.ToInt64() + structSize2 * i);
                pts_ttv_down[i] = Marshal.PtrToStructure<point3d>(itemPtr1);

                Debug.WriteLine($"i =: {i}");
                Debug.WriteLine($"pts_ttv_up[i].x =: {pts_ttv_up[i].x}");
                Debug.WriteLine($"pts_ttv_up[i].y =: {pts_ttv_up[i].y}");
                Debug.WriteLine($"pts_ttv_up[i].z =: {pts_ttv_up[i].z}");

                Debug.WriteLine($"pts_ttv_down[i].x =: {pts_ttv_down[i].x}");
                Debug.WriteLine($"pts_ttv_down[i].y =: {pts_ttv_down[i].y}");
                Debug.WriteLine($"pts_ttv_down[i].z =: {pts_ttv_down[i].z}");
            }

            //OutputSOHResult outputSOH;
            IntPtr pts_ttv_output_ptr = Marshal.AllocHGlobal(structSize3 * 3600);
            int return_value = MeasureAB1.MeasureAB1_DefectDetectExecute_TTV(pD, pts_ttv_up, pts_ttv_down, 3600, out pts_ttv_output_ptr);

            Debug.WriteLine("输出结果");
            for (int i = 0; i < 3600; i++)
            {
                IntPtr itemPtr3 = new IntPtr(pts_ttv_output_ptr.ToInt64() + structSize3 * i);
                pts_ttv_output[i] = Marshal.PtrToStructure<point3d>(itemPtr3);
                Debug.WriteLine($" i =: {i}");
                Debug.WriteLine($"pts_ttv_output[i].z =: {pts_ttv_output[i].z}");
            }

            Debug.WriteLine("c#端ttv量测完成");



            MeasureAB1.MeasureAB1_Delete(pD);
        }

        public void MeasureAB1WarpageTest()
        {
            Debug.WriteLine("c#工程调用Warpage算法");

            IntPtr pD = MeasureAB1.MeasureAB1_Create();

            EveryDieNoMat[] structIn2 = new EveryDieNoMat[3];
            //EveryDieNoMat[] structOut2 = new EveryDieNoMat[3];
            //IntPtr structOut2;
            for (int i = 0; i < 3; i++)
            {
                structIn2[i].print_flag = 0;
                structIn2[i].index = i + 100;
                structIn2[i].IndexCol = i + 100;
                structIn2[i].IndexRow = i + 100;
                structIn2[i].IndexSiteCol = i + 100;
                structIn2[i].IndexSiteRow = i + 100;
                structIn2[i].IndexStageX = i + 100;
                structIn2[i].IndexStageY = i + 100;

            }
            //for (int i = 0; i < 3; i++)
            //{
            //    structOut2[i] = new EveryDieNoMat();
            //}

            // 分配非托管内存
            int structSize = Marshal.SizeOf(typeof(EveryDieNoMat));
            IntPtr structOut2 = Marshal.AllocHGlobal(structSize * 3);


            MeasureAB1.MeasureAB1_TestStructArray(pD, structIn2, out structOut2, 3);

            try
            {
                // 将非托管内存转换为结构体数组
                EveryDieNoMat[] structOut2Array = new EveryDieNoMat[3];
                for (int i = 0; i < 3; i++)
                {
                    IntPtr itemPtr = new IntPtr(structOut2.ToInt64() + structSize * i);
                    structOut2Array[i] = Marshal.PtrToStructure<EveryDieNoMat>(itemPtr);
                }

                // 输出结果
                for (int i = 0; i < 3; i++)
                {
                    Debug.WriteLine($"input[{i}]: index={structIn2[i].index}");
                }
                for (int i = 0; i < 3; i++)
                {
                    //Debug.WriteLine($"Output[{i}]: index={structOut2[i].index}");
                }
            }
            finally
            {
                Marshal.FreeHGlobal(structOut2); // 释放内存
            }




            point3d[] ptsIn = new point3d[3];
            //point3d[] ptsOut = new point3d[3];
            //IntPtr ptsOut;
            for (int i = 0; i < 3; i++)
            {
                ptsIn[i].x = i + 100;
                ptsIn[i].y = i + 100;
                ptsIn[i].z = i + 100;
            }
            //for (int i = 0; i < 3; i++)
            //{
            //    ptsOut[i] = new point3d();
            //}

            // 分配非托管内存
            int structSize2 = Marshal.SizeOf(typeof(point3d));
            IntPtr ptsOut = Marshal.AllocHGlobal(structSize2 * 3);


            MeasureAB1.MeasureAB1_TestPoint3dArray(pD, ptsIn, out ptsOut, 3);

            try
            {
                // 将非托管内存转换为结构体数组
                point3d[] ptsOutArray = new point3d[3];
                for (int i = 0; i < 3; i++)
                {
                    IntPtr itemPtr = new IntPtr(ptsOut.ToInt64() + structSize2 * i);
                    ptsOutArray[i] = Marshal.PtrToStructure<point3d>(itemPtr);
                }

                // 输出结果
                for (int i = 0; i < 3; i++)
                {
                    Debug.WriteLine($"input[{i}]: index={ptsIn[i].x}");
                }
                for (int i = 0; i < 3; i++)
                {
                    //Debug.WriteLine($"Output[{i}]: index={ptsOut[i].x}");
                }
            }
            finally
            {
                Marshal.FreeHGlobal(ptsOut); // 释放内存
            }












            //MeasureAB1.MeasureAB1_TestJZMatArray( pD, imgIn2,  out imgOut2,  len);



            Debug.WriteLine("所有图像数据加载完成");
            MeasureAB1.DefectDetectSetParam(pD, "3.json");

            Debug.WriteLine("c#解析完成");

            //// List<EveryDieNoMat> allDie, out List<JZMat> allJZMat;
            //// List<JZMat> m_LoadedImage = new JZMat[allDie.Count];
            ////List<EveryDieNoMat> m_LoadedAllDie = new EveryDieNoMat[allDie.Count];

            //EveryDieNoMat[] allDie2 = new EveryDieNoMat[allDie.Count];
            //JZMat[] allJZMat2 = new JZMat[allJZMat.Count];

            //double[] ArrayXToCenter = new double[113];
            //double[] ArrayYToCenter = new double[113];
            //int LenOut = 113;
            //for (int i = 0; i < allDie.Count; i++)
            //{
            //    allDie2[i] = allDie[i];
            //    allJZMat2[i] = allJZMat[i];
            //}
            //生成soh模拟数据
            int len = 10;
            point3d[] pts_soh0 = new point3d[len * len];
            point3d[] pts_soh1 = new point3d[len * len];
            point3d[] pts_soh2 = new point3d[len * len];
            point3d[] pts_outputsoh = new point3d[len * len];

            int structSize3 = Marshal.SizeOf(typeof(point3d));
            IntPtr pts_soh0ptr = Marshal.AllocHGlobal(structSize3 * len * len);
            IntPtr pts_soh1ptr = Marshal.AllocHGlobal(structSize3 * len * len);
            IntPtr pts_soh2ptr = Marshal.AllocHGlobal(structSize3 * len * len);
            MeasureAB1.MeasureAB1_GenarateDataMeasureWarpage(pD, out pts_soh0ptr, out pts_soh1ptr, out pts_soh2ptr, len);

            for (int i = 0; i < len * len; i++)
            {
                IntPtr itemPtr0 = new IntPtr(pts_soh0ptr.ToInt64() + structSize2 * i);
                pts_soh0[i] = Marshal.PtrToStructure<point3d>(itemPtr0);

                IntPtr itemPtr1 = new IntPtr(pts_soh1ptr.ToInt64() + structSize2 * i);
                pts_soh1[i] = Marshal.PtrToStructure<point3d>(itemPtr1);

                IntPtr itemPtr2 = new IntPtr(pts_soh2ptr.ToInt64() + structSize2 * i);
                pts_soh2[i] = Marshal.PtrToStructure<point3d>(itemPtr2);

                Debug.WriteLine($"pts_soh0[i].x =: {pts_soh0[i].x}");
                Debug.WriteLine($"pts_soh0[i].y =: {pts_soh0[i].y}");
                Debug.WriteLine($"pts_soh0[i].z =: {pts_soh0[i].z}");

                Debug.WriteLine($"pts_soh1[i].x =: {pts_soh1[i].x}");
                Debug.WriteLine($"pts_soh1[i].y =: {pts_soh1[i].y}");
                Debug.WriteLine($"pts_soh1[i].z =: {pts_soh1[i].z}");

                Debug.WriteLine($"pts_soh2[i].x =: {pts_soh2[i].x}");
                Debug.WriteLine($"pts_soh2[i].y =: {pts_soh2[i].y}");
                Debug.WriteLine($"pts_soh2[i].z =: {pts_soh2[i].z}");
            }
            //OutputSOHResult outputSOH;
            len = 100;
            //IntPtr pts_outputsohptr = Marshal.AllocHGlobal(structSize3 * len);
            double pts_outputwarpage = 0;
            int return_value = MeasureAB1.MeasureAB1_DefectDetectExecute_Warpage(pD, pts_soh0, pts_soh1, pts_soh2, len, out pts_outputwarpage);

            Debug.WriteLine("输出结果");
            Debug.WriteLine($" pts_outputwarpage =: {pts_outputwarpage}");
            //for (int i = 0; i < len; i++)
            //{
            //    IntPtr itemPtr3 = new IntPtr(pts_outputsohptr.ToInt64() + structSize2 * i);
            //    pts_outputsoh[i] = Marshal.PtrToStructure<point3d>(itemPtr3);
            //    Debug.WriteLine($" i =: {i }");
            //    Debug.WriteLine($"pts_outputsoh[i].z =: {pts_outputsoh[i].z }");
            //}

            Debug.WriteLine("c#端warpage量测完成");



            MeasureAB1.MeasureAB1_Delete(pD);
        }

        public void MeasureAB1GapTest()
        {
            Debug.WriteLine("c#工程调用Gap量测算法");

            IntPtr pD = MeasureAB1.MeasureAB1_Create();


            globlePara m_globle_para = new globlePara
            {
                switch_method = 1,
                print_flag = 0,
            };

            DieShiftPara m_AllDieShift_para = new DieShiftPara
            {
                print_flag = 0,
                ref_die_row_left = 26,
                ref_die_col_left = 4,
                ref_die_row_right = 26,
                ref_die_col_right = 52,
                TopLeftIndexSiteRow = 0,
                TopLeftIndexSiteCol = 0,
                BottomRightIndexSiteRow = 3,
                BottomRightIndexSiteCol = 3,


                XAxisDirectMechineImage = 1,  //x轴方向机械和图像一致
                YAxisDirectMechineImage = -1,//y轴方向机械和图像相反

                pixel_size = 0.0006,                       //像素当量mm/像素

                TopLeftMatchMethod = 0,                        //匹配定位算法分支流程选择
                TopLeftMatchMoveRow = 0,                    //匹配位置移动到目标位置的行像素数
                TopLeftMatchMoveCol = 0,                      //匹配位置移动到目标位置的列像素数
                TopLeftModelIndex = 0,
                TopLeftModelX = 0,                                 //模板匹配选取的矩形区域
                TopLeftModelY = 0,
                TopLeftModelWidth = 100,
                TopLeftModelHeight = 100,
                //string TopLeftModelPath;                               //模板文件路径和名称

                BottomRightMatchMethod = 0,               //匹配定位算法分支流程选择
                BottomRightMatchMoveRow = 0,            //匹配位置移动到目标位置的行像素数
                BottomRightMatchMoveCol = 0,              //匹配位置移动到目标位置的列像素数
                BottomRightModelIndex = 0,
                BottomRightModelX = 0,                          //模板匹配选取的矩形区域
                BottomRightModelY = 0,
                BottomRightModelWidth = 100,
                BottomRightModelHeight = 100,

            };

            MeasureAB1.DefectDetectSetParam0(pD, out m_globle_para);
            MeasureAB1.DefectDetectSetParam1(pD, out m_AllDieShift_para);


            Bitmap bitmap = new Bitmap("E:\\Backup\\项目\\ab1项目\\Algo\\img\\1.bmp");

            string imageDir = @"E:\Backup\项目\ab1项目\Algo\Image251212\";


            //arrayAllDie = new List<EveryDieNoMat>();
            //arrayJZMat = new List<JZMat>();
            // 获取图像文件列表
            List<string> imageFiles = ImageProcessor.GetImageFiles(imageDir);

            if (imageFiles.Count == 0)
            {
                Debug.WriteLine($"在目录 {imageDir} 中未找到图像文件");
                return;
            }

            Debug.WriteLine($"找到 {imageFiles.Count} 个图像文件");

            // 按文件名排序
            //imageFiles.Sort();

            // 正则表达式模式
            Regex dieRowRegex = new Regex(@"dieRow_(\d+)_");
            Regex dieColRegex = new Regex(@"dieCol_(\d+)_");
            Regex siteRowRegex = new Regex(@"siteRow_(\d+)_");
            Regex siteColRegex = new Regex(@"siteCol_(\d+)_");
            Regex stageXRegex1 = new Regex(@"stageX-(-?\d*\.?\d+)_");  // stageX--格式
            Regex stageXRegex2 = new Regex(@"stageX-(-?\d*\.?\d+)_");  // stageX-格式
            Regex stageYRegex1 = new Regex(@"stageY-(-?\d*\.?\d+)");   // stageY--格式
            Regex stageYRegex2 = new Regex(@"stageY-(-?\d*\.?\d+)");   // stageY-格式


            if (ImageProcessor.ReadAllImage(imageDir, out List<EveryDieNoMat> allDie, out List<JZMat> allJZMat) == 0)
            {
                Debug.WriteLine($"成功处理 {allDie.Count} 个图像");

                // 可以在这里使用allDie列表进行后续处理
                for (int i = 0; i < allDie.Count; i = i + 1)
                {
                    EveryDieNoMat die = allDie[i];

                    Debug.WriteLine($"Index: {die.index}, " +
                    $"Row: {die.IndexRow}, Col: {die.IndexCol}, " +
                    $"SiteRow: {die.IndexSiteRow}, SiteCol: {die.IndexSiteCol}, " +
                    $"StageX: {die.IndexStageX}, StageY: {die.IndexStageY}");
                    //Mat mat = die.ImageDie;

                    EveryDieNoMat everydieNoMat;
                    everydieNoMat.print_flag = 0;
                    everydieNoMat.index = die.index;
                    everydieNoMat.IndexRow = die.IndexRow;
                    everydieNoMat.IndexCol = die.IndexCol;
                    everydieNoMat.IndexSiteRow = die.IndexSiteRow;
                    everydieNoMat.IndexSiteCol = die.IndexSiteCol;
                    everydieNoMat.IndexStageX = die.IndexStageX;
                    everydieNoMat.IndexStageY = die.IndexStageY;

                    //JZMat jzMat = (JZMat)Marshal.PtrToStructure(die.ImageDie, typeof(JZMat));
                    JZMat jzMat = allJZMat[i];

                    //MeasureAB1.MeasureAB1_LoadImgNoMat(pD, everydieNoMat, jzMat);
                }
            }
            Debug.WriteLine("所有图像数据加载完成");
            MeasureAB1.DefectDetectSetParam(pD, "3.json");

            Debug.WriteLine("c#解析完成");

            // List<EveryDieNoMat> allDie, out List<JZMat> allJZMat;
            // List<JZMat> m_LoadedImage = new JZMat[allDie.Count];
            //List<EveryDieNoMat> m_LoadedAllDie = new EveryDieNoMat[allDie.Count];

            EveryDieNoMat[] allDie2 = new EveryDieNoMat[allDie.Count];
            JZMat[] allJZMat2 = new JZMat[allJZMat.Count];
            for (int i = 0; i < allDie.Count; i++)
            {
                allDie2[i] = allDie[i];
                allJZMat2[i] = allJZMat[i];
            }
            List<Mat> list3 = new List<Mat>();
            Mat[] array3 = new Mat[allDie.Count];
            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                string filePath = imageFiles[index];

                // 读取图像
                Mat image = Cv2.ImRead(filePath, ImreadModes.Grayscale);
                JZMat jzmat;
                MeasureAB1.Mat2JZMat(image.CvPtr, out jzmat);
                //    allDie2[i] = allDie[i];
                allJZMat2[index] = jzmat;

                Cv2.ImWrite("d:\\new1\\" + index.ToString() + ".bmp", image);

                Mat image2 = new Mat();
                MeasureAB1.JZMat2Mat(jzmat, image2.CvPtr);
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", image2);
                list3.Add(image2.Clone());
                array3[index] = image2.Clone();
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", array3[index]);
            }
            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                Mat testmat = list3[index];//.
                //int kkk = testmat.Ptr<OpenCvSharp.Vec3b>(433, 391)[0];
                byte ttt = testmat.Get<byte>(433, 391);
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", array3[index]);
            }
            int LenOut = 5;
            double[] gapHeightSiteRow0SiteCol0 = new double[LenOut];
            JZMat[] allJZMat3 = new JZMat[allJZMat.Count];
            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                //Mat testmat = array3[index];//.
                MeasureAB1.Mat2JZMat(array3[index].CvPtr, out allJZMat3[index]);
            }
            int return_value = MeasureAB1.MeasureAB1_DefectDetectExecute_Gap(pD, allDie2, allJZMat3, allDie.Count, gapHeightSiteRow0SiteCol0, LenOut);

            Debug.WriteLine("输出结果");
            for (int i = 0; i < LenOut; i++)
            {

                Debug.WriteLine($"gapHeightSiteRow0SiteCol0[i] =: {gapHeightSiteRow0SiteCol0[i]}");
                Debug.WriteLine("c#解析完成");
            }

            Debug.WriteLine("c#端gap量测完成");



            MeasureAB1.MeasureAB1_Delete(pD);
        }

        public void MeasureAB1MatchTest()
        {
            string imageDir = "E:\\Backup\\项目\\ab1项目\\Algo\\Image251212";

            if (ImageProcessor.ReadAllImage(imageDir, out List<EveryDieNoMat> allDie, out List<JZMat> allJZMat) == 0)
            {
                Debug.WriteLine($"成功处理 {allDie.Count} 个图像");

                // 可以在这里使用allDie列表进行后续处理
                for (int i = 0; i < allDie.Count; i = i + 1)
                {
                    EveryDieNoMat die = allDie[i];

                    Debug.WriteLine($"Index: {die.index}, " +
                    $"Row: {die.IndexRow}, Col: {die.IndexCol}, " +
                    $"SiteRow: {die.IndexSiteRow}, SiteCol: {die.IndexSiteCol}, " +
                    $"StageX: {die.IndexStageX}, StageY: {die.IndexStageY}");
                    //Mat mat = die.ImageDie;

                    EveryDieNoMat everydieNoMat;
                    everydieNoMat.print_flag = 0;
                    everydieNoMat.index = die.index;
                    everydieNoMat.IndexRow = die.IndexRow;
                    everydieNoMat.IndexCol = die.IndexCol;
                    everydieNoMat.IndexSiteRow = die.IndexSiteRow;
                    everydieNoMat.IndexSiteCol = die.IndexSiteCol;
                    everydieNoMat.IndexStageX = die.IndexStageX;
                    everydieNoMat.IndexStageY = die.IndexStageY;

                    //JZMat jzMat = (JZMat)Marshal.PtrToStructure(die.ImageDie, typeof(JZMat));
                    JZMat jzMat = allJZMat[i];

                    //MeasureAB1.MeasureAB1_LoadImgNoMat(pD, everydieNoMat, jzMat);
                }
            }
            Debug.WriteLine("所有图像数据加载完成");

            EveryDieNoMat[] allDie2 = new EveryDieNoMat[allDie.Count];
            JZMat[] allJZMat2 = new JZMat[allJZMat.Count];
            for (int i = 0; i < allDie.Count; i++)
            {
                allDie2[i] = allDie[i];
                allJZMat2[i] = allJZMat[i];
            }

            try
            {
                ModePara modelpara = new ModePara
                {
                    lowthre = 50,
                    highthre = 150,
                    dis = 100,
                    levels = 360,
                    dp = 2,
                    maxBufferSize = 1000,
                };
                IntPtr pD = MeasureAB1.MeasureAB1_Create();
                JZMat JZtemplate_0_ = new JZMat();
                //IntPtr shape_model_0_;

                JZMat JZtemplate = new JZMat();
                //IntPtr shape_model ;

                for (int i = 0; i < allDie.Count; i++)
                {


                    EveryDieNoMat everydieNoMat = allDie2[i];
                    JZMat jZMat = allJZMat2[i];

                    if (i == 0)
                    {
                        JZRect rect = new JZRect();
                        rect.x = 300;
                        rect.y = 300;
                        rect.width = 2100;
                        rect.height = 2100;

                        MeasureAB1.MeasureAB1_TestCreateTemplate(pD, everydieNoMat, jZMat, rect, modelpara, JZtemplate_0_/*, out shape_model_0_*/);
                        Debug.WriteLine("end create222222222");
                        JZtemplate = JZtemplate_0_;
                        //shape_model = shape_model_0_;

                    }
                    double x, y;
                    MeasureAB1.MeasureAB1_TestFindTemplate(pD, everydieNoMat, jZMat, JZtemplate, /*shape_model, */out x, out y);
                    Debug.WriteLine($"x is {x},y is {y}");


                }
                MeasureAB1.MeasureAB1_Delete(pD);
            }
            catch (AccessViolationException ex)
            {
                Debug.WriteLine($"堆栈跟踪：\n{ex.StackTrace}");
                // 查看哪些方法导致了异常
            }


            // int return_value = MeasureAB1.MeasureAB1_DefectDetectExecute_DieShift(pD, allDie2, allJZMat2, 226 /*allDie2.Count*/, ArrayXToCenter, ArrayYToCenter, LenOut);









            //Debug.WriteLine("输出结果");
            //for (int i = 0; i < 113; i++)
            //{

            //    Debug.WriteLine($"ArrayXToCenter[i] =: {ArrayXToCenter[i] }");
            //    Debug.WriteLine($"ArrayYToCenter[i] =: {ArrayYToCenter[i] }");
            //    Debug.WriteLine("c#解析完成");
            //}

            Debug.WriteLine("c#DieShift量测完成");
        }

        public void MeasureAB1MatchNCCHTest()
        {
            Debug.WriteLine("C#  NCCTEST");
            IntPtr pD = MeasureAB1.MeasureAB1_Create();

            string imageDir = @"E:\Backup\项目\ab1项目\Algo\Image251212";
            List<string> imageFiles = ImageProcessor.GetImageFiles(imageDir);

            string filePath = imageFiles[0];

            // 读取图像
            Mat image = Cv2.ImRead(filePath, ImreadModes.Grayscale);
            JZMat jzmat;
            MeasureAB1.Mat2JZMat(image.CvPtr, out jzmat);



            JZRect rect = new JZRect();
            rect.x = 1000;
            rect.y = 1000;
            rect.width = 200;
            rect.height = 200;


            string level = "auto";
            double AngleStart = 0;
            double AngleExtent = 0;
            string AngleStep = "auto";
            string Metric = "use_polarity";

            MeasureAB1.MeasureAB1_TestCreateTemplateNCCH(pD, jzmat, rect, level, AngleStart, AngleExtent, AngleStep, Metric, "4.ncm");

            AngleStart = 0;
            AngleExtent = 0;
            double MinScore = 0.5;
            double NumMatch = 1;
            double MaxOverlap = 0.5;
            string SubPixel = "true";
            double NumLevels = 0;
            double x = 0, y = 0, angle = 0, score = 0;
            MeasureAB1.MeasureAB1_TestFindTemplateNCCH(pD, jzmat, "4.ncm", AngleStart, AngleExtent,
                  MinScore, NumMatch, MaxOverlap, SubPixel, NumLevels, ref x, ref y, ref angle, ref score);
            Debug.WriteLine("x={0}", x);
            Debug.WriteLine("y={0}", y);
            Debug.WriteLine("angle={0}", angle);
            Debug.WriteLine("score={0}", score);
            MeasureAB1.MeasureAB1_Delete(pD);
        }

        public void MeasureAB1MatchShapeHTest()
        {
            Debug.WriteLine("C#  ShapeTEST");
            IntPtr pD = MeasureAB1.MeasureAB1_Create();

            string imageDir = @"E:\Backup\项目\ab1项目\Algo\Image251212";
            List<string> imageFiles = ImageProcessor.GetImageFiles(imageDir);

            string filePath = imageFiles[0];

            // 读取图像
            Mat image = Cv2.ImRead(filePath, ImreadModes.Grayscale);
            JZMat jzmat;
            MeasureAB1.Mat2JZMat(image.CvPtr, out jzmat);



            JZRect rect = new JZRect();
            rect.x = 1000;
            rect.y = 1000;
            rect.width = 200;
            rect.height = 200;

            double AngleStart = 0;
            double AngleExtent = 0;
            string AngleStep = "auto";
            string Optimization = "none";
            string Metric = "use_polarity";
            double Contrast = 30;
            double MinContrast = 10;

            MeasureAB1.MeasureAB1_TestCreateTemplateShapeH(pD, jzmat, rect, "auto", AngleStart, AngleExtent, AngleStep, Metric, Optimization, Contrast, MinContrast, "11.shm");

            /*double*/
            AngleStart = 0;
            /*double*/
            AngleExtent = 0;
            double MinScore = 0.5;
            double NumMatch = 1;
            double MaxOverlap = 0.5;
            string SubPixel = "true";
            double NumLevels = 0;
            double Greediness = 0.7;
            double x = 0, y = 0, angle = 0, score = 0;
            MeasureAB1.MeasureAB1_TestFindTemplateShapeH(pD, jzmat, "11.shm", AngleStart, AngleExtent,
                  MinScore, NumMatch, MaxOverlap, SubPixel, NumLevels, Greediness, ref x, ref y, ref angle, ref score);
            Debug.WriteLine("x={0}", x);
            Debug.WriteLine("y={0}", y);
            Debug.WriteLine("angle={0}", angle);
            Debug.WriteLine("score={0}", score);
            MeasureAB1.MeasureAB1_Delete(pD);
        }

        public void MeasureAB1CalBigImgAndAllRowsColsTest()
        {
            Debug.WriteLine("c#工程调用算法,计算拼接大图和所有的行列号");

            IntPtr pD = MeasureAB1.MeasureAB1_Create();


            globlePara m_globle_para = new globlePara
            {
                switch_method = 1,
                print_flag = 0,
            };

            DieShiftPara m_AllDieShift_para = new DieShiftPara
            {
                print_flag = 0,
                ref_die_row_left = 26,
                ref_die_col_left = 4,
                ref_die_row_right = 26,
                ref_die_col_right = 52,
                TopLeftIndexSiteRow = 0,
                TopLeftIndexSiteCol = 0,
                BottomRightIndexSiteRow = 3,
                BottomRightIndexSiteCol = 3,


                XAxisDirectMechineImage = 1,  //x轴方向机械和图像一致
                YAxisDirectMechineImage = -1,//y轴方向机械和图像相反

                pixel_size = 0.0006,                       //像素当量mm/像素

                TopLeftMatchMethod = 0,                        //匹配定位算法分支流程选择
                TopLeftMatchMoveRow = 0,                    //匹配位置移动到目标位置的行像素数
                TopLeftMatchMoveCol = 0,                      //匹配位置移动到目标位置的列像素数
                TopLeftModelIndex = 0,
                TopLeftModelX = 0,                                 //模板匹配选取的矩形区域
                TopLeftModelY = 0,
                TopLeftModelWidth = 100,
                TopLeftModelHeight = 100,
                //string TopLeftModelPath;                               //模板文件路径和名称

                BottomRightMatchMethod = 0,               //匹配定位算法分支流程选择
                BottomRightMatchMoveRow = 0,            //匹配位置移动到目标位置的行像素数
                BottomRightMatchMoveCol = 0,              //匹配位置移动到目标位置的列像素数
                BottomRightModelIndex = 0,
                BottomRightModelX = 0,                          //模板匹配选取的矩形区域
                BottomRightModelY = 0,
                BottomRightModelWidth = 100,
                BottomRightModelHeight = 100,

            };

            MeasureAB1.DefectDetectSetParam0(pD, out m_globle_para);
            MeasureAB1.DefectDetectSetParam1(pD, out m_AllDieShift_para);


            //Bitmap bitmap = new Bitmap("E:/image20251108-2/1.bmp");

            //string imageDir = @"E:\Backup\项目\ab1项目\Algo\AlgoImages\row3col24";
            string imageDir = @"E:\Backup\项目\ab1项目\Algo\AlgoImages\AB1-IMG\IMG塑封片20251108-2";


            //arrayAllDie = new List<EveryDieNoMat>();
            //arrayJZMat = new List<JZMat>();
            // 获取图像文件列表
            List<string> imageFiles = ImageProcessor.GetImageFiles(imageDir);

            if (imageFiles.Count == 0)
            {
                Debug.WriteLine($"在目录 {imageDir} 中未找到图像文件");
                return;
            }

            Debug.WriteLine($"找到 {imageFiles.Count} 个图像文件");

            // 按文件名排序
            //imageFiles.Sort();

            // 正则表达式模式
            Regex dieRowRegex = new Regex(@"dieRow_(\d+)_");
            Regex dieColRegex = new Regex(@"dieCol_(\d+)_");
            Regex siteRowRegex = new Regex(@"siteRow_(\d+)_");
            Regex siteColRegex = new Regex(@"siteCol_(\d+)_");
            Regex stageXRegex1 = new Regex(@"stageX-(-?\d*\.?\d+)_");  // stageX--格式
            Regex stageXRegex2 = new Regex(@"stageX-(-?\d*\.?\d+)_");  // stageX-格式
            Regex stageYRegex1 = new Regex(@"stageY-(-?\d*\.?\d+)");   // stageY--格式
            Regex stageYRegex2 = new Regex(@"stageY-(-?\d*\.?\d+)");   // stageY-格式


            if (ImageProcessor.ReadAllImage(imageDir, out List<EveryDieNoMat> allDie, out List<JZMat> allJZMat) == 0)
            {
                Debug.WriteLine($"成功处理 {allDie.Count} 个图像");

                // 可以在这里使用allDie列表进行后续处理
                for (int i = 0; i < allDie.Count; i = i + 1)
                {
                    EveryDieNoMat die = allDie[i];

                    Debug.WriteLine($"Index: {die.index}, " +
                    $"Row: {die.IndexRow}, Col: {die.IndexCol}, " +
                    $"SiteRow: {die.IndexSiteRow}, SiteCol: {die.IndexSiteCol}, " +
                    $"StageX: {die.IndexStageX}, StageY: {die.IndexStageY}");
                    //Mat mat = die.ImageDie;

                    EveryDieNoMat everydieNoMat;
                    everydieNoMat.print_flag = 0;
                    everydieNoMat.index = die.index;
                    everydieNoMat.IndexRow = die.IndexRow;
                    everydieNoMat.IndexCol = die.IndexCol;
                    everydieNoMat.IndexSiteRow = die.IndexSiteRow;
                    everydieNoMat.IndexSiteCol = die.IndexSiteCol;
                    everydieNoMat.IndexStageX = die.IndexStageX;
                    everydieNoMat.IndexStageY = die.IndexStageY;

                    //JZMat jzMat = (JZMat)Marshal.PtrToStructure(die.ImageDie, typeof(JZMat));
                    JZMat jzMat = allJZMat[i];

                    //MeasureAB1.MeasureAB1_LoadImgNoMat(pD, everydieNoMat, jzMat);
                }
            }
            Debug.WriteLine("所有图像数据加载完成");
            MeasureAB1.DefectDetectSetParam(pD, "3.json");

            Debug.WriteLine("c#解析完成");

            // List<EveryDieNoMat> allDie, out List<JZMat> allJZMat;
            // List<JZMat> m_LoadedImage = new JZMat[allDie.Count];
            //List<EveryDieNoMat> m_LoadedAllDie = new EveryDieNoMat[allDie.Count];

            EveryDieNoMat[] allDie2 = new EveryDieNoMat[allDie.Count];
            JZMat[] allJZMat2 = new JZMat[allJZMat.Count];
            for (int i = 0; i < allDie.Count; i++)
            {
                allDie2[i] = allDie[i];
                allJZMat2[i] = allJZMat[i];
            }
            List<Mat> list3 = new List<Mat>();
            Mat[] array3 = new Mat[allDie.Count];
            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                string filePath = imageFiles[index];

                // 读取图像
                //Mat image = Cv2.ImRead(filePath, ImreadModes.Grayscale);
                Mat temp = Cv2.ImRead(filePath, ImreadModes.Grayscale);
                Mat image = new Mat();
                Cv2.Resize(temp, image, new Size(temp.Width * 0.005, temp.Height * 0.005));//dxm resize


                JZMat jzmat;
                MeasureAB1.Mat2JZMat(image.CvPtr, out jzmat);
                //    allDie2[i] = allDie[i];
                allJZMat2[index] = jzmat;

                Cv2.ImWrite("d:\\new1\\" + index.ToString() + ".bmp", image);

                Mat image2 = new Mat();
                MeasureAB1.JZMat2Mat(jzmat, image2.CvPtr);
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", image2);
                list3.Add(image2.Clone());
                array3[index] = image2.Clone();
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", array3[index]);
            }
            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                Mat testmat = list3[index];//.
                //int kkk = testmat.Ptr<OpenCvSharp.Vec3b>(433, 391)[0];
                //byte ttt = testmat.Get<byte>(433, 391);
                Cv2.ImWrite("d:\\new2\\" + index.ToString() + ".bmp", array3[index]);
            }
            int LenOut = 113;
            double[] ArrayXToCenter = new double[LenOut];
            double[] ArrayYToCenter = new double[LenOut];
            JZMat[] allJZMat3 = new JZMat[allJZMat.Count];
            double[] ArrayJiX = new double[allDie.Count];
            double[] ArrayJiY = new double[allDie.Count];

            for (int index = 0; index < allDie.Count /* imageFiles.Count*/; index++)
            {
                //Mat testmat = array3[index];//.
                MeasureAB1.Mat2JZMat(array3[index].CvPtr, out allJZMat3[index]);
                ArrayJiX[index] = allDie2[index].IndexStageX;
                ArrayJiY[index] = allDie2[index].IndexStageY;
            }

            double scale = 1;//old:0.01 前面resize以后，这里改为1
            double pixelsize = 0.0006;
            //JZMat outBigImg = new JZMat();
            int structSizeJZMat = Marshal.SizeOf(typeof(JZMat));
            IntPtr outBigImgPtr = Marshal.AllocHGlobal(structSizeJZMat);
            double[] ArrayRows = new double[allDie.Count];
            double[] ArrayCols = new double[allDie.Count];
            int len = allDie.Count;
            double overlap = 0.2;
            int return_value2 = MeasureAB1.MeasureAB1_CalBigImgAndAllRowsCols(pD, allJZMat3, len, ArrayJiX, ArrayJiY, scale, pixelsize, overlap, outBigImgPtr, ArrayRows, ArrayCols);

            Debug.WriteLine("输出结果");
            for (int i = 0; i < len; i++)
            {

                Debug.WriteLine($"ArrayRows[i] =: {ArrayRows[i]}");
                Debug.WriteLine($"                       ArrayCols[i] =: {ArrayCols[i]}");
            }

            Debug.WriteLine("c#拼接大图和行列号计算完成");

            JZRect rect = new JZRect();
            // IntPtr itemPtr = new IntPtr(outBigImgPtr.ToInt64() + structSizeJZMat );
            JZMat outBigImg = Marshal.PtrToStructure<JZMat>(outBigImgPtr);

            //IntPtr itemPtr = new IntPtr(outBigImgPtr.ToInt64() );
            //JZMat outBigImg = Marshal.PtrToStructure<JZMat>(itemPtr);
            Mat BigImgMat = new Mat();
            MeasureAB1.JZMat2Mat(outBigImg, BigImgMat.CvPtr);
            Cv2.ImWrite("d:\\bigimg.bmp", BigImgMat);

            Debug.WriteLine("c#保存拼接大图完成");

            //rect.x = 985;
            //rect.y = 524;
            //rect.width = 1035 - 985;
            //rect.height = 574 - 524;

            rect.x = 10;
            rect.y = 10;
            rect.width = 100;
            rect.height = 100;


            string level = "auto";
            double AngleStart = 0;
            double AngleExtent = 0;
            string AngleStep = "auto";
            string Metric = "use_polarity";

            Mat outBigImg2 = Cv2.ImRead("d:\\bigimg.bmp", ImreadModes.Grayscale);
            JZMat jzmat2;
            MeasureAB1.Mat2JZMat(outBigImg2.CvPtr, out jzmat2);

            MeasureAB1.MeasureAB1_TestCreateTemplateNCCH(pD, jzmat2, rect, level, AngleStart, AngleExtent, AngleStep, Metric, "4.ncm");

            AngleStart = 0;
            AngleExtent = 0;
            double MinScore = 0.5;
            double NumMatch = 100;
            double MaxOverlap = 0.5;
            string SubPixel = "true";
            double NumLevels = 0;
            double x = 0, y = 0, angle = 0, score = 0;
            MeasureAB1.MeasureAB1_TestFindTemplateNCCH(pD, jzmat2, "4.ncm", AngleStart, AngleExtent,
                  MinScore, NumMatch, MaxOverlap, SubPixel, NumLevels, ref x, ref y, ref angle, ref score);
            Debug.WriteLine("x={0}", x);
            Debug.WriteLine("y={0}", y);
            Debug.WriteLine("angle={0}", angle);
            Debug.WriteLine("score={0}", score);

            MeasureAB1.MeasureAB1_Delete(pD);
        }
    }
}
