using System;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Imaging;
using sPixelFormat = System.Drawing.Imaging.PixelFormat;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// 传给Opencv的图像信息
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct JZMat:IDisposable
    {
        /// <summary>
        /// buffer的指针
        /// </summary>
        public IntPtr RawData { get; set; }
        /// <summary>
        /// 图像宽度
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// 图像的高度
        /// </summary>
        public int Height { get; set; }
        /// <summary>
        /// 1 8bit ,2 16bit ,3 RGB
        /// </summary>
        public int Depth { get; set; }

        /// <summary>
        /// 图像的跨度
        /// </summary>
        public int Stride { get; set; }

        public void Dispose()
        {
            if (IntPtr.Zero != RawData)
            {
                Marshal.FreeHGlobal(RawData);
                RawData = IntPtr.Zero;
            }
        }
        public bool IsEmpty()
        {
            return IntPtr.Zero == RawData || Width <= 0 || Height <= 0;
        }
        /// <summary>
        /// 转换成Bitmap
        /// </summary>
        /// <returns></returns>
        public Bitmap ToBitmap()
        {
            if (IntPtr.Zero == RawData|| Width<=0||Height<=0) return null;
            sPixelFormat pixel = sPixelFormat.Format8bppIndexed;
            if (Depth == 2) pixel = sPixelFormat.Format16bppGrayScale;
            else if (Depth == 3) pixel = sPixelFormat.Format24bppRgb;
            Bitmap bmp = new Bitmap(Width, Height, pixel);
            BitmapData bmpData = bmp.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.WriteOnly, bmp.PixelFormat);
            IntPtr ptrBmp = bmpData.Scan0;
            long length = bmpData.Stride * Height;
            unsafe
            {
                if (Depth == 1)
                {
                    ColorPalette colorPalette = bmp.Palette;
                    for (int j = 0; j < 256; j++)
                    {
                        colorPalette.Entries[j] = System.Drawing.Color.FromArgb(j, j, j);
                    }
                    bmp.Palette = colorPalette;
                }

                if (bmpData.Stride == Width * Depth)
                    Buffer.MemoryCopy((void*)RawData, (void*)ptrBmp, length, length);
                else
                {
                    long source = RawData.ToInt64();
                    long dist = ptrBmp.ToInt64();
                    long tempWidth = Width * Depth;
                    for (int i = 0; i < Height; i++)
                    {
                        IntPtr tempsour = new IntPtr(source + i * tempWidth);
                        IntPtr temptarg = new IntPtr(dist + i * bmpData.Stride);
                        Buffer.MemoryCopy((void*)(tempsour), (void*)(temptarg), tempWidth, tempWidth);
                    }
                }
            }
            bmp.UnlockBits(bmpData);
            return bmp;
        }

        public Bitmap ToBitmapWithPtr()
        {
            if (IntPtr.Zero == RawData || Width <= 0 || Height <= 0) return null;
            sPixelFormat pixel = sPixelFormat.Format8bppIndexed;
            if (Depth == 2) pixel = sPixelFormat.Format16bppGrayScale;
            else if (Depth == 3) pixel = sPixelFormat.Format24bppRgb;
            Bitmap bmp = new Bitmap(Width, Height,Stride, pixel, RawData);
            return bmp;
        }



    }

    public static class JZMatExtensions
    {
        // 扩展方法必须是静态的
        // this 关键字表示这是 Person 类的扩展方法
        public static JZMat LoadImageByFile(this JZMat jzMat, string path)
        {
            JZMat mat = new JZMat();

            return mat;
        }

    }
}
