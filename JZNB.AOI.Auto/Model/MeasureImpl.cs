using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using OpenCvSharp;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using static Emgu.Util.Platform;
using static OpenCvSharp.FileStorage;

namespace JZNB.AOI.Auto.Model
{
    public class MeasureImpl : IMeasure
    {
        public string ModuleName { get; set; } = "Measure";


        public bool GetPattern()
        {
            return true;
        }

        /// <summary>
        /// Notch坐标，作为寻找Mark点的位置，正常应该由recipe导入
        /// </summary>
        public Position RoughMarkPosition { get; set; } = new Position() { X = 100, Y = 100, Z = 0 };


 
        public Position ThetaCalLeftMarkPosition { get; set; } = new Position() { X = 44.5176, Y = 240.3017, Z = -33.19 };
        public Position ThetaCalRightMarkPosition { get; set; } = new Position() { X = 327.736, Y = 240.5017, Z = -33.19 };

        public JZMat ThetaCalLeftMarkTemplate { get; set; } = new JZMat();
        public JZMat ThetaCalRightMarkTemplate { get; set; } = new JZMat();

        /// <summary>
        /// 开始扫描的位置
        /// </summary>
        public Position StartScanPosition { get; set; } = new Position();

        /// <summary>
        /// 直径
        /// </summary>
        public int Diameter { get; set; } = 300;

        /// <summary>
        /// 视野宽度
        /// </summary>
        public int FovWidth { get; set; } = 20;

        /// <summary>
        /// 视野高度
        /// </summary>
        public int FovHeight { get; set; } = 20;

        /// <summary>
        /// 粗定位偏移量X
        /// </summary>
        public double RoughOffsetX { get; set; } = 0;

        /// <summary>
        /// 粗定位偏移量Y
        /// </summary>
        public double RoughOffsetY { get; set; } = 0;

        /// <summary>
        /// X方向像素当量
        /// </summary>
        public double ScaleX { get; set; } = 1;

        /// <summary>
        /// Y方向像素当量
        /// </summary>
        public double ScaleY { get; set; } = 1;
        /// <summary>
        /// Mark的模板
        /// </summary>
        public JZMat MarkTemplate { get; set; } = new JZMat();
        public bool RunMeasure()
        {

            try
            {
                //TestAlgo();

                //var algo = new AlgoTest();
                //algo.MeasureAB1MatchShapeHTest();
                //algo.MeasureAB1DieShiftTest();
                //algo.MeasureAB1GapTest();
                //algo.MeasureAB1MatchNCCHTest();
                //algo.MeasureAB1MatchTest();
                //algo.MeasureAB1SOHTest();
                //algo.MeasureAB1TTVTest();
                //algo.MeasureAB1WarpageTest();

                //algo.MeasureAB1CalBigImgAndAllRowsColsTest();
                //return true;
                //拍照拿个Mark图
                var str = "";
                JZRect rect = new JZRect();
                rect.x = 949;
                rect.y = 282;
                rect.width = 895;
                rect.height = 1266;

                ModePara modelpara = new ModePara
                {
                    lowthre = 50,
                    highthre = 150,
                    dis = 100,
                    levels = 360,
                    dp = 2,
                    maxBufferSize = 1000,
                };

                //if (GoToPostionAndCreateTemplate(ThetaCalLeftMarkPosition,nameof(ThetaCalLeftMarkPosition),new EveryDieNoMat(),rect,modelpara,out ThetaCalLeftMarkTemplate))


                //var cam = camera!.GetCamera(CameraType.WhiteLightCamera);
                //if (cam == null)
                //{
                //    EAPEntry.Instance.ReportAlarm(AlarmType.CameraAlarm);
                //    str = Utils.TryFindResource("CannotFindCameraStr", "Cannot Find Camera");
                //    LogService.Instance.Error(str, ModuleName);
                //    return false;
                //}
                //if (!cam.Connect())
                //{
                //    return false;
                //}
                //var frame = cam.GrabOne(5000);
                //if (frame == null)
                //{
                //    LogService.Instance.Error("Can not grabe one image", ModuleName);
                //    return false;
                //}
                //var bmp = frame.ToBitmap();
                //if (!Directory.Exists(Commons.AcquireImagesDir))
                //{
                //    Directory.CreateDirectory(Commons.AcquireImagesDir);
                //}
                //var filePath = Path.Combine(Commons.AcquireImagesDir, "MarkTemplate.bmp");
                //bmp.Save(filePath,ImageFormat.Bmp);
                //var roi = cam.GetRoiItem();
                //if (roi == null)
                //{
                //    return false;
                //};
                //JZRect rect = new JZRect();
                //rect.x = 949;
                //rect.y = 282;
                //rect.width = 895;
                //rect.height = 1266;

                //if (!CreateMarkTemplate(frame.ToJZMat(), rect))
                //{
                //    return false;
                //}


                //if (!GetRoughXYOffset(out double offsetX, out double offsetY))
                //{
                //    return false;
                //}

                //RoughOffsetX = offsetX;
                //RoughOffsetY = offsetY;
                //LogService.Instance.Info($"RoughOffsetX is {RoughOffsetX},RoughOffsetY is {RoughOffsetY}");

                //扫描map图
                if (!ScanWafer())
                {
                    return false;
                }
                //拼图

                //获取每个Die的粗定位位置

                //走到每个Die的粗定位位置，切换高倍，重新捕获Die的模板，获取精准位置


                //走到每个Die的精准位置
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }


        }

