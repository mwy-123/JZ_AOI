using System.Drawing;
using System.Drawing.Imaging;
using PixelFormat = System.Drawing.Imaging.PixelFormat;

namespace JZNB.AOI.Common
{
    public class CrossMarker
    {
        /// <summary>
        /// 在BMP图像上绘制十字并返回System.Drawing.Bitmap
        /// </summary>
        /// <param name="filePath">BMP文件路径</param>
        /// <param name="x">十字中心X坐标</param>
        /// <param name="y">十字中心Y坐标</param>
        /// <param name="crossSize">十字大小</param>
        /// <param name="color">十字颜色</param>
        /// <returns>System.Drawing.Bitmap对象</returns>
        public static Bitmap DrawCrossOnBmp(string filePath, int x, int y, int crossSize,Color color)
        {
            // 加载原始BMP图像
            Bitmap originalBitmap = new Bitmap(filePath);

            // 创建可修改的副本（确保不修改原始图像）
            Bitmap markedBitmap = new Bitmap(originalBitmap);

            // 锁定位图以进行像素操作
            BitmapData bmpData = markedBitmap.LockBits(
                new Rectangle(0, 0, markedBitmap.Width, markedBitmap.Height),
                ImageLockMode.ReadWrite,
                markedBitmap.PixelFormat);

            try
            {
                // 获取像素数据
                int stride = bmpData.Stride;
                IntPtr scan0 = bmpData.Scan0;

                // 根据像素格式确定每像素字节数
                int bytesPerPixel = GetBytesPerPixel(markedBitmap.PixelFormat);

                // 绘制十字
                DrawCrossOnBitmapData(bmpData, x, y, crossSize, color);
            }
            finally
            {
                // 解锁位图
                markedBitmap.UnlockBits(bmpData);
            }

            originalBitmap.Dispose();
            return markedBitmap;
        }


        public static Bitmap DrawCrossesOnBmp(string filePath, int[] x, int[] y, int crossSize, Color color)
        {
            if(x.Length != y.Length)
            {
                Logging.LogService.Instance.Error("绘制十字x,y参数长度不一致");
                return null;
            }
            // 加载原始BMP图像
            Bitmap originalBitmap = new Bitmap(filePath);

            // 创建可修改的副本（确保不修改原始图像）
            Bitmap markedBitmap = new Bitmap(originalBitmap);

            // 锁定位图以进行像素操作
            BitmapData bmpData = markedBitmap.LockBits(
                new Rectangle(0, 0, markedBitmap.Width, markedBitmap.Height),
                ImageLockMode.ReadWrite,
                markedBitmap.PixelFormat);

            try
            {
                // 获取像素数据
                int stride = bmpData.Stride;
                IntPtr scan0 = bmpData.Scan0;

                // 根据像素格式确定每像素字节数
                int bytesPerPixel = GetBytesPerPixel(markedBitmap.PixelFormat);

                // 绘制十字
                for (int i = 0; i < x.Length; i++)
                {
                    DrawCrossOnBitmapData(bmpData, x[i], y[i], crossSize, color);
                }
            }
            finally
            {
                // 解锁位图
                markedBitmap.UnlockBits(bmpData);
            }

            originalBitmap.Dispose();
            return markedBitmap;
        }
        /// <summary>
        /// 直接在BitmapData上绘制十字
        /// </summary>
        private static unsafe void DrawCrossOnBitmapData(BitmapData bmpData, int x, int y, int crossSize, Color color)
        {
            int width = bmpData.Width;
            int height = bmpData.Height;
            int stride = bmpData.Stride;
            IntPtr scan0 = bmpData.Scan0;

            // 获取像素格式信息
            PixelFormat format = bmpData.PixelFormat;
            int bytesPerPixel = GetBytesPerPixel(format);

            // 计算颜色分量
            byte r = color.R;
            byte g = color.G;
            byte b = color.B;
            byte a = color.A;

            // 绘制水平线
            int startX = Math.Max(0, x - crossSize);
            int endX = Math.Min(width - 1, x + crossSize);

            for (int i = startX; i <= endX; i++)
            {
                SetPixel(scan0, stride, bytesPerPixel, i, y, r, g, b, a, format);
            }

            // 绘制垂直线
            int startY = Math.Max(0, y - crossSize);
            int endY = Math.Min(height - 1, y + crossSize);

            for (int j = startY; j <= endY; j++)
            {
                SetPixel(scan0, stride, bytesPerPixel, x, j, r, g, b, a, format);
            }
        }

        /// <summary>
        /// 设置单个像素
        /// </summary>
        private static unsafe void SetPixel(IntPtr scan0, int stride, int bytesPerPixel,
                                            int x, int y, byte r, byte g, byte b, byte a,
                                            PixelFormat format)
        {
            byte* pixel = (byte*)scan0 + (y * stride) + (x * bytesPerPixel);

            switch (format)
            {
                case PixelFormat.Format32bppArgb:
                case PixelFormat.Format32bppPArgb:
                    // BGRA顺序
                    pixel[0] = b;
                    pixel[1] = g;
                    pixel[2] = r;
                    pixel[3] = a;
                    break;

                case PixelFormat.Format24bppRgb:
                    // BGR顺序
                    pixel[0] = b;
                    pixel[1] = g;
                    pixel[2] = r;
                    break;

                case PixelFormat.Format8bppIndexed:
                    // 对于索引颜色，需要使用颜色索引
                    // 这里简化为使用灰度值
                    byte gray = (byte)((r + g + b) / 3);
                    pixel[0] = gray;
                    break;

                // 可以根据需要添加更多格式支持
                default:
                    throw new NotSupportedException($"不支持像素格式: {format}");
            }
        }

        /// <summary>
        /// 获取每像素字节数
        /// </summary>
        private static int GetBytesPerPixel(PixelFormat format)
        {
            return Image.GetPixelFormatSize(format) / 8;
        }
    }
}
