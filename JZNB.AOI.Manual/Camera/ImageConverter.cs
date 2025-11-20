using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using WindowsFormsApp1;

namespace WpfApp1
{
    public class ImageConverter
    {
        public static HImage ConvertToHImage(IntPtr imageData, LibScap.cxp_buf_info bufInfo)
        {
            try
            {
                if (bufInfo.p_base == IntPtr.Zero)
                    throw new ArgumentException("图像数据指针为空");

                // 根据格式字符串判断图像类型
                string formatStr = GetFormatString(bufInfo.format);

                if (formatStr.Contains("Mono8"))
                {
                    return ConvertMono8ToHImage(imageData, bufInfo);
                }
                else if (formatStr.Contains("Mono16"))
                {
                    return ConvertMono16ToHImage(imageData, bufInfo);
                }
                else if (formatStr.Contains("Bayer"))
                {
                    return ConvertBayerToHImage(imageData, bufInfo, formatStr);
                }
                else
                {
                    // 默认按 Mono8 处理
                    return ConvertMono8ToHImage(imageData, bufInfo);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"图像转换失败: {ex.Message}", ex);
            }
        }

        private static HImage ConvertMono8ToHImage(IntPtr imageData, LibScap.cxp_buf_info bufInfo)
        {
            HImage image = new HImage();
            image.GenImage1("byte", (int)bufInfo.width, (int)bufInfo.height, imageData);
            return image;
        }

        private static HImage ConvertMono16ToHImage(IntPtr imageData, LibScap.cxp_buf_info bufInfo)
        {
            HImage image = new HImage();
            image.GenImage1("uint2", (int)bufInfo.width, (int)bufInfo.height, imageData);
            return image;
        }

        private static HImage ConvertBayerToHImage(IntPtr imageData, LibScap.cxp_buf_info bufInfo, string formatStr)
        {
            // 先创建 Bayer 图像
            HImage bayerImage = new HImage();
            bayerImage.GenImage1("byte", (int)bufInfo.width, (int)bufInfo.height, imageData);

            // Bayer 转 RGB
            string halconBayerFormat = ConvertToHalconBayerFormat(formatStr);
            HImage colorImage = bayerImage.CfaToRgb(halconBayerFormat, "bilinear");
            bayerImage.Dispose();

            return colorImage;
        }

        private static string GetFormatString(long format)
        {
            // 根据数值格式转换为字符串描述
            switch (format)
            {
                case (long)LibScap.raw_pixelfmt_t.r_mono8:
                    return "Mono8";
                case (long)LibScap.raw_pixelfmt_t.r_mono10:
                    return "Mono10";
                case (long)LibScap.raw_pixelfmt_t.r_mono12:
                    return "Mono12";
                case (long)LibScap.raw_pixelfmt_t.r_bayer_rg8:
                    return "BayerRG8";
                case (long)LibScap.raw_pixelfmt_t.r_bayer_rg10:
                    return "BayerRG10";
                case (long)LibScap.raw_pixelfmt_t.r_bayer_rg12:
                    return "BayerRG12";
                default:
                    return "Mono8";
            }
        }

        private static string ConvertToHalconBayerFormat(string formatStr)
        {
            if (formatStr.Contains("RG")) return "bayer_rg";
            if (formatStr.Contains("GB")) return "bayer_gb";
            if (formatStr.Contains("GR")) return "bayer_gr";
            if (formatStr.Contains("BG")) return "bayer_bg";
            return "bayer_rg";
        }

        // 将 HImage 转换为 BitmapSource 用于 WPF 显示
        public static System.Windows.Media.Imaging.BitmapSource ConvertHImageToBitmapSource(HImage hImage)
        {
            try
            {
                string type;
                int width, height;
                hImage.GetImagePointer1(out type, out width, out height);

                BitmapSource bitmap;
                if (type == "byte")
                {
                    bitmap = ConvertGrayHImageToBitmap(hImage, width, height);
                }
                else
                {
                    bitmap = ConvertColorHImageToBitmap(hImage, width, height);
                }

                // 重要：冻结 BitmapSource，使其可以在其他线程使用
                if (bitmap != null && bitmap.CanFreeze)
                {
                    bitmap.Freeze();
                }

                return bitmap;
            }
            catch (Exception ex)
            {
                throw new Exception($"Bitmap 转换失败: {ex.Message}", ex);
            }
        }

        private static System.Windows.Media.Imaging.BitmapSource ConvertGrayHImageToBitmap(HImage hImage, int width, int height)
        {
            //IntPtr ptr = hImage.GetImagePointer();
            byte[] imageData = new byte[width * height];
            //Marshal.Copy(ptr, imageData, 0, imageData.Length);

            return System.Windows.Media.Imaging.BitmapSource.Create(
                width, height, 96, 96,
                System.Windows.Media.PixelFormats.Gray8,
                null,
                imageData,
                width);
        }

        private static System.Windows.Media.Imaging.BitmapSource ConvertColorHImageToBitmap(HImage hImage, int width, int height)
        {
            IntPtr ptrR, ptrG, ptrB;
            hImage.GetImagePointer3(out ptrR, out ptrG, out ptrB, out string type, out width, out height);

            byte[] pixels = new byte[width * height * 3];

            // 复制 R 通道
            byte[] rData = new byte[width * height];
            Marshal.Copy(ptrR, rData, 0, rData.Length);

            // 复制 G 通道
            byte[] gData = new byte[width * height];
            Marshal.Copy(ptrG, gData, 0, gData.Length);

            // 复制 B 通道
            byte[] bData = new byte[width * height];
            Marshal.Copy(ptrB, bData, 0, bData.Length);

            // 交错排列 RGB 数据
            for (int i = 0; i < width * height; i++)
            {
                pixels[i * 3] = bData[i];     // B
                pixels[i * 3 + 1] = gData[i]; // G
                pixels[i * 3 + 2] = rData[i]; // R
            }

            return System.Windows.Media.Imaging.BitmapSource.Create(
                width, height, 96, 96,
                System.Windows.Media.PixelFormats.Bgr24,
                null,
                pixels,
                width * 3);
        }
    }
}
