using HalconDotNet;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Xml.Serialization;

namespace JZNB.AOI.Algo.Structs
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct JZMat
    {
        [XmlIgnore]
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


        /// <summary>
        /// JZMat 转 HImage
        /// </summary>
        public static HImage JZMatToHImage(JZMat mat)
        {
            if (mat.RawData == IntPtr.Zero || mat.Width <= 0 || mat.Height <= 0)
                throw new ArgumentException("无效的JZMat数据");

            HImage hImage = new HImage();
            int width = mat.Width;
            int height = mat.Height;

            if (mat.Depth == 1) // 8bit灰度
            {
                byte[] pixels = new byte[width * height];
                CopyFromJZMat(mat, pixels, 1);

                // 使用GCHandle固定数组获取指针
                GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
                try
                {
                    hImage.GenImage1("byte", width, height, handle.AddrOfPinnedObject());
                }
                finally
                {
                    handle.Free();
                }
            }
            else if (mat.Depth == 2) // 16bit灰度
            {
                ushort[] pixels = new ushort[width * height];
                CopyFromJZMat16(mat, pixels);

                GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
                try
                {
                    hImage.GenImage1("uint2", width, height, handle.AddrOfPinnedObject());
                }
                finally
                {
                    handle.Free();
                }
            }
            else if (mat.Depth == 3) // RGB (BGR顺序)
            {
                byte[] allPixels = new byte[mat.Stride * height];
                Marshal.Copy(mat.RawData, allPixels, 0, allPixels.Length);

                byte[] r = new byte[width * height];
                byte[] g = new byte[width * height];
                byte[] b = new byte[width * height];

                int idx = 0;
                for (int y = 0; y < height; y++)
                {
                    int rowStart = y * mat.Stride;
                    for (int x = 0; x < width; x++)
                    {
                        int pixelStart = rowStart + x * 3;
                        // JZMat是BGR顺序
                        b[idx] = allPixels[pixelStart];
                        g[idx] = allPixels[pixelStart + 1];
                        r[idx] = allPixels[pixelStart + 2];
                        idx++;
                    }
                }

                // 使用GCHandle固定数组获取指针
                GCHandle handleR = GCHandle.Alloc(r, GCHandleType.Pinned);
                GCHandle handleG = GCHandle.Alloc(g, GCHandleType.Pinned);
                GCHandle handleB = GCHandle.Alloc(b, GCHandleType.Pinned);
                try
                {
                    hImage.GenImage3("byte", width, height,
                        handleR.AddrOfPinnedObject(),
                        handleG.AddrOfPinnedObject(),
                        handleB.AddrOfPinnedObject());
                }
                finally
                {
                    handleR.Free();
                    handleG.Free();
                    handleB.Free();
                }
            }
            else
            {
                throw new ArgumentException($"不支持的图像深度: {mat.Depth}");
            }

            return hImage;
        }

        /// <summary>
        /// 从JZMat复制数据到byte数组
        /// </summary>
        private static void CopyFromJZMat(JZMat mat, byte[] pixels, int bytesPerPixel)
        {
            int width = mat.Width;
            int height = mat.Height;
            int srcStride = mat.Stride;
            int dstStride = width * bytesPerPixel;

            if (srcStride == dstStride)
            {
                Marshal.Copy(mat.RawData, pixels, 0, pixels.Length);
            }
            else
            {
                for (int y = 0; y < height; y++)
                {
                    Marshal.Copy(
                        IntPtr.Add(mat.RawData, y * srcStride),
                        pixels, y * dstStride, dstStride);
                }
            }
        }

        /// <summary>
        /// 从JZMat复制16位数据
        /// </summary>
        private static void CopyFromJZMat16(JZMat mat, ushort[] pixels)
        {
            int width = mat.Width;
            int height = mat.Height;
            int srcStride = mat.Stride;
            int dstStride = width * 2;

            if (srcStride == dstStride)
            {
                unsafe
                {
                    fixed (ushort* dst = pixels)
                    {
                        Buffer.MemoryCopy((void*)mat.RawData, dst, pixels.Length * 2, pixels.Length * 2);
                    }
                }
            }
            else
            {
                for (int y = 0; y < height; y++)
                {
                    unsafe
                    {
                        fixed (ushort* dst = pixels)
                        {
                            Buffer.MemoryCopy(
                                (void*)IntPtr.Add(mat.RawData, y * srcStride),
                                dst + y * width,
                                width * 2, width * 2);
                        }
                    }
                }
            }
        }

    }
}
