using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.DbModel.Job;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class ClarityDetectionViewModel : CameraViewModelBase
    {
        public override string LogSource => "ClarityDetectionViewModel";

        public ClarityDetectionViewModel()
        {
            RegisterMessages();
        }

        /// <summary>
        /// 检测到的圆形个数
        /// </summary>
        [ObservableProperty]
        private int detectionCount = 0;
        /// <summary>
        /// 最小清晰度值
        /// </summary>
        [ObservableProperty]
        private double minClarityValue = 0.0;
        /// <summary>
        /// 最大清晰度值
        /// </summary>
        [ObservableProperty]
        private double maxClarityValue = 100.0;

        [ObservableProperty]
        private ObservableCollection<double> greyscaleValue = new ObservableCollection<double>();

        public ClarityDetectionViewModel()
        {
            //RegisterMessages();
        }

        /// <summary>
        /// 获取清晰度
        /// </summary>
        [RelayCommand]
        private void GetClarity()
        {
            try
            {
                HObject currimage = CurrentFrameData?.ToHObject();
                if (currimage == null || RoiList == null || RoiList.Count == 0)
                {
                    LogService.Warn("Current image or ROI is null!", LogSource);
                    return;
                }
                //FindAllCircles(ho_Image);
                List<CircleInfo> circles = FindCirclesInROI_Direct(currimage, RoiList[0].Region);
                if (circles.Count == 0 || circles == null)
                {
                    RoiList.Remove(RoiList[0]);
                    SendRefreshRoiDisplayMessage();
                    LogService.Warn("No circles found in the specified ROI!", LogSource);
                    return;
                }
                // 步骤2：评估每个圆的清晰度
                //var clarityDetector = new CircleClarityDetector();
                //clarityDetector.EvaluateCircleClarity(ho_Image, circles);
                //CalculateImageDifference(ho_Image, 2, 2, hv_Height, hv_Width, out hv_FocusDifference);
                DetectionCount = circles.Count;
                // 步骤2：为每个圆设置索引
                for (int i = 0; i < circles.Count; i++)
                {
                    circles[i].Index = i;
                }
                //评估每个圆的清晰度
                var evaluatedCircles = EvaluateAllCirclesClarity(currimage, circles);

                MinClarityValue = Math.Round(evaluatedCircles.Min(c => c.OffsetDifference), 5);
                MaxClarityValue = Math.Round(evaluatedCircles.Max(c => c.OffsetDifference), 5);
                currimage.Dispose();
                RoiList.Remove(RoiList[0]);
                SendRefreshRoiDisplayMessage();
            }
            catch (Exception ex)
            {
                RoiList.Remove(RoiList[0]);
                SendRefreshRoiDisplayMessage();
                LogService.Warn("获取清晰度异常" + ex.Message, LogSource);

            }


        }

        /// <summary>
        /// 获取灰度值
        /// </summary>
        [RelayCommand]
        private void GetGreyscale()
        {
            using HObject currimage = CurrentFrameData?.ToHObject();
            if (currimage == null)
            {
                LogService.Warn("Current image is null!", LogSource);
                return;
            }
            GreyscaleValue.Clear();
            Create9GridAnalysis(currimage);
        }

        /// <summary>
        /// 计算图像清晰度，输出评价值(未归一化)
        /// </summary>
        /// <param name="ho_Image">输入图像</param>
        /// <param name="hv_OffsetRow">默认值2，一般不修改</param>
        /// <param name="hv_OffsetCol">默认值2，一般不修改</param>
        /// <param name="hv_Height">图像高</param>
        /// <param name="hv_Width">图像宽</param>
        /// <param name="hv_Difference">输出的评价值</param>
        //private bool CalculateImageDifference(HObject ho_Image, HTuple hv_OffsetRow,
        //  HTuple hv_OffsetCol, HTuple hv_Height, HTuple hv_Width, out HTuple hv_Difference)
        //{
        //    try
        //    {
        //        // Stack for temporary objects 
        //        HObject[] OTemp = new HObject[20];

        //        // Local iconic variables 

        //        HObject ho_TiledImage, ho_ImageConverted, ho_ImageSub;
        //        HObject ho_ImageAbs;

        //        // Local control variables 

        //        HTuple hv_Deviation = new HTuple();
        //        // Initialize local and output iconic variables 
        //        HOperatorSet.GenEmptyObj(out ho_TiledImage);
        //        HOperatorSet.GenEmptyObj(out ho_ImageConverted);
        //        HOperatorSet.GenEmptyObj(out ho_ImageSub);
        //        HOperatorSet.GenEmptyObj(out ho_ImageAbs);
        //        hv_Difference = new HTuple();
        //        using (HDevDisposeHelper dh = new HDevDisposeHelper())
        //        {
        //            ho_TiledImage.Dispose();
        //            HOperatorSet.TileImagesOffset(ho_Image, out ho_TiledImage, hv_OffsetRow.TupleAbs()
        //                , hv_OffsetCol.TupleAbs(), 0, 0, hv_Height - 1, hv_Width - 1, hv_Width, hv_Height);
        //        }
        //        {
        //            HObject ExpTmpOutVar_0;
        //            HOperatorSet.ConvertImageType(ho_TiledImage, out ExpTmpOutVar_0, "int2");
        //            ho_TiledImage.Dispose();
        //            ho_TiledImage = ExpTmpOutVar_0;
        //        }
        //        ho_ImageConverted.Dispose();
        //        HOperatorSet.ConvertImageType(ho_Image, out ho_ImageConverted, "int2");
        //        ho_ImageSub.Dispose();
        //        HOperatorSet.SubImage(ho_TiledImage, ho_ImageConverted, out ho_ImageSub, 1, 0);
        //        ho_ImageAbs.Dispose();
        //        HOperatorSet.AbsImage(ho_ImageSub, out ho_ImageAbs);
        //        hv_Difference.Dispose(); hv_Deviation.Dispose();
        //        HOperatorSet.Intensity(ho_ImageAbs, ho_ImageAbs, out hv_Difference, out hv_Deviation);
        //        ho_TiledImage.Dispose();
        //        ho_ImageConverted.Dispose();
        //        ho_ImageSub.Dispose();
        //        ho_ImageAbs.Dispose();

        //        hv_Deviation.Dispose();

        //        return true;
        //    }
        //    catch (Exception ex)
        //    {
        //        hv_Difference = new HTuple();
        //        LogService.Warn($"Calculate image difference failed: {ex.Message}", LogSource);
        //        return false;
        //    }

        //}

        public List<CircleInfo> FindAllCircles(HObject image)
        {
            List<CircleInfo> circles = new List<CircleInfo>();

            try
            {
                // 步骤1：亚像素边缘检测
                HOperatorSet.EdgesSubPix(
                    image,
                    out HObject edges,
                    "canny",      // 边缘检测算子
                    1.5,          // 滤波系数（Sigma）
                    20,           // 低阈值
                    40           // 高阈值

                );

                // 步骤2：分割轮廓为线段和圆弧
                HOperatorSet.SegmentContoursXld(
                    edges,
                    out HObject contoursSplit,
                    "lines_circles",  // 分割为直线和圆弧
                    5,                // 平滑系数
                    4,                // 最大线距离
                    2                 // 最大圆弧距离
                );

                // 步骤3：选择圆形轮廓
                HOperatorSet.SelectShapeXld(
                    contoursSplit,
                    out HObject selectedContours,
                    "circularity",    // 选择标准
                    "and",
                    0.8,              // 最小圆形度（0.8-0.9较好）
                    1.0               // 最大圆形度
                );

                // 步骤4：拟合圆形
                HOperatorSet.FitCircleContourXld(
                    selectedContours,
                    "algebraic",      // 拟合方法
                    -1,               // 迭代次数（-1表示自动）
                    0, 0,             // 初始参数（不指定）
                    3, 2,             // 拟合参数
                    out HTuple rows,
                    out HTuple cols,
                    out HTuple radii,
                    out HTuple startPhis,
                    out HTuple endPhis,
                    out HTuple order
                );

                // 存储结果
                for (int i = 0; i < rows.Length; i++)
                {
                    circles.Add(new CircleInfo
                    {
                        Row = rows[i].D,
                        Column = cols[i].D,
                        Radius = radii[i].D,
                        StartPhi = startPhis[i].D,
                        EndPhi = endPhis[i].D,
                        Index = i
                    });
                }

                // 释放Halcon对象
                edges.Dispose();
                contoursSplit.Dispose();
                selectedContours.Dispose();

                return circles;
            }
            catch (HalconException ex)
            {
                Console.WriteLine($"检测圆形时出错: {ex.Message}");
                return circles;
            }
        }
        public List<CircleInfo> FindCirclesInROI_Direct(HObject image, HObject roiRegion)
        {
            List<CircleInfo> circles = new List<CircleInfo>();

            try
            {
                // 1. 获取ROI的边界框
                HOperatorSet.SmallestRectangle1(roiRegion,
                    out HTuple roiRow1, out HTuple roiCol1,
                    out HTuple roiRow2, out HTuple roiCol2);

                // 2. 裁剪图像到ROI区域（提高性能）
                HOperatorSet.CropRectangle1(image, out HObject roiImage,
                    roiRow1.D, roiCol1.D, roiRow2.D, roiCol2.D);

                // 3. 在ROI图像中检测圆
                circles = DetectCirclesInROIImage(roiImage);

                // 4. 坐标转换回原图
                foreach (var circle in circles)
                {
                    circle.Row += roiRow1.D;
                    circle.Column += roiCol1.D;
                }

                // 5. 二次过滤：确保圆心在ROI内（可选）
                // circles = circles.Where(c => IsPointInRegion(c.Row, c.Column, roiRegion)).ToList();

                // 释放资源
                roiImage.Dispose();

                return circles;
            }
            catch (HalconException ex)
            {
                Console.WriteLine($"直接ROI检测出错: {ex.Message}");
                return circles;
            }
        }
        private List<CircleInfo> DetectCirclesInROIImage(HObject roiImage)
        {
            List<CircleInfo> circles = new List<CircleInfo>();

            try
            {
                //针对ROI图像
                HOperatorSet.EdgesSubPix(roiImage, out HObject edges, "canny", 1.5, 20, 40);

                // 获取ROI图像大小，动态设置检测参数
                HOperatorSet.GetImageSize(roiImage, out HTuple width, out HTuple height);
                double maxRadius = Math.Min(width.D, height.D) / 2;

                // 分割轮廓
                HOperatorSet.SegmentContoursXld(edges, out HObject contoursSplit,
                    "lines_circles", 5, 4, 2);

                // 根据ROI大小动态设置筛选条件
                HOperatorSet.SelectShapeXld(contoursSplit, out HObject selectedContours,
                    new HTuple("circularity", "contlength"),
                    "and",
                    new HTuple(0.7, 20),    // 圆形度，最小轮廓长度
                    new HTuple(1.0, 10000)  // 最大轮廓长度
                );

                // 拟合圆形
                HOperatorSet.FitCircleContourXld(selectedContours, "algebraic", -1, 0, 0, 3, 2,
                    out HTuple rows, out HTuple cols, out HTuple radii,
                    out HTuple startPhis, out HTuple endPhis, out HTuple order);

                // 存储结果
                for (int i = 0; i < rows.Length; i++)
                {
                    if (radii[i] > 5 && radii[i] < maxRadius * 0.8) // 限制最大半径
                    {
                        circles.Add(new CircleInfo
                        {
                            Row = rows[i].D,
                            Column = cols[i].D,
                            Radius = radii[i].D,
                            StartPhi = startPhis[i].D,
                            EndPhi = endPhis[i].D,
                            Index = i
                        });
                    }
                }

                // 释放资源
                edges.Dispose();
                contoursSplit.Dispose();
                selectedContours.Dispose();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ROI图像检测出错: {ex.Message}");
            }

            return circles;
        }

        /// <summary>
        /// 批量评估多个圆的清晰度
        /// </summary>
        /// <param name="image"></param>
        /// <param name="circles"></param>
        /// <returns></returns>
        public List<CircleInfo> EvaluateAllCirclesClarity(HObject image, List<CircleInfo> circles)
        {
            List<CircleInfo> evaluatedCircles = new List<CircleInfo>();

            foreach (var circle in circles)
            {
                try
                {
                    // 评估清晰度
                    bool success = EvaluateCircleClarity(image, circle);

                    if (success)
                    {
                        evaluatedCircles.Add(circle);

                        // 输出评估结果
                        //LogClarityResult(circle);
                    }
                    else
                    {
                        circle.OffsetDifference = 0;
                        circle.ClarityLevel = "评估失败";
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance?.Error($"评估圆形 #{circle.Index} 清晰度时出错: {ex.Message}",
                        "OffsetClarityEvaluator");
                    circle.OffsetDifference = 0;
                    circle.ClarityLevel = "评估异常";
                }
            }

            return evaluatedCircles;
        }

        /// <summary>
        /// 评估单个圆的清晰度（基于偏移差异）
        /// </summary>
        /// <param name="image"></param>
        /// <param name="circle"></param>
        /// <returns></returns>
        public bool EvaluateCircleClarity(HObject image, CircleInfo circle)
        {
            try
            {
                // 1. 提取圆形ROI区域
                HObject circleRegion = ExtractCircleRegion(image, circle);

                // 2. 计算偏移量（基于圆半径的比例）

                int offsetRow = 2 /*(int)Math.Max(1, offsetPixels)*/;
                int offsetCol = 2/*(int)Math.Max(1, offsetPixels)*/;

                // 3. 获取ROI尺寸
                HOperatorSet.RegionFeatures(circleRegion, "width", out HTuple width);
                HOperatorSet.RegionFeatures(circleRegion, "height", out HTuple height);

                // 4. 计算图像差异
                bool success = CalculateCircleImageDifference(
                    image, circleRegion, offsetRow, offsetCol,
                    height.D, width.D, out HTuple difference);

                if (success && difference.Length > 0)
                {
                    circle.OffsetDifference = difference.D; // 记录原始差异值

                    LogService.Instance?.Info($"评估圆形#{circle.Index}清晰度:{circle.OffsetDifference}", LogSource);
                }

                circleRegion.Dispose();
                return success;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Warn($"评估圆形清晰度失败: {ex.Message}", LogSource);
                return false;
            }
        }


        /// <summary>
        /// 提取圆形ROI区域
        /// </summary>
        /// <param name="image"></param>
        /// <param name="circle"></param>
        /// <returns></returns>
        private HObject ExtractCircleRegion(HObject image, CircleInfo circle)
        {
            // 创建圆形区域
            HOperatorSet.GenCircle(out HObject circleRegion,
                circle.Row, circle.Column, circle.Radius * 0.9); // 使用90%半径，避免边缘

            // 获取区域边界框
            HOperatorSet.SmallestRectangle1(circleRegion,
                out HTuple row1, out HTuple col1,
                out HTuple row2, out HTuple col2);

            // 清理并返回
            HObject finalRegion;
            HOperatorSet.GenRectangle1(out finalRegion, row1, col1, row2, col2);

            circleRegion.Dispose();
            return finalRegion;
        }

        /// <summary>
        /// 计算圆形区域的图像差异
        /// </summary>
        /// <param name="image"></param>
        /// <param name="region"></param>
        /// <param name="offsetRow"></param>
        /// <param name="offsetCol"></param>
        /// <param name="height"></param>
        /// <param name="width"></param>
        /// <param name="difference"></param>
        /// <returns></returns>
        private bool CalculateCircleImageDifference(HObject image, HObject region,
            int offsetRow, int offsetCol, double height, double width, out HTuple difference)
        {
            difference = new HTuple(0);

            try
            {
                // 裁剪ROI区域
                HOperatorSet.ReduceDomain(image, region, out HObject imageReduced);
                HOperatorSet.CropDomain(imageReduced, out HObject roiImage);

                // 使用您提供的算法计算差异
                bool success = CalculateImageDifference(
                    roiImage, offsetRow, offsetCol,
                    (int)height, (int)width, out difference);

                // 清理资源
                imageReduced.Dispose();
                roiImage.Dispose();

                return success;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Warn($"计算圆形图像差异失败: {ex.Message}", "OffsetClarityEvaluator");
                return false;
            }
        }

        /// <summary>
        /// 图像差异计算算法
        /// </summary>
        /// <param name="ho_Image"></param>
        /// <param name="hv_OffsetRow"></param>
        /// <param name="hv_OffsetCol"></param>
        /// <param name="hv_Height"></param>
        /// <param name="hv_Width"></param>
        /// <param name="hv_Difference"></param>
        /// <returns></returns>
        private bool CalculateImageDifference(HObject ho_Image, HTuple hv_OffsetRow,
            HTuple hv_OffsetCol, HTuple hv_Height, HTuple hv_Width, out HTuple hv_Difference)
        {
            hv_Difference = new HTuple();

            try
            {
                HObject ho_TiledImage, ho_ImageConverted, ho_ImageSub, ho_ImageAbs;
                HTuple hv_Deviation = new HTuple();

                HOperatorSet.GenEmptyObj(out ho_TiledImage);
                HOperatorSet.GenEmptyObj(out ho_ImageConverted);
                HOperatorSet.GenEmptyObj(out ho_ImageSub);
                HOperatorSet.GenEmptyObj(out ho_ImageAbs);

                // 平铺图像偏移
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    ho_TiledImage.Dispose();
                    HOperatorSet.TileImagesOffset(ho_Image, out ho_TiledImage,
                        hv_OffsetRow.TupleAbs(), hv_OffsetCol.TupleAbs(),
                        0, 0, hv_Height - 1, hv_Width - 1, hv_Width, hv_Height);
                }

                // 转换为int2类型
                {
                    HObject ExpTmpOutVar_0;
                    HOperatorSet.ConvertImageType(ho_TiledImage, out ExpTmpOutVar_0, "int2");
                    ho_TiledImage.Dispose();
                    ho_TiledImage = ExpTmpOutVar_0;
                }

                // 转换原图像类型
                ho_ImageConverted.Dispose();
                HOperatorSet.ConvertImageType(ho_Image, out ho_ImageConverted, "int2");

                // 计算差异
                ho_ImageSub.Dispose();
                HOperatorSet.SubImage(ho_TiledImage, ho_ImageConverted, out ho_ImageSub, 1, 0);

                // 取绝对值
                ho_ImageAbs.Dispose();
                HOperatorSet.AbsImage(ho_ImageSub, out ho_ImageAbs);

                // 计算差异强度
                HOperatorSet.Intensity(ho_ImageAbs, ho_ImageAbs, out hv_Difference, out hv_Deviation);

                // 清理
                ho_TiledImage.Dispose();
                ho_ImageConverted.Dispose();
                ho_ImageSub.Dispose();
                ho_ImageAbs.Dispose();
                hv_Deviation.Dispose();

                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance?.Warn($"计算图像差异失败: {ex.Message}", "OffsetClarityEvaluator");
                return false;
            }
        }

        /// <summary>
        /// 九宫格图像灰度值分析 从左到右 从上到下
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public List<RegionGrayInfo> Create9GridAnalysis(HObject image)
        {
            List<RegionGrayInfo> gridInfoList = new List<RegionGrayInfo>();

            try
            {
                // 获取图像尺寸
                HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);

                int rows = 3;  // 3行
                int cols = 3;  // 3列

                // 计算每个网格的宽度和高度
                double cellWidth = width.D / cols;
                double cellHeight = height.D / rows;

                int regionIndex = 1;

                // 生成3x3网格
                for (int row = 0; row < rows; row++)
                {
                    for (int col = 0; col < cols; col++)
                    {
                        // 计算当前网格的边界
                        double row1 = row * cellHeight;
                        double col1 = col * cellWidth;
                        double row2 = (row + 1) * cellHeight - 1;
                        double col2 = (col + 1) * cellWidth - 1;

                        // 确保不超出图像边界
                        row2 = Math.Min(row2, height.D - 1);
                        col2 = Math.Min(col2, width.D - 1);

                        // 创建矩形区域
                        HOperatorSet.GenRectangle1(out HObject rectangleRegion,
                            row1, col1, row2, col2);

                        // 计算平均灰度
                        HOperatorSet.Intensity(rectangleRegion, image,
                            out HTuple meanGray, out HTuple deviation);

                        // 创建区域信息对象
                        var regionInfo = new RegionGrayInfo
                        {
                            RegionIndex = regionIndex,
                            GridRow = row + 1,
                            GridCol = col + 1,
                            Row1 = row1,
                            Col1 = col1,
                            Row2 = row2,
                            Col2 = col2,
                            MeanGrayValue = meanGray.D,
                            Deviation = deviation.D,
                            Width = col2 - col1 + 1,
                            Height = row2 - row1 + 1
                        };

                        gridInfoList.Add(regionInfo);
                        GreyscaleValue.Add(Math.Round(meanGray.D, 5));
                        LogService.Info($"row:{row} col:{col} value:{meanGray.D}", LogSource);
                        // 清理资源
                        rectangleRegion.Dispose();

                        regionIndex++;
                    }
                }

                return gridInfoList;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"创建网格分析失败: {ex.Message}");
                return gridInfoList;
            }
        }

    }
    public class RegionGrayInfo
    {
        public int RegionIndex { get; set; }
        public double Row1 { get; set; }
        public double Col1 { get; set; }
        public double Row2 { get; set; }
        public double Col2 { get; set; }
        public double MeanGrayValue { get; set; }
        public double Deviation { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
        public int GridRow { get; set; }
        public int GridCol { get; set; }
    }
    public class CircleInfo
    {
        // 原有属性...
        /// <summary>
        /// 行
        /// </summary>
        public double Row { get; set; }
        /// <summary>
        /// 列
        /// </summary>
        public double Column { get; set; }
        /// <summary>
        /// 半径
        /// </summary>
        public double Radius { get; set; }
        /// <summary>
        /// 起始角度
        /// </summary>
        public double StartPhi { get; set; }
        /// <summary>
        /// 结束角度
        /// </summary>
        public double EndPhi { get; set; }
        public int Index { get; set; }

        // 清晰度相关属性
        public double ClarityScore { get; set; }          // 清晰度综合评分（0-100）
        public string ClarityLevel { get; set; }          // 清晰度等级
        public double EdgeMeanStrength { get; set; }      // 边缘平均强度
        public double EdgeDevStrength { get; set; }       // 边缘强度标准差
        public double GradientScore { get; set; }         // 梯度评分
        public double ContrastScore { get; set; }         // 对比度评分
        public double FrequencyScore { get; set; }        // 高频分量评分

        // 清晰度评估相关属性
        public double OffsetDifference { get; set; }
        public string EvaluationMethod { get; set; }
        public double OffsetPixels { get; set; }
        public DateTime EvaluationTime { get; set; }

        // 清晰度评估时间
        public DateTime ClarityEvaluationTime { get; set; }

        // 是否清晰（根据阈值判断）
        public bool IsClear => ClarityScore >= 60;

        // 获取清晰度详细信息
        public string GetClarityDetails()
        {
            return $"清晰度: {ClarityScore:F1}分 ({ClarityLevel})\n" +
                   $"边缘强度: 均值={EdgeMeanStrength:F1}, 标准差={EdgeDevStrength:F1}\n" +
                   $"梯度评分: {GradientScore:F1}, 对比度: {ContrastScore:F1}, 高频分量: {FrequencyScore:F1}";
        }
        // 转换为Halcon的Region
        public HObject ToRegion()
        {
            HOperatorSet.GenCircle(
                out HObject circleRegion,
                Row,
                Column,
                Radius
            );
            return circleRegion;
        }
    }
    //public class CircleClarityDetector
    //{
    //    // 清晰度评估方法
    //    public void EvaluateCircleClarity(HObject image, List<CircleInfo> circles)
    //    {
    //        try
    //        {
    //            foreach (var circle in circles)
    //            {
    //                // 获取圆形的ROI区域
    //                HObject circleRegion = circle.ToRegion();

    //                // 方法1：边缘强度评估
    //                double edgeClarity = EvaluateByEdgeStrength(image, circleRegion, circle);

    //                // 方法2：灰度梯度评估
    //                double gradientClarity = EvaluateByGradient(image, circleRegion);

    //                // 方法3：对比度评估
    //                double contrastClarity = EvaluateByContrast(image, circleRegion);

    //                // 方法4：高频分量评估（清晰度）
    //                double frequencyClarity = EvaluateByFrequency(image, circleRegion);

    //                // 综合评分
    //                circle.ClarityScore = CalculateComprehensiveScore(
    //                    edgeClarity, gradientClarity, contrastClarity, frequencyClarity);

    //                // 标记清晰度等级
    //                circle.ClarityLevel = GetClarityLevel(circle.ClarityScore);

    //                // 释放资源
    //                circleRegion.Dispose();
    //            }
    //        }
    //        catch (Exception ex)
    //        {
    //            Console.WriteLine($"清晰度评估出错: {ex.Message}");
    //        }
    //    }

    //    // 方法1：基于边缘强度的清晰度评估
    //    private double EvaluateByEdgeStrength(HObject image, HObject circleRegion, CircleInfo circle)
    //    {
    //        try
    //        {
    //            // 创建环形区域（只检测边缘区域）
    //            HObject annulusRegion = CreateAnnulusRegion(circle.Row, circle.Column,
    //                circle.Radius * 0.9, circle.Radius * 1.1);

    //            // 边缘检测
    //            HOperatorSet.EdgesSubPix(image, out HObject edges, "canny", 1.0, 5, 15);

    //            // 获取环形区域内的边缘
    //            HOperatorSet.ReduceDomain(edges, annulusRegion, out HObject edgesInAnnulus);

    //            // 计算边缘强度统计
    //            HOperatorSet.GrayFeatures(edgesInAnnulus, edgesInAnnulus, "mean", out HTuple meanStrength);
    //            HOperatorSet.GrayFeatures(edgesInAnnulus, edgesInAnnulus, "deviation", out HTuple devStrength);

    //            // 综合评估：均值越高、方差越大，说明边缘越清晰
    //            double clarityScore = meanStrength.D * 0.7 + devStrength.D * 0.3;

    //            // 归一化处理
    //            clarityScore = NormalizeScore(clarityScore, 0, 255);

    //            // 记录详细数据
    //            circle.EdgeMeanStrength = meanStrength.D;
    //            circle.EdgeDevStrength = devStrength.D;

    //            // 释放资源
    //            annulusRegion.Dispose();
    //            edges.Dispose();
    //            edgesInAnnulus.Dispose();

    //            return clarityScore;
    //        }
    //        catch
    //        {
    //            return 0;
    //        }
    //    }

    //    // 创建环形区域
    //    private HObject CreateAnnulusRegion(double centerRow, double centerCol, double innerRadius, double outerRadius)
    //    {
    //        HOperatorSet.GenCircle(out HObject outerCircle, centerRow, centerCol, outerRadius);
    //        HOperatorSet.GenCircle(out HObject innerCircle, centerRow, centerCol, innerRadius);

    //        HOperatorSet.Difference(outerCircle, innerCircle, out HObject annulusRegion);

    //        outerCircle.Dispose();
    //        innerCircle.Dispose();

    //        return annulusRegion;
    //    }

    //    // 方法2：基于灰度梯度的清晰度评估
    //    private double EvaluateByGradient(HObject image, HObject circleRegion)
    //    {
    //        try
    //        {
    //            // 裁剪圆形区域
    //            HOperatorSet.ReduceDomain(image, circleRegion, out HObject circleImage);
    //            HOperatorSet.CropDomain(circleImage, out HObject croppedImage);

    //            // 计算梯度
    //            HOperatorSet.SobelAmp(croppedImage, out HObject gradient, "sum_abs", 3);

    //            // 计算梯度统计
    //            HOperatorSet.Intensity(circleRegion, gradient, out HTuple meanGradient, out HTuple devGradient);

    //            // 梯度越大，图像越清晰
    //            double clarityScore = meanGradient.D * 0.6 + devGradient.D * 0.4;

    //            // 记录数据
    //            circleRegion.GetHashCode(); // 用于关联circle对象

    //            // 释放资源
    //            circleImage.Dispose();
    //            croppedImage.Dispose();
    //            gradient.Dispose();

    //            return NormalizeScore(clarityScore, 0, 100);
    //        }
    //        catch
    //        {
    //            return 0;
    //        }
    //    }

    //    // 方法3：基于对比度的清晰度评估
    //    private double EvaluateByContrast(HObject image, HObject circleRegion)
    //    {
    //        try
    //        {
    //            // 获取圆形区域的灰度统计
    //            HOperatorSet.Intensity(circleRegion, image,
    //                out HTuple meanGray, out HTuple devGray);

    //            // 获取最小和最大灰度值
    //            HOperatorSet.MinMaxGray(circleRegion, image, 0,
    //                out HTuple minGray, out HTuple maxGray, out HTuple range);

    //            // 计算对比度指标
    //            double contrast = (maxGray.D - minGray.D) / 255.0;  // 归一化对比度
    //            double dynamicRange = devGray.D / 255.0;           // 动态范围

    //            // 综合对比度评分
    //            double clarityScore = contrast * 0.5 + dynamicRange * 0.5;

    //            return clarityScore * 100;  // 转换为百分制
    //        }
    //        catch
    //        {
    //            return 0;
    //        }
    //    }

    //    // 方法4：基于高频分量的清晰度评估（拉普拉斯算子）
    //    private double EvaluateByFrequency(HObject image, HObject circleRegion)
    //    {
    //        try
    //        {
    //            // 裁剪圆形区域
    //            HOperatorSet.ReduceDomain(image, circleRegion, out HObject circleImage);
    //            HOperatorSet.CropDomain(circleImage, out HObject croppedImage);

    //            // 拉普拉斯算子检测高频分量
    //            HOperatorSet.Laplace(croppedImage, out HObject laplace, "absolute", 3, "n_8");

    //            // 计算拉普拉斯图像的方差（方差越大越清晰）
    //            HOperatorSet.Intensity(circleRegion, laplace,
    //                out HTuple meanLaplace, out HTuple varLaplace);

    //            // Brenner清晰度算法变种
    //            double brennerScore = CalculateBrennerScore(croppedImage);

    //            // 综合评分
    //            double clarityScore = varLaplace.D * 0.7 + brennerScore * 0.3;

    //            // 释放资源
    //            circleImage.Dispose();
    //            croppedImage.Dispose();
    //            laplace.Dispose();

    //            return NormalizeScore(clarityScore, 0, 50);
    //        }
    //        catch
    //        {
    //            return 0;
    //        }
    //    }

    //    // Brenner清晰度评估算法
    //    private double CalculateBrennerScore(HObject image)
    //    {
    //        try
    //        {
    //            // 获取图像尺寸
    //            HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);

    //            // 将Halcon图像转换为byte数组进行计算
    //            HOperatorSet.GetImagePointer1(image, out HTuple pointer, out HTuple type, out HTuple imgWidth, out HTuple imgHeight);

    //            // 这里简化实现，实际需要处理图像数据
    //            // 对于Halcon，可以使用遍历像素的方式

    //            // 替代方案：使用梯度近似Brenner算法
    //            HOperatorSet.SobelAmp(image, out HObject gradient, "sum_abs", 3);
    //            HOperatorSet.Intensity(gradient, gradient, out HTuple mean, out HTuple dev);

    //            gradient.Dispose();

    //            return mean.D;
    //        }
    //        catch
    //        {
    //            return 0;
    //        }
    //    }

    //    // 综合评分计算
    //    private double CalculateComprehensiveScore(params double[] scores)
    //    {
    //        if (scores.Length == 0) return 0;

    //        // 权重分配
    //        double[] weights = { 0, 0, 0.5, 0.5 }; // 边缘强度30%，梯度20%，对比度25%，频率25%

    //        double totalScore = 0;
    //        for (int i = 0; i < Math.Min(scores.Length, weights.Length); i++)
    //        {
    //            totalScore += scores[i] * weights[i];
    //        }

    //        return totalScore;
    //    }

    //    // 归一化评分
    //    private double NormalizeScore(double score, double min, double max)
    //    {
    //        if (max - min <= 0) return 0;

    //        double normalized = (score - min) / (max - min);
    //        return Math.Max(0, Math.Min(100, normalized * 100));
    //    }

    //    // 获取清晰度等级
    //    private string GetClarityLevel(double score)
    //    {
    //        if (score >= 80) return "优秀";
    //        if (score >= 60) return "良好";
    //        if (score >= 40) return "一般";
    //        if (score >= 20) return "较差";
    //        return "模糊";
    //    }
    //}

    // 扩展CircleInfo类以包含清晰度信息

    //public class OffsetClarityEvaluator
    //{
    //    // 评估单个圆的清晰度（基于偏移差异）
    //    public bool EvaluateCircleClarity(HObject image, CircleInfo circle)
    //    {
    //        try
    //        {
    //            // 1. 提取圆形ROI区域
    //            HObject circleRegion = ExtractCircleRegion(image, circle);

    //            // 2. 计算偏移量（基于圆半径的比例）

    //            int offsetRow =2 /*(int)Math.Max(1, offsetPixels)*/;
    //            int offsetCol = 2/*(int)Math.Max(1, offsetPixels)*/;

    //            // 3. 获取ROI尺寸
    //            HOperatorSet.RegionFeatures(circleRegion, "width", out HTuple width);
    //            HOperatorSet.RegionFeatures(circleRegion, "height", out HTuple height);

    //            // 4. 计算图像差异
    //            bool success = CalculateCircleImageDifference(
    //                image, circleRegion, offsetRow, offsetCol,
    //                height.D, width.D, out HTuple difference);

    //            if (success && difference.Length > 0)
    //            {
    //                circle.OffsetDifference = difference.D; // 记录原始差异值

    //            }

    //            circleRegion.Dispose();
    //            return success;
    //        }
    //        catch (Exception ex)
    //        {
    //            LogService.Instance?.Warn($"评估圆形清晰度失败: {ex.Message}", "OffsetClarityEvaluator");
    //            return false;
    //        }
    //    }

    //    // 批量评估多个圆的清晰度
    //    public List<CircleInfo> EvaluateAllCirclesClarity(HObject image, List<CircleInfo> circles)
    //    {
    //        List<CircleInfo> evaluatedCircles = new List<CircleInfo>();

    //        foreach (var circle in circles)
    //        {
    //            try
    //            {
    //                // 评估清晰度
    //                bool success = EvaluateCircleClarity(image, circle);

    //                if (success)
    //                {
    //                    evaluatedCircles.Add(circle);

    //                    // 输出评估结果
    //                    LogClarityResult(circle);
    //                }
    //                else
    //                {
    //                    circle.ClarityScore = 0;
    //                    circle.ClarityLevel = "评估失败";
    //                }
    //            }
    //            catch (Exception ex)
    //            {
    //                LogService.Instance?.Error($"评估圆形 #{circle.Index} 清晰度时出错: {ex.Message}",
    //                    "OffsetClarityEvaluator");
    //                circle.ClarityScore = 0;
    //                circle.ClarityLevel = "评估异常";
    //            }
    //        }

    //        return evaluatedCircles;
    //    }

    //    // 提取圆形ROI区域
    //    private HObject ExtractCircleRegion(HObject image, CircleInfo circle)
    //    {
    //        // 创建圆形区域
    //        HOperatorSet.GenCircle(out HObject circleRegion,
    //            circle.Row, circle.Column, circle.Radius * 0.9); // 使用90%半径，避免边缘

    //        // 获取区域边界框
    //        HOperatorSet.SmallestRectangle1(circleRegion,
    //            out HTuple row1, out HTuple col1,
    //            out HTuple row2, out HTuple col2);

    //        // 清理并返回
    //        HObject finalRegion;
    //        HOperatorSet.GenRectangle1(out finalRegion, row1, col1, row2, col2);

    //        circleRegion.Dispose();
    //        return finalRegion;
    //    }

    //    // 计算圆形区域的图像差异
    //    private bool CalculateCircleImageDifference(HObject image, HObject region,
    //        int offsetRow, int offsetCol, double height, double width, out HTuple difference)
    //    {
    //        difference = new HTuple(0);

    //        try
    //        {
    //            // 裁剪ROI区域
    //            HOperatorSet.ReduceDomain(image, region, out HObject imageReduced);
    //            HOperatorSet.CropDomain(imageReduced, out HObject roiImage);

    //            // 使用您提供的算法计算差异
    //            bool success = CalculateImageDifference(
    //                roiImage, offsetRow, offsetCol,
    //                (int)height, (int)width, out difference);

    //            // 清理资源
    //            imageReduced.Dispose();
    //            roiImage.Dispose();

    //            return success;
    //        }
    //        catch (Exception ex)
    //        {
    //            LogService.Instance?.Warn($"计算圆形图像差异失败: {ex.Message}", "OffsetClarityEvaluator");
    //            return false;
    //        }
    //    }

    //    // 您提供的图像差异计算算法（封装）
    //    private bool CalculateImageDifference(HObject ho_Image, HTuple hv_OffsetRow,
    //        HTuple hv_OffsetCol, HTuple hv_Height, HTuple hv_Width, out HTuple hv_Difference)
    //    {
    //        hv_Difference = new HTuple();

    //        try
    //        {
    //            HObject ho_TiledImage, ho_ImageConverted, ho_ImageSub, ho_ImageAbs;
    //            HTuple hv_Deviation = new HTuple();

    //            HOperatorSet.GenEmptyObj(out ho_TiledImage);
    //            HOperatorSet.GenEmptyObj(out ho_ImageConverted);
    //            HOperatorSet.GenEmptyObj(out ho_ImageSub);
    //            HOperatorSet.GenEmptyObj(out ho_ImageAbs);

    //            // 平铺图像偏移
    //            using (HDevDisposeHelper dh = new HDevDisposeHelper())
    //            {
    //                ho_TiledImage.Dispose();
    //                HOperatorSet.TileImagesOffset(ho_Image, out ho_TiledImage,
    //                    hv_OffsetRow.TupleAbs(), hv_OffsetCol.TupleAbs(),
    //                    0, 0, hv_Height - 1, hv_Width - 1, hv_Width, hv_Height);
    //            }

    //            // 转换为int2类型
    //            {
    //                HObject ExpTmpOutVar_0;
    //                HOperatorSet.ConvertImageType(ho_TiledImage, out ExpTmpOutVar_0, "int2");
    //                ho_TiledImage.Dispose();
    //                ho_TiledImage = ExpTmpOutVar_0;
    //            }

    //            // 转换原图像类型
    //            ho_ImageConverted.Dispose();
    //            HOperatorSet.ConvertImageType(ho_Image, out ho_ImageConverted, "int2");

    //            // 计算差异
    //            ho_ImageSub.Dispose();
    //            HOperatorSet.SubImage(ho_TiledImage, ho_ImageConverted, out ho_ImageSub, 1, 0);

    //            // 取绝对值
    //            ho_ImageAbs.Dispose();
    //            HOperatorSet.AbsImage(ho_ImageSub, out ho_ImageAbs);

    //            // 计算差异强度
    //            HOperatorSet.Intensity(ho_ImageAbs, ho_ImageAbs, out hv_Difference, out hv_Deviation);

    //            // 清理
    //            ho_TiledImage.Dispose();
    //            ho_ImageConverted.Dispose();
    //            ho_ImageSub.Dispose();
    //            ho_ImageAbs.Dispose();
    //            hv_Deviation.Dispose();

    //            return true;
    //        }
    //        catch (Exception ex)
    //        {
    //            LogService.Instance?.Warn($"计算图像差异失败: {ex.Message}", "OffsetClarityEvaluator");
    //            return false;
    //        }
    //    }

    //    // 归一化清晰度评分
    //    private double NormalizeClarityScore(double rawScore)
    //    {
    //        // 根据经验值设置归一化范围
    //        double minScore = 0;
    //        double maxScore = 50; // 根据实际测试调整

    //        if (maxScore - minScore <= 0)
    //            return 0;

    //        double normalized = (rawScore - minScore) / (maxScore - minScore) * 100;
    //        return Math.Max(0, Math.Min(100, normalized));
    //    }

    //    // 获取清晰度等级
    //    private string GetClarityLevel(double score)
    //    {
    //        // 基于实际测试数据设置阈值
    //        if (score >= 15) return "极清晰";
    //        if (score >= 10) return "清晰";
    //        if (score >= 5) return "一般";
    //        if (score >= 2) return "稍模糊";
    //        return "模糊";
    //    }

    //    // 记录清晰度结果
    //    private void LogClarityResult(CircleInfo circle)
    //    {
    //        string logMessage = $"圆形 #{circle.Index}: " +
    //                           $"中心({circle.Row:F1},{circle.Column:F1}), " +
    //                           $"半径={circle.Radius:F1}, " +
    //                           $"偏移差异={circle.OffsetDifference:F3}, " +
    //                           $"清晰度={circle.ClarityScore:F1}分 ({circle.ClarityLevel})";

    //        LogService.Instance?.Info(logMessage, "ClarityEvaluation");
    //    }

    //    //// 生成清晰度报告
    //    //public string GenerateClarityReport(List<CircleInfo> circles)
    //    //{
    //    //    if (circles == null || circles.Count == 0)
    //    //        return "没有找到圆形对象";

    //    //    StringBuilder report = new StringBuilder();
    //    //    report.AppendLine("========== 圆形清晰度评估报告 ==========");
    //    //    report.AppendLine($"评估时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
    //    //    report.AppendLine($"圆形总数: {circles.Count}");

    //    //    var clearCircles = circles.Where(c => c.ClarityScore >= 60).ToList();
    //    //    report.AppendLine($"清晰圆形(≥60分): {clearCircles.Count}个");

    //    //    // 按清晰度排序
    //    //    var sortedCircles = circles.OrderByDescending(c => c.ClarityScore).ToList();

    //    //    report.AppendLine("\n各圆形清晰度详情:");
    //    //    report.AppendLine("序号 | 中心坐标 | 半径 | 偏移差异 | 清晰度 | 等级");
    //    //    report.AppendLine("----|---------|------|----------|--------|------");

    //    //    foreach (var circle in sortedCircles)
    //    //    {
    //    //        report.AppendLine($"{circle.Index,3} | " +
    //    //                        $"({circle.Row:F0},{circle.Column:F0}) | " +
    //    //                        $"{circle.Radius:F1} | " +
    //    //                        $"{circle.OffsetDifference:F3} | " +
    //    //                        $"{circle.ClarityScore:F1} | " +
    //    //                        $"{circle.ClarityLevel}");
    //    //    }

    //    //    // 统计信息
    //    //    report.AppendLine("\n统计信息:");
    //    //    report.AppendLine($"最高清晰度: {sortedCircles.First().ClarityScore:F1}分");
    //    //    report.AppendLine($"最低清晰度: {sortedCircles.Last().ClarityScore:F1}分");
    //    //    report.AppendLine($"平均清晰度: {circles.Average(c => c.ClarityScore):F1}分");

    //    //    return report.ToString();
    //    //}
    //}


}