        public bool GoToPostionAndCreateTemplate(Position pos,string templateName, EveryDieNoMat dieNoMat, JZRect rect, ModePara modelpara,ref JZMat template)
        {
            var algo = IntPtr.Zero;
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

                var result = motion!.GoToPosition(pos);
                if (!result)
                {
                    return false;
                }

                var cam = camera!.GetCamera(CameraType.WhiteLightCamera);
                if (cam == null)
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.CameraAlarm);
                    str = Utils.TryFindResource("CannotFindCameraStr", "Cannot Find Camera");
                    LogService.Instance.Error(str, ModuleName);
                    return false;
                }               

                if (!cam.Connect())
                {
                    return false;
                }
                var frame = cam.GrabOne(5000);
                if (frame == null)
                {
                    LogService.Instance.Error("Can not grabe one image", ModuleName);
                    return false;
                }
                var bmp = frame.ToBitmap();
                if (!Directory.Exists(Commons.AcquireImagesDir))
                {
                    Directory.CreateDirectory(Commons.AcquireImagesDir);
                }
                var filePath = Path.Combine(Commons.AcquireImagesDir, $"{templateName}.bmp");
                bmp.Save(filePath, ImageFormat.Bmp);
                //var roi = cam.GetRoiItem();
                //if (roi == null)
                //{
                //    return false;
                //};
                //JZRect rect = new JZRect();
                //rect.x = 949;
                //rect.y = 282;
                //rect.width = 895;
                //rect.height = 1266;

                algo = MeasureAB1.MeasureAB1_Create();

                //EveryDieNoMat everydieNoMat = new EveryDieNoMat();

                //ModePara modelpara = new ModePara
                //{
                //    lowthre = 50,
                //    highthre = 150,
                //    dis = 100,
                //    levels = 360,
                //    dp = 2,
                //    maxBufferSize = 1000,
                //};

