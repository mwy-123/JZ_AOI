using HalconDotNet;
using JZNB.AOI.Algo.Model;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;

namespace JZNB.AOI.Algo
{
    public class AlgoEntry
    {
        public static string ModuleName { get; set; } = "Algo";


        /// <summary>
        /// 拼图后的路径
        /// </summary>
        public static string StitchingMapPath { get; set; } = "E:/Backup/项目/ab1项目/Algo/石峰/TieImg2D/TileImg.bmp";

        /// <summary>
        /// 拼图接口的输出图像旋转和平移信息
        /// </summary>
        public static string StitchingMapParamTuplePath { get; set; } = "E:/Backup/项目/ab1项目/Algo/石峰/TieImg2D/TileMat.tup";





        /// <summary>
        /// 多线程读取图像到排序字典 - 从字符串数组解析
        /// </summary>
        /// <param name="lines">包含图像ID和坐标信息的字符串数组，格式："imgID,colValue,rowValue"</param>
        /// <param name="directoryPath">图像文件目录路径</param>
        /// <param name="zoomSize">缩放因子</param>
        /// <returns>按DieID排序的图像字典，读取失败返回null</returns>
        private static SortedDictionary<int, HObject> ReadAllImg(string[] lines, string directoryPath, double zoomSize = 1.0)
        {
            if (lines == null || lines.Length == 0 || string.IsNullOrEmpty(directoryPath) || !Directory.Exists(directoryPath))
            {
                return null;
            }

            var lockObject = new object();
            bool hasError = false;
            // 将并发字典转换为排序字典
            var sortedImgDict = new SortedDictionary<int, HObject>();
            try
            {
                // 首先解析所有有效的图像ID
                var validImageIds = new List<int>();
                foreach (string line in lines)
                {
                    try
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        string[] parts = line.Split(',');
                        if (parts.Length == 3)
                        {
                            if (int.TryParse(parts[0].Trim(), out int imgID))
                            {
                                validImageIds.Add(imgID);
                            }
                        }
                    }
                    catch (Exception)
                    {
                        // 跳过解析失败的行，继续处理其他行
                        continue;
                    }
                }

                if (validImageIds.Count == 0)
                {
                    return null;
                }
                int cpunum = Environment.ProcessorCount;
                // 使用Parallel.ForEach进行多线程处理
                Parallel.ForEach(validImageIds, new ParallelOptions
                {
                    MaxDegreeOfParallelism = cpunum // 限制线程数为CPU核心数
                }, imageId =>
                {
                    // 如果已经出现错误，跳过后续处理
                    if (hasError) return;

                    try
                    {
                        // 构建图像文件路径
                        string imgPath = Path.Combine(directoryPath, $"{imageId}.jpg");

                        // 检查jpg文件是否存在，如果不存在则尝试bmp文件
                        if (!File.Exists(imgPath))
                        {
                            imgPath = Path.Combine(directoryPath, $"{imageId}.bmp");
                            if (!File.Exists(imgPath))
                            {
                                // 图像文件不存在，设置错误标志
                                lock (lockObject)
                                {
                                    hasError = true;
                                }
                                return;
                            }
                        }

                        // 读取和缩放图像
                        HObject img = new HObject(), zoomImg = new HObject();
                        try
                        {
                            HOperatorSet.ReadImage(out img, imgPath);

                            // 如果需要缩放且缩放因子不为1
                            if (Math.Abs(zoomSize - 1.0) > 1e-6)
                            {
                                HOperatorSet.ZoomImageFactor(img, out zoomImg, zoomSize, zoomSize, "constant");
                                lock (lockObject)
                                {
                                    sortedImgDict.Add(imageId, zoomImg.Clone());
                                }
                                zoomImg?.Dispose();
                            }

                            img?.Dispose();
                        }
                        catch (Exception)
                        {
                            // 清理资源并设置错误标志
                            img?.Dispose();
                            zoomImg?.Dispose();
                            lock (lockObject)
                            {
                                hasError = true;
                            }
                        }
                    }
                    catch (Exception)
                    {
                        lock (lockObject)
                        {
                            hasError = true;
                        }
                    }
                });
                return sortedImgDict;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// 图像拼接功能函数--40000张图须预留20G内存，在TileImgsPath同路径下会生成TileImg.bmp和TileMat.tup文件
        /// </summary>
        /// <param name="TileImgsPath">拼接文件路径，xx//PuzzlePoints.txt</param>
        /// <param name="zoomsize">缩放倍率，缩放后图像大小不能超过20000，否则return false</param>
        /// <param name="PixelEquivalent">图像像素当量</param>
        /// <param name="TileImg">拼接后图像</param>
        /// <param name="AffineMat">拼接后图像的像素坐标与机械坐标映射关系</param>
        public static bool AB1TileImgs(string TileImgsPath, double zoomsize, double PixelEquivalent, out HObject TileImg, out HTuple AffineMat)
        {
            HOperatorSet.GenEmptyObj(out TileImg);
            AffineMat = new HTuple();

            // 直接检查路径是否存在，如果不存在立即返回 false
            if (string.IsNullOrEmpty(TileImgsPath) || !File.Exists(TileImgsPath))
            {
                return false;
            }

            try
            {
                // 读取文件内容
                string[] lines = File.ReadAllLines(TileImgsPath, Encoding.UTF8);
                // 获取文件目录路径
                string directoryPath = Path.GetDirectoryName(TileImgsPath);
                SortedDictionary<int, HObject> AllImgs = new SortedDictionary<int, HObject>();
                System.Diagnostics.Stopwatch stopwatch = System.Diagnostics.Stopwatch.StartNew();
                // 按2000个为一组分割lines数组
                const int batchSize = 2000;
                int totalBatches = (int)Math.Ceiling((double)lines.Length / batchSize);

                for (int batchIndex = 0; batchIndex < totalBatches; batchIndex++)
                {
                    // 计算当前批次的起始和结束索引
                    int startIndex = batchIndex * batchSize;
                    int endIndex = Math.Min(startIndex + batchSize, lines.Length);

                    // 创建当前批次的字符串数组
                    string[] batchLines = new string[endIndex - startIndex];
                    Array.Copy(lines, startIndex, batchLines, 0, batchLines.Length);

                    try
                    {
                        // 调用ReadAllImg处理当前批次
                        SortedDictionary<int, HObject> Imagess = ReadAllImg(batchLines, directoryPath, zoomsize);

                        if (Imagess != null && Imagess.Count > 0)
                        {
                            // 将当前批次的图像添加到AllImgs中
                            foreach (var kvp in Imagess)
                            {
                                AllImgs.Add(kvp.Key, kvp.Value.Clone());
                            }
                            foreach (var kvp in Imagess)
                            {
                                kvp.Value.Dispose();
                            }
                        }
                        Imagess.Clear();
                        Imagess = null;
                        // 强制垃圾回收，释放内存
                        if ((batchIndex + 1) % 2 == 0) // 每处理2个批次进行一次垃圾回收
                        {
                            GC.Collect();
                            //GC.WaitForPendingFinalizers();
                            //GC.Collect();
                        }
                    }
                    catch (Exception ex)
                    {
                        // 清理已读取的图像并返回false
                        foreach (var kvp in AllImgs)
                        {
                            kvp.Value?.Dispose();
                        }
                        return false;
                    }
                }

                // 检查是否成功读取图像
                if (AllImgs.Count == 0)
                {
                    return false;
                }
                // 停止计时并输出总耗时
                stopwatch.Stop();
                double time = stopwatch.Elapsed.TotalSeconds;
                HObject images;
                HOperatorSet.GenEmptyObj(out images);

                //输入点位单位，mm为1000，um为1
                double divisor = 1000;

                List<double> localRow = new List<double>();
                List<double> localCol = new List<double>();

                double maxRow = -99999, maxCol = -99999;
                double minRow = 999999, minCol = 999999;
                HTuple imgW = new HTuple(), imgH = new HTuple();
                // 调整像素当量
                double pixelEquivalent = PixelEquivalent / zoomsize;
                HObject ResultBigImg;
                Dictionary<int, HObject> imgMap = new Dictionary<int, HObject>();

                HOperatorSet.GetImageSize(AllImgs[0], out imgW, out imgH);
                foreach (string line in lines)
                {
                    try
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        string[] parts = line.Split(',');
                        if (parts.Length == 3)
                        {
                            int imgID = int.Parse(parts[0].Trim());
                            double colValue = double.Parse(parts[1].Trim());
                            double rowValue = double.Parse(parts[2].Trim());

                            HOperatorSet.ConcatObj(images, AllImgs[imgID], out images);

                            localRow.Add(rowValue);
                            localCol.Add(colValue);

                            // 计算图像边界坐标
                            double minY = rowValue - (imgH.I / 2.0 * (pixelEquivalent / divisor));  // 左上Y
                            double minX = colValue - (imgW.I / 2.0 * (pixelEquivalent / divisor));  // 左上X  
                            double maxY = rowValue + (imgH.I / 2.0 * (pixelEquivalent / divisor));  // 右下Y
                            double maxX = colValue + (imgW.I / 2.0 * (pixelEquivalent / divisor));  // 右下X

                            if (maxY > maxRow) maxRow = maxY;
                            if (maxX > maxCol) maxCol = maxX;
                            if (minY < minRow) minRow = minY;
                            if (minX < minCol) minCol = minX;
                            AllImgs[imgID].Dispose();
                            // 强制垃圾回收，释放内存
                            if (imgID % 2000 == 0)
                            {
                                GC.Collect();
                            }
                        }
                    }
                    catch (Exception)
                    {
                        return false;
                    }
                }

                // 检查是否有有效的图像数据
                if (localRow.Count == 0)
                {
                    images?.Dispose();
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    return false;
                }

                // 计算拼图的总尺寸
                double imgWidth = (maxCol - minCol) * divisor / pixelEquivalent;
                double imgHeight = (maxRow - minRow) * divisor / pixelEquivalent;
                //超过20000视为异常，halconmax图像size限制
                if (imgWidth > 20000 || imgHeight > 20000)
                {
                    images?.Dispose();
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    return false;
                }

                // 准备拼图参数
                HTuple finOffsetRow = new HTuple();
                HTuple finOffsetCol = new HTuple();
                HTuple row0 = new HTuple();
                HTuple col0 = new HTuple();
                HTuple row1 = new HTuple();
                HTuple col1 = new HTuple();
                HTuple plcX = new HTuple();
                HTuple plcY = new HTuple();
                HTuple centerRow = new HTuple();
                HTuple centerCol = new HTuple();

                for (int i = 0; i < localRow.Count; i++)
                {
                    double offsetRow = (localRow[i] - (minRow + (imgH.I / 2.0 * (pixelEquivalent / divisor)))) * divisor;
                    double offsetCol = (localCol[i] - (minCol + (imgW.I / 2.0 * (pixelEquivalent / divisor)))) * divisor;

                    // 除像素当量的原因是像素当量是像素点对应的实际距离，且大图的像素分辨率要与小图一致
                    finOffsetRow = finOffsetRow.TupleConcat(offsetRow / pixelEquivalent);
                    finOffsetCol = finOffsetCol.TupleConcat(offsetCol / pixelEquivalent);

                    plcX = plcX.TupleConcat(localCol[i]);
                    plcY = plcY.TupleConcat(localRow[i]);

                    row0 = row0.TupleConcat(0);
                    col0 = col0.TupleConcat(0);
                    row1 = row1.TupleConcat(imgH.I);
                    col1 = col1.TupleConcat(imgW.I);

                    centerRow = centerRow.TupleConcat(finOffsetRow[i].D + (imgH.I / 2.0));
                    centerCol = centerCol.TupleConcat(finOffsetCol[i].D + (imgW.I / 2.0));
                }

                // 执行图像拼接
                HOperatorSet.TileImagesOffset(images, out TileImg, finOffsetRow, finOffsetCol,
                                            row0, col0, row1, col1, (int)imgWidth, (int)imgHeight);

                // 计算仿射变换矩阵
                try
                {
                    HOperatorSet.VectorToHomMat2d(centerRow, centerCol, plcY, plcX, out AffineMat);
                }
                catch (HalconException)
                {
                    // 计算变换矩阵失败，清理资源并返回 false
                    images?.Dispose();
                    TileImg?.Dispose();
                    AffineMat = new HTuple();
                    return false;
                }

                // 保存拼图结果和变换矩阵
                if (!string.IsNullOrEmpty(directoryPath))
                {
                    try
                    {
                        string tileImgPath = Path.Combine(directoryPath, "TileImg.bmp");
                        string tileMatPath = Path.Combine(directoryPath, "TileMat.tup");

                        HOperatorSet.WriteImage(TileImg, "bmp", 0, tileImgPath);
                        HOperatorSet.WriteTuple(AffineMat, tileMatPath);
                    }
                    catch (Exception)
                    {
                        // 保存失败不影响返回结果，继续执行
                    }
                }

                // 释放临时图像资源
                images?.Dispose();
                TileImg?.Dispose();
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                return true;
            }
            catch (Exception)
            {
                // 发生任何异常，清理资源并返回 false
                TileImg?.Dispose();
                AffineMat = new HTuple();
                return false;
            }
        }

