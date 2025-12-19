using JZNB.AOI.Algo.Structs;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace JZNB.AOI.Algo
{
    public class ImageProcessor
    {
        // 支持的图像格式
        private static readonly string[] SupportedFormats = {
        ".tif", ".tiff", ".gif", ".bmp", ".jpg", ".jpeg",
        ".jp2", ".png", ".pcx", ".pgm", ".ppm", ".pbm", ".xwd", ".ima"
        };

        /// <summary>
        /// 获取目录中的所有图像文件
        /// </summary>
        /// <param name="directory">目录路径</param>
        /// <returns>图像文件路径列表</returns>
        public static List<string> GetImageFiles(string directory)
        {
            var imageFiles = new List<string>();

            try
            {
                if (!Directory.Exists(directory))
                {
                    Console.WriteLine($"目录不存在: {directory}");
                    return imageFiles;
                }

                // 获取所有文件
                var allFiles = Directory.GetFiles(directory);

                foreach (var file in allFiles)
                {
                    string extension = Path.GetExtension(file).ToLower();

                    if (SupportedFormats.Contains(extension))
                    {
                        imageFiles.Add(file);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取图像文件时出错: {ex.Message}");
            }

            return imageFiles;
        }

        /// <summary>
        /// 从字符串中提取数字
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <returns>提取的数字</returns>
        private static double ExtractNumber(string input)
        {
            if (double.TryParse(input, out double result))
            {
                return result;
            }
            return 0.0;
        }

        /// <summary>
        /// 读取所有图像并解析文件名
        /// </summary>
        /// <param name="imageDir">图像目录</param>
        /// <param name="arrayAllDie">输出的图像数据列表</param>
        /// <returns>成功返回0，失败返回-1</returns>
        public static int ReadAllImage(string imageDir, out List<EveryDieNoMat> arrayAllDie, out List<JZMat> arrayJZMat)
        {
            arrayAllDie = new List<EveryDieNoMat>();
            arrayJZMat = new List<JZMat>();
            // 获取图像文件列表
            List<string> imageFiles = GetImageFiles(imageDir);

            if (imageFiles.Count == 0)
            {
                Console.WriteLine($"在目录 {imageDir} 中未找到图像文件");
                return -1;
            }

            Console.WriteLine($"找到 {imageFiles.Count} 个图像文件");

            // 按文件名排序
            imageFiles.Sort();

            // 正则表达式模式
            Regex dieRowRegex = new Regex(@"dieRow_(\d+)_");
            Regex dieColRegex = new Regex(@"dieCol_(\d+)_");
            Regex siteRowRegex = new Regex(@"siteRow_(\d+)_");
            Regex siteColRegex = new Regex(@"siteCol_(\d+)_");
            Regex stageXRegex1 = new Regex(@"stageX-(-?\d*\.?\d+)_");  // stageX--格式
            Regex stageXRegex2 = new Regex(@"stageX-(-?\d*\.?\d+)_");  // stageX-格式
            Regex stageYRegex1 = new Regex(@"stageY-(-?\d*\.?\d+)");   // stageY--格式
            Regex stageYRegex2 = new Regex(@"stageY-(-?\d*\.?\d+)");   // stageY-格式

            // 处理每个图像文件
            for (int index = 0; index < imageFiles.Count; index++)
            // for (int index = 0; index < imageFiles.Count; index++)
            {
                string filePath = imageFiles[index];

                // 读取图像
                //Mat image = Cv2.ImRead(filePath, ImreadModes.Grayscale);



                //imageBitmap.Save("d:\\"+index+"output.jpg");

                //Mat imgIn = Cv2.ImRead(filePath, ImreadModes.Grayscale);
                //JZMat  jzmat;
                //Mat2JZMat(imgIn,  jzmat);
                //if (image.Empty())
                //{
                //    Console.WriteLine($"无法读取图像: {filePath}");
                //    continue;
                //}

                // 获取文件名（不含路径）
                string filename = Path.GetFileName(filePath);

                // 初始化参数
                int indexRow = 0, indexCol = 0, indexSiteRow = 0, indexSiteCol = 0;
                double indexStageX = 0.0, indexStageY = 0.0;

                // 提取dieRow
                Match match = dieRowRegex.Match(filename);
                if (match.Success && match.Groups.Count > 1)
                {
                    indexRow = (int)ExtractNumber(match.Groups[1].Value);
                }

                // 提取dieCol
                match = dieColRegex.Match(filename);
                if (match.Success && match.Groups.Count > 1)
                {
                    indexCol = (int)ExtractNumber(match.Groups[1].Value);
                }

                // 提取siteRow
                match = siteRowRegex.Match(filename);
                if (match.Success && match.Groups.Count > 1)
                {
                    indexSiteRow = (int)ExtractNumber(match.Groups[1].Value);
                }

                // 提取siteCol
                match = siteColRegex.Match(filename);
                if (match.Success && match.Groups.Count > 1)
                {
                    indexSiteCol = (int)ExtractNumber(match.Groups[1].Value);
                }

                // 提取stageX - 尝试两种格式
                match = stageXRegex1.Match(filename);
                if (match.Success && match.Groups.Count > 1)
                {
                    indexStageX = ExtractNumber(match.Groups[1].Value);
                }
                else
                {
                    match = stageXRegex2.Match(filename);
                    if (match.Success && match.Groups.Count > 1)
                    {
                        indexStageX = ExtractNumber(match.Groups[1].Value);
                    }
                }

                // 提取stageY - 尝试两种格式
                match = stageYRegex1.Match(filename);
                if (match.Success && match.Groups.Count > 1)
                {
                    indexStageY = ExtractNumber(match.Groups[1].Value);
                }
                else
                {
                    match = stageYRegex2.Match(filename);
                    if (match.Success && match.Groups.Count > 1)
                    {
                        indexStageY = ExtractNumber(match.Groups[1].Value);
                    }
                }



                //if ((indexSiteRow == 0 && indexSiteCol == 0) || (indexSiteRow == 3 && indexSiteCol == 3) )
                {
                    // 创建EveryDie结构体并添加到列表
                    EveryDieNoMat everyDie = new EveryDieNoMat
                    {
                        index = index,
                        IndexRow = indexRow,
                        IndexCol = indexCol,
                        IndexSiteRow = indexSiteRow,
                        IndexSiteCol = indexSiteCol,
                        IndexStageX = indexStageX,
                        IndexStageY = indexStageY,
                        //ImageDie = image
                    };

                    arrayAllDie.Add(everyDie);

                    Bitmap imageBitmap = new Bitmap(filePath);                    
                    JZMat image = imageBitmap.BmpConvertToMat();
                    arrayJZMat.Add(image);
                }






            }

            return 0;
        }
    }
}
