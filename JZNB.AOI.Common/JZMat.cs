using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using PixelFormat = System.Drawing.Imaging.PixelFormat;

namespace JZNB.AOI.Common
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct JZMat
    {
        public IntPtr RawData { get; set; }
        public int Width { get; set; }

        public int Height { get; set; }
        /// <summary>
        /// 1 8bit ,2 16bit ,3 RGB
        /// </summary>
        public int Depth { get; set; }
        public int Stride { get; set; }

        public Bitmap ToBitmap()
        {
            if (IntPtr.Zero == RawData || Width <= 0 || Height <= 0) return null;
            PixelFormat pixel = PixelFormat.Format8bppIndexed;
            if (Depth == 2) pixel = PixelFormat.Format16bppGrayScale;
            else if (Depth == 3) pixel = PixelFormat.Format24bppRgb;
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