        //调用Demo
        //AB1TileImgs("D:\\Project\\AB2\\x64\\Debug\\工位2\\模板图文件\\拼图\\PuzzlePoints.txt", 0.03, 0.69, out HObject TileImg, out HTuple AffineMat);


        /// <summary>
        /// 从拼的大图中获取像素位置和物理位置
        /// </summary>
        /// <param name="stitchingMapPath"></param>
        /// <param name="stitchingMapParamTuplePath"></param>
        /// <param name="map"></param>
        /// <returns></returns>
        public static bool GetStitchingInfo(string stitchingMapPath, string stitchingMapParamTuplePath, out List<MapPixelInfo> map)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            map = new List<MapPixelInfo>();
            HObject? ho_ROI_0 = null;
            HObject? ho_ImageReduced = null;
            HObject? ho_Cross = null;
            HTuple? hv_ModelID = null;
            HTuple? hv_Row = null;
            HTuple? hv_Column = null; ;
            HTuple? hv_Angle = null;
            HTuple? hv_Score = null;
            HTuple? hv_mat = null;
            HTuple? hv_phyX = null;
            HTuple? hv_phyY = null;
            try
            {
                if (!File.Exists(stitchingMapPath))
                {

                    str = Utils.TryFindResource("CannotFindMapFileStr", "Can not Find Map File");
                    LogService.Instance.Info($"{str}:{stitchingMapPath}", ModuleName);
                    return false;
                }

                if (!File.Exists(stitchingMapParamTuplePath))
                {

                    str = Utils.TryFindResource("CannotFindMapTupleFileStr", "Can not Find Map Tuple File");
                    LogService.Instance.Info($"{str}:{stitchingMapPath}", ModuleName);
                    return false;
                }

                HOperatorSet.ReadImage(out HObject ho_Tileimg, stitchingMapPath);
                using (HDevDisposeHelper dh = new HDevDisposeHelper())
                {
                    HOperatorSet.GenRectangle2(out ho_ROI_0, 120.806, 1926.5, (new HTuple(86.7034)).TupleRad()
                        , 39.7103, 41.6086);
                }

                HOperatorSet.ReduceDomain(ho_Tileimg, ho_ROI_0, out ho_ImageReduced);

                HOperatorSet.CreateShapeModel(ho_ImageReduced, "auto", -0.39, 0.79, "auto", "auto",
           "use_polarity", "auto", "auto", out hv_ModelID);

                HOperatorSet.FindShapeModel(ho_Tileimg, hv_ModelID, -0.39, 0.79, 0.5, 0, 0.5,
           "least_squares", 0, 0.1, out hv_Row, out hv_Column, out hv_Angle, out hv_Score);

                HOperatorSet.GenCrossContourXld(out ho_Cross, hv_Row, hv_Column, 60, 0.75);


                HOperatorSet.ReadTuple(stitchingMapParamTuplePath, out hv_mat);

                //HOperatorSet.AffineTransPoint2d(hv_mat, 2380, 2104, out hv_plcy, out hv_plcx);

                var rowLength = hv_Row.Length;
                var colLength = hv_Column.Length;
                if (rowLength != colLength)
                {
                    return false;
                }

                for (int i = 0; i < hv_Row.Length; i++)
                {

                    var pixX = hv_Row[i].D;
                    var pixY = hv_Column[i].D;
                    HOperatorSet.AffineTransPoint2d(hv_mat, pixX, pixY, out hv_phyX, out hv_phyY);
                    map.Add(new MapPixelInfo()
                    {
                        PixelX = pixX,
                        PixelY = pixY,
                        PhysicalX = hv_phyX.D,
                        PhysicalY = hv_phyY.D,
                    });

                }
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}");
                return true;

            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
                return false;
            }
            finally
            {
                ho_ROI_0?.Dispose();
                ho_ImageReduced?.Dispose();
                ho_Cross?.Dispose();
                hv_ModelID?.Dispose();
                hv_Row?.Dispose();
                hv_Column?.Dispose();
                hv_Angle?.Dispose();
                hv_Score?.Dispose();
                hv_mat?.Dispose();
                hv_phyX?.Dispose();
                hv_phyY?.Dispose();
            }


        }
    }
}
