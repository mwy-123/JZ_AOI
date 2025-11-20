using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JZNB.AOI.Camera.Models
{
    /// <summary>
    /// 封装相机采集的图像数据及元信息
    /// </summary>
    public class ImageData
    {
        /// <summary>
        /// 原始像素数据（如Bayer格式、RGB格式的字节数组）
        /// </summary>
        public byte[] ? RawData { get; set; }

        /// <summary>
        /// 图像宽度（像素）
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// 图像高度（像素）
        /// </summary>
        public int Height { get; set; }

        /// <summary>
        /// 像素格式（如Mono8、RGB24、BayerRG8等）
        /// </summary>
        public System.Windows.Media.PixelFormat PixelFormat { get; set; }

        public int Stride { get; set; }

        public int RowPitch { get; set; }

        public string BufferType { get; set; } = string.Empty;

        /// <summary>
        /// 图像采集时间戳（毫秒级或微秒级）
        /// </summary>
        public long Timestamp { get; set; }

        /// <summary>
        /// 帧号（连续采集时的序号，用于判断丢帧）
        /// </summary>
        public ulong FrameNumber { get; set; }

        public BitmapSource ToBitmapSource()
        {
            if (RawData == null || Width <= 0 || Height <= 0) throw new InvalidOperationException();
            var pf = PixelFormat;
            int bpp = pf.BitsPerPixel / 8;
            int stride = Stride > 0 ? Stride : Width * bpp;
            var wb = new WriteableBitmap(Width, Height, 96, 96, pf, null);
            wb.WritePixels(new Int32Rect(0, 0, Width, Height), RawData, stride, 0);
            return wb;
        }
    }
}
