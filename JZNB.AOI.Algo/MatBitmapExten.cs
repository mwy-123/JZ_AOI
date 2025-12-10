using JZNB.AOI.Algo.Structs;
using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace JZNB.AOI.Algo
{
    public static class MatBitmapExten
    {
        public static Bitmap MatToBmp(this JZMat mat)
        {
            Bitmap bmp = new Bitmap(mat.Width, mat.Height, PixelFormat.Format8bppIndexed);
            BitmapData bmpData = bmp.LockBits(new Rectangle(0, 0, mat.Width, mat.Height), ImageLockMode.WriteOnly, bmp.PixelFormat);
            IntPtr ptrBmp = bmpData.Scan0;
            ColorPalette colorPalette = bmp.Palette;
            for (int j = 0; j < 256; j++)
            {
                colorPalette.Entries[j] = System.Drawing.Color.FromArgb(j, j, j);
            }
            long length = bmpData.Stride * mat.Height;
            unsafe
            {
                if (bmpData.Stride == bmpData.Width)
                    Buffer.MemoryCopy((void*)mat.RawData, (void*)ptrBmp, length, length);
                else
                {
                    long source = mat.RawData.ToInt64();
                    long dist = ptrBmp.ToInt64();
                    for (int i = 0; i < mat.Height; i++)
                    {
                        IntPtr tempsour = new IntPtr(source + i * bmpData.Width);
                        IntPtr temptarg = new IntPtr(dist + i * bmpData.Stride);
                        Buffer.MemoryCopy((void*)(tempsour), (void*)(temptarg), mat.Width, mat.Width);
                    }
                }
            }
            bmp.UnlockBits(bmpData);
            return bmp;
        }

        public static JZMat BmpConvertToMat(this Bitmap bmp)
        {
            BitmapData bmpData = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadWrite, bmp.PixelFormat);
            IntPtr ptrBmp = bmpData.Scan0;
            JZMat mat = new JZMat { Width = bmpData.Width, Height = bmp.Height, Stride = bmpData.Stride };
            int depth = 1;
            if (bmp.PixelFormat == PixelFormat.Format16bppGrayScale) depth = 2;
            else if (bmp.PixelFormat == PixelFormat.Format24bppRgb) depth = 3;
            mat.RawData = ptrBmp;
            bmp.UnlockBits(bmpData);
            if (bmp.PixelFormat == PixelFormat.Format16bppGrayScale) depth = 2;
            mat.Depth = depth;
            return mat;
        }
    }
}