                MeasureAB1.MeasureAB1_TestCreateTemplate(algo, dieNoMat, frame.ToJZMat(), rect, modelpara, template);
                return true;

            }
            catch (Exception ex)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.SoftwareAlarm);
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }
            finally
            {
                if (algo != IntPtr.Zero)
                {
                    LogService.Instance.Debug("MeasureAB1_Delete", ModuleName);
                    MeasureAB1.MeasureAB1_Delete(algo);
                }

            }

        }

        

        public bool CreateMarkTemplate(JZMat imageMat, JZRect rect)
        {
            var algo = IntPtr.Zero;
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
                LogService.Instance.Debug("MeasureAB1_Create", ModuleName);
                algo = MeasureAB1.MeasureAB1_Create();

                EveryDieNoMat everydieNoMat = new EveryDieNoMat();
                //JZRect rect = new JZRect();
                //rect.x = 300;
                //rect.y = 300;
                //rect.width = 2100;
                //rect.height = 2100;

                ModePara modelpara = new ModePara
                {
                    lowthre = 50,
                    highthre = 150,
                    dis = 100,
                    levels = 360,
                    dp = 2,
                    maxBufferSize = 1000,
                };
                //拍到的图像路径
                //Bitmap imageBitmap = new Bitmap(imagePath);
                //JZMat jZMat = imageBitmap.BmpConvertToMat();
                MeasureAB1.MeasureAB1_TestCreateTemplate(algo, everydieNoMat, imageMat, rect, modelpara, MarkTemplate);

                return true;
            }
            catch (Exception ex)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.SoftwareAlarm);
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }
            finally
            {
                if (algo != IntPtr.Zero)
                {
                    LogService.Instance.Debug("MeasureAB1_Delete", ModuleName);
                    MeasureAB1.MeasureAB1_Delete(algo);
                }

            }
        }
        private void TestAlgo()
        {
            //测试算法接口
            int outInt = 0;
            MeasureAB1.AddTest(3, 5, ref outInt);
            Debug.WriteLine($"outInt=----: {outInt}");


            int[] array = new int[10];
            for (int i = 0; i < 10; i++)
            {
                array[i] = i;
            }
            int[] outputarray = new int[10];
            MeasureAB1.AddTestArray(array, 10, outputarray);


            IntPtr pD = MeasureAB1.MeasureAB1_Create();


            Mat imgIn = Cv2.ImRead("E:\\Backup\\项目\\ab1项目\\Algo\\img\\1.bmp", ImreadModes.Grayscale);
            Mat imgOut = new Mat();
            MeasureAB1.MeasureAB1_TestMat(pD, imgIn.CvPtr, imgOut.CvPtr);

            JZMat jzmatIn = new JZMat();
            Mat matOut = new Mat();
            MeasureAB1.Mat2JZMat(imgIn.CvPtr, out jzmatIn);
            MeasureAB1.JZMat2Mat(jzmatIn, matOut.CvPtr);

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

            }
            finally
            {
                Marshal.FreeHGlobal(structOut2); // 释放内存
            }


            JZMat[] imgIn2 = new JZMat[3];
            JZMat[] imgOut2 = new JZMat[3];
            int len = 3;


            Bitmap bitmap = new Bitmap("E:\\Backup\\项目\\ab1项目\\Algo\\img\\1.bmp");


            JZMat a1 = bitmap.BmpConvertToMat();

            imgIn2[0] = a1;
            imgIn2[1] = a1;
            imgIn2[2] = a1;

            //MeasureAB1.MeasureAB1_TestJZMatArray( pD, imgIn2,  out imgOut2,  len);

            Debug.WriteLine($"MeasureAB1_TestJZMatArray");

            List<Mat> imgInArray = new List<Mat>(10);
            List<Mat> imgOutArray = new List<Mat>(10);

            for (int i = 0; i < 10; i++)
            {
                imgInArray[i] = imgIn.Clone();
            }

            int size = Marshal.SizeOf(typeof(Mat)) * 10;
            IntPtr pBuff = Marshal.AllocHGlobal(size);

            string imageDir = @"E:/image20251108-2/IMG塑封片20251108-2";

            if (ImageProcessor.ReadAllImage(imageDir, out List<EveryDieNoMat> allDie, out List<JZMat> allJZMat) == 0)
            {
                Console.WriteLine($"成功处理 {allDie.Count} 个图像");

                // 可以在这里使用allDie列表进行后续处理
                for (int i = 0; i < allDie.Count; i = i + 1)
                {
                    EveryDieNoMat die = allDie[i];

                    Console.WriteLine($"Index: {die.index}, " +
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
            Console.WriteLine("所有图像数据加载完成");
            MeasureAB1.DefectDetectSetParam(pD, "3.json");

            Console.WriteLine("c#解析完成");

            EveryDieNoMat[] allDie2 = new EveryDieNoMat[allDie.Count];
            JZMat[] allJZMat2 = new JZMat[allJZMat.Count];

            double[] ArrayXToCenter = new double[113];
            double[] ArrayYToCenter = new double[113];
            int LenOut = 113;
            for (int i = 0; i < allDie.Count; i++)
            {
                allDie2[i] = allDie[i];
                allJZMat2[i] = allJZMat[i];
            }
            int return_value = MeasureAB1.MeasureAB1_DefectDetectExecute_DieShift(pD, allDie2, allJZMat2, allDie.Count, ArrayXToCenter, ArrayYToCenter, LenOut);

            Console.WriteLine("输出结果");

            for (int i = 0; i < 113; i++)
            {

                Console.WriteLine($"ArrayXToCenter[i] =: {ArrayXToCenter[i]}");
                Console.WriteLine($"ArrayYToCenter[i] =: {ArrayYToCenter[i]}");
                Console.WriteLine("c#解析完成");
            }

            Console.WriteLine("c#DieShift量测完成");



            MeasureAB1.MeasureAB1_Delete(pD);

        }

        /// <summary>
        /// 获取当前晶圆的位置偏移量
        /// </summary>
        /// <returns></returns>
        public bool GetRoughXYOffset(out double offsetX, out double offsetY)
        {
            offsetX = 0;
            offsetY = 0;
            var algo = IntPtr.Zero;
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
                var result = motion!.GoToPosition(RoughMarkPosition);
                if (!result)
                {
                    return false;
                }
                LogService.Instance.Debug("MeasureAB1_Create", ModuleName);
                algo = MeasureAB1.MeasureAB1_Create();

                JZMat inMat = new JZMat();
                EveryDieNoMat dieNoMat = new EveryDieNoMat();
                MeasureAB1.MeasureAB1_TestFindTemplate(algo, dieNoMat, inMat, MarkTemplate, out double x, out double y);
                offsetX = x;
                offsetY = y;
            }
            catch (Exception ex)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.SoftwareAlarm);
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }
            finally
            {
                if (algo != IntPtr.Zero)
                {
                    LogService.Instance.Debug("MeasureAB1_Delete", ModuleName);
                    MeasureAB1.MeasureAB1_Delete(algo);
                }

            }

            return true;
        }

        /// <summary>
        /// 扫描晶圆
        /// </summary>
        /// <returns></returns>
        private bool ScanWafer()
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
                var cam = camera!.GetCamera(CameraType.WhiteLightCamera);
                if (cam == null)
                {
                    EAPEntry.Instance.ReportAlarm(AlarmType.CameraAlarm);
                    str = Utils.TryFindResource("CannotFindCameraStr", "Cannot Find Camera");
                    LogService.Instance.Error(str, ModuleName);
                    return false;
                }
                StartScanPosition.X = RoughMarkPosition.X + RoughOffsetX;
                StartScanPosition.Y = RoughMarkPosition.Y - Diameter / 2 + RoughOffsetY;
                StartScanPosition.Z = RoughMarkPosition.Z;


                var result = motion!.GoToPosition(StartScanPosition);
                if (!result)
                {
                    return false;
                }

                var heigtCount = Diameter / FovHeight;
                var widthCount = Diameter / FovWidth;

                for (int i = 0; i < widthCount; i++)
                {
                    var xpos = StartScanPosition.X + FovWidth * i;
                    motion.AxisX!.MoveAbsolute(xpos);
                    for (int j = 0; j < heigtCount; j++)
                    {
                        var ypos = StartScanPosition.Y + FovHeight * j;
                        motion.AxisY!.MoveRelative(ypos);
                        LogService.Instance.Info($"Current Postion:X:{motion.AxisX!.GetPosition()},Y:{motion.AxisY.GetPosition()}");

                        var frame = cam.GrabOne(5000);
                        if (frame == null)
                        {
                            LogService.Instance.Error("Can not grabe one image", ModuleName);
                            return false;
                        }
                        //dieRow_3_dieCol_24_siteRow_0_siteCol_0_stageX - 131.900454757992_stageY--34.3368641321157_stageZ--55.380946322486.bmp
                        var bmp = frame.ToBitmap();
                        var posx = motion.AxisX.GetPosition();
                        var posy = motion.AxisY.GetPosition();

                        var filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{j + 1}_dieCol_{i + 1}_stageX-{posx}_stageY-{posy}.bmp");
                        bmp.Save(filePath);
                    }
                }
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}");
                return true;
            }
            catch (Exception ex)
            {
                EAPEntry.Instance.ReportAlarm(AlarmType.SoftwareAlarm);
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }

        }


        IMotionService? motion;
        ICameraService? camera;
        public MeasureImpl(IMotionService motion, ICameraService camera)
        {
            this.motion = motion;
            this.camera = camera;
        }
    }
}
