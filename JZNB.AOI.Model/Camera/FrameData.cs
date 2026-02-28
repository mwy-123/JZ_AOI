using Cognex.VisionPro;
using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using Microsoft.IdentityModel.Logging;
using OpenCvSharp;
using System;
using OcvMat = OpenCvSharp.Mat;        // OpenCvSharp 的 Mat
using EmguMat = Emgu.CV.Mat;           // Emgu CV 的 Mat
using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using System.Drawing.Imaging;

namespace JZNB.AOI.Model.Camera
{
    /// <summary>
    /// 图像帧数据（包含各种图像格式转换方法）
    /// </summary>
    public class FrameData : IDisposable
    {
        #region 基础属性

        /// <summary>
        /// 图像宽度
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// 图像高度
        /// </summary>
        public int Height { get; set; }

        /// <summary>
        /// X偏移
        /// </summary>
        public int OffsetX { get; set; }

        /// <summary>
        /// Y偏移
        /// </summary>
        public int OffsetY { get; set; }

        /// <summary>
        /// 像素格式
        /// </summary>
        public int PixelFormat { get; set; }

        /// <summary>
        /// 像素格式字符串
        /// </summary>
        public string PixelFormatString { get; set; } = string.Empty;

        /// <summary>
        /// 图像数据
        /// </summary>
        public byte[]? Data { get; set; }

        /// <summary>
        /// 数据大小
        /// </summary>
        public ulong DataSize { get; set; }

        /// <summary>
        /// 时间戳
        /// </summary>
        public ulong Timestamp { get; set; }

        /// <summary>
        /// 帧ID
        /// </summary>
        public ulong FrameId { get; set; }

        /// <summary>
        /// 相机ID
        /// </summary>
        public string CameraId { get; set; } = string.Empty;

        /// <summary>
        /// 采集时间
        /// </summary>
        public DateTime CaptureTime { get; set; } = DateTime.Now;

        #endregion

        #region 计算属性

        /// <summary>
        /// 是否有效
        /// </summary>
        public bool IsValid => Data != null && Data.Length > 0 && Width > 0 && Height > 0;

        /// <summary>
        /// 像素深度（字节数）：1=Mono8, 2=Mono16, 3=RGB24, 4=RGBA32
        /// </summary>
        public int Depth => GetDepthFromPixelFormat();

        /// <summary>
        /// 通道数
        /// </summary>
        public int Channels => GetChannelsFromPixelFormat();

        /// <summary>
        /// 每行字节数
        /// </summary>
        public int Stride => (int)Width * Depth;

        /// <summary>
        /// 是否为彩色图像
        /// </summary>
        public bool IsColor => Channels >= 3;

        /// <summary>
        /// 是否为16位深度
        /// </summary>
        public bool Is16Bit => PixelFormatString.Contains("16", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// 是否为Bayer格式
        /// </summary>
        public bool IsBayer => PixelFormatString.StartsWith("Bayer", StringComparison.OrdinalIgnoreCase);

        #endregion

        #region 转换为 JZMat

        /// <summary>
        /// 转换为 JZMat
        /// </summary>
        /// <param name="copyData">true=复制数据(安全), false=共享内存(快速但需注意生命周期)</param>
        /// <returns>JZMat 结构体，使用后需调用 Free() 释放</returns>
        public JZMat ToJZMat(bool copyData = true)
        {
            ValidateData();

            var mat = new JZMat
            {
                Width = (int)Width,
                Height = (int)Height,
                Depth = Depth,
                Stride = Stride
            };

            int dataSize = mat.Stride * mat.Height;

            if (copyData)
            {
                mat.RawData = Marshal.AllocHGlobal(dataSize);
                Marshal.Copy(Data!, 0, mat.RawData, Math.Min(Data!.Length, dataSize));
            }
            else
            {
                GCHandle handle = GCHandle.Alloc(Data, GCHandleType.Pinned);
                mat.RawData = handle.AddrOfPinnedObject();
                // 注意：零拷贝模式下需要外部管理 handle 的释放
            }

            return mat;
        }

        /// <summary>
        /// 转换为 JZMat（固定内存模式，返回句柄用于释放）
        /// </summary>
        /// <param name="handle">GC句柄，使用完成后需调用 handle.Free()</param>
        /// <returns>JZMat 结构体</returns>
        public JZMat ToJZMatPinned(out GCHandle handle)
        {
            ValidateData();

            handle = GCHandle.Alloc(Data, GCHandleType.Pinned);

            return new JZMat
            {
                Width = (int)Width,
                Height = (int)Height,
                Depth = Depth,
                Stride = Stride,
                RawData = handle.AddrOfPinnedObject()
            };
        }

        #endregion

        #region 转换为 Bitmap

        /// <summary>
        /// 转换为 System.Drawing.Bitmap
        /// </summary>
        /// <returns>Bitmap 对象，使用后需 Dispose</returns>
        public Bitmap ToBitmap()
        {
            ValidateData();

            PixelFormat pixelFormat = GetBitmapPixelFormat();
            int width = (int)Width;
            int height = (int)Height;

            var bitmap = new Bitmap(width, height, pixelFormat);
            var bmpData = bitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                pixelFormat);

            try
            {
                CopyDataToBitmap(bmpData);

                if (pixelFormat == System.Drawing.Imaging.PixelFormat.Format8bppIndexed)
                {
                    SetGrayscalePalette(bitmap);
                }
            }
            finally
            {
                bitmap.UnlockBits(bmpData);
            }

            return bitmap;
        }

        /// <summary>
        /// 快速转换为 Bitmap（使用指针操作，性能更好）
        /// </summary>
        public unsafe Bitmap ToBitmapFast()
        {
            ValidateData();

            System.Drawing.Imaging.PixelFormat pixelFormat = GetBitmapPixelFormat();
            int width = (int)Width;
            int height = (int)Height;
            int srcStride = Stride;

            var bitmap = new Bitmap(width, height, pixelFormat);
            var bmpData = bitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                pixelFormat);

            try
            {
                byte* dst = (byte*)bmpData.Scan0;
                int dstStride = bmpData.Stride;

                fixed (byte* src = Data)
                {
                    if (srcStride == dstStride)
                    {
                        Buffer.MemoryCopy(src, dst, dstStride * height, srcStride * height);
                    }
                    else
                    {
                        for (int y = 0; y < height; y++)
                        {
                            Buffer.MemoryCopy(
                                src + y * srcStride,
                                dst + y * dstStride,
                                srcStride,
                                srcStride);
                        }
                    }
                }

                if (pixelFormat == System.Drawing.Imaging.PixelFormat.Format8bppIndexed)
                {
                    SetGrayscalePalette(bitmap);
                }
            }
            finally
            {
                bitmap.UnlockBits(bmpData);
            }

            return bitmap;
        }

        #endregion

        #region 转换为 OpenCv Mat

        /// <summary>
        /// 转换为 OpenCvSharp Mat
        /// </summary>
        /// <param name="copyData">是否复制数据</param>
        /// <returns>Mat 对象，使用后需 Dispose</returns>
        public OcvMat ToMat(bool copyData = true)
        {
            ValidateData();

            MatType matType = GetMatType();
            int width = (int)Width;
            int height = (int)Height;

            if (copyData)
            {
                // 方式1：创建空 Mat 后复制数据
                var mat = new OcvMat(height, width, matType);
                Marshal.Copy(Data!, 0, mat.Data, Data!.Length);
                return mat;
            }
            else
            {
                // 方式2：使用 FromPixelData（零拷贝，但需注意数据生命周期）
                // 注意：此模式下 FrameData.Data 必须在 Mat 使用期间保持有效
                return OcvMat.FromPixelData(height, width, matType, Data!);
            }
        }

        /// <summary>
        /// 转换为 OpenCvSharp Mat（固定内存模式，返回句柄用于手动释放）
        /// </summary>
        /// <param name="handle">GC句柄，使用完成后需调用 handle.Free()</param>
        /// <returns>Mat 对象</returns>
        public OcvMat ToMatPinned(out GCHandle handle)
        {
            ValidateData();

            MatType matType = GetMatType();
            handle = GCHandle.Alloc(Data, GCHandleType.Pinned);

            return OcvMat.FromPixelData((int)Height, (int)Width, matType, handle.AddrOfPinnedObject());
        }

        /// <summary>
        /// 转换为 Mat 并进行 Bayer 解码
        /// </summary>
        /// <param name="bayerPattern">Bayer模式，默认自动检测</param>
        /// <returns>解码后的彩色 Mat</returns>
        public OcvMat ToMatWithBayerDecode(ColorConversionCodes? bayerPattern = null)
        {
            ValidateData();

            using var bayerMat = ToMat(true);
            var colorMat = new OcvMat();

            var pattern = bayerPattern ?? DetectBayerPattern();
            Cv2.CvtColor(bayerMat, colorMat, pattern);

            return colorMat;
        }

        /// <summary>
        /// 转换为 Mat 并转换颜色空间
        /// </summary>
        /// <param name="code">颜色转换代码</param>
        public OcvMat ToMatWithColorConvert(ColorConversionCodes code)
        {
            using var srcMat = ToMat(true);
            var dstMat = new OcvMat();
            Cv2.CvtColor(srcMat, dstMat, code);
            return dstMat;
        }

        #endregion

        #region 转换为 Halcon HObject/HImage

        /// <summary>
        /// 转换为 Halcon HObject
        /// </summary>
        /// <returns>HObject 图像对象，使用后需 Dispose</returns>
        public HObject ToHObject()
        {
            ValidateData();

            HObject image;
            GCHandle handle = GCHandle.Alloc(Data, GCHandleType.Pinned);

            try
            {
                IntPtr dataPtr = handle.AddrOfPinnedObject();
                int width = (int)Width;
                int height = (int)Height;

                if (Depth == 1 && Channels == 1)
                {
                    HOperatorSet.GenImage1(out image, "byte", width, height, dataPtr);
                }
                else if (Is16Bit && Channels == 1)
                {
                    HOperatorSet.GenImage1(out image, "uint2", width, height, dataPtr);
                }
                else if (Depth == 3)
                {
                    image = CreateHalconColorImage(width, height);
                }
                else if (Depth == 4)
                {
                    image = CreateHalconRgbaImage(width, height);
                }
                else
                {
                    HOperatorSet.GenImage1(out image, "byte", width, height, dataPtr);
                }
            }
            finally
            {
                handle.Free();
            }

            return image;
        }

        /// <summary>
        /// 转换为 Halcon HImage（类型化版本，更方便调用 Halcon 方法）
        /// </summary>
        public HImage ToHImage()
        {
            using HObject hobj = ToHObject();
            return new HImage(hobj);
        }

        #endregion

        #region 转换成 Cognex
        #endregion

        #region JZMat HImage 互转 

        /// <summary>
        /// HImage 转换为 JZMat
        /// </summary>
        /// <param name="hImage">源HImage</param>
        /// <param name="copyData">true=复制数据(安全), false=直接使用HImage内部指针(需注意生命周期)</param>
        /// <param name="outputBGR">彩色图像是否输出为BGR顺序，默认true(与OpenCV兼容)</param>
        /// <returns>JZMat结构体，如果copyData=true，使用后需调用Marshal.FreeHGlobal释放RawData</returns>
        public static JZMat HImageToJZMat(HImage hImage, bool copyData = true, bool outputBGR = true)
        {
            if (hImage == null)
                return new JZMat();

            try
            {
                hImage.GetImageSize(out int width, out int height);
                int channels = hImage.CountChannels();

                JZMat mat = new JZMat
                {
                    Width = width,
                    Height = height
                };

                if (channels == 1)
                {
                    // 灰度图像
                    IntPtr pointer = hImage.GetImagePointer1(out string type, out int w, out int h);

                    switch (type.ToLower())
                    {
                        case "byte":
                            mat.Depth = 1;
                            mat.Stride = width;
                            if (copyData)
                            {
                                int dataSize = width * height;
                                mat.RawData = Marshal.AllocHGlobal(dataSize);
                                unsafe
                                {
                                    Buffer.MemoryCopy((void*)pointer, (void*)mat.RawData, dataSize, dataSize);
                                }
                            }
                            else
                            {
                                mat.RawData = pointer;
                            }
                            break;

                        case "uint2":
                        case "int2":
                            mat.Depth = 2;
                            mat.Stride = width * 2;
                            if (copyData)
                            {
                                int dataSize = width * height * 2;
                                mat.RawData = Marshal.AllocHGlobal(dataSize);
                                unsafe
                                {
                                    Buffer.MemoryCopy((void*)pointer, (void*)mat.RawData, dataSize, dataSize);
                                }
                            }
                            else
                            {
                                mat.RawData = pointer;
                            }
                            break;

                        case "real":
                            // float类型，转换为16位整数
                            mat.Depth = 2;
                            mat.Stride = width * 2;
                            int pixelCount = width * height;
                            mat.RawData = Marshal.AllocHGlobal(pixelCount * 2);
                            unsafe
                            {
                                float* src = (float*)pointer;
                                ushort* dst = (ushort*)mat.RawData;
                                for (int i = 0; i < pixelCount; i++)
                                {
                                    float val = src[i];
                                    dst[i] = (ushort)Math.Clamp(val, 0, 65535);
                                }
                            }
                            break;

                        default:
                            // 默认按byte处理
                            mat.Depth = 1;
                            mat.Stride = width;
                            mat.RawData = pointer;
                            break;
                    }
                }
                else if (channels == 3)
                {
                    // 彩色图像 - Halcon存储为平面格式(R,G,B分离)，需要转换为交织格式
                    hImage.GetImagePointer3(out IntPtr ptrR, out IntPtr ptrG, out IntPtr ptrB,
                        out string type, out int w, out int h);

                    mat.Depth = 3;
                    mat.Stride = width * 3;
                    int pixelCount = width * height;
                    int dataSize = pixelCount * 3;

                    mat.RawData = Marshal.AllocHGlobal(dataSize);

                    unsafe
                    {
                        byte* dst = (byte*)mat.RawData;
                        byte* srcR = (byte*)ptrR;
                        byte* srcG = (byte*)ptrG;
                        byte* srcB = (byte*)ptrB;

                        if (outputBGR)
                        {
                            // BGR顺序（OpenCV格式）
                            for (int i = 0; i < pixelCount; i++)
                            {
                                dst[i * 3] = srcB[i];
                                dst[i * 3 + 1] = srcG[i];
                                dst[i * 3 + 2] = srcR[i];
                            }
                        }
                        else
                        {
                            // RGB顺序
                            for (int i = 0; i < pixelCount; i++)
                            {
                                dst[i * 3] = srcR[i];
                                dst[i * 3 + 1] = srcG[i];
                                dst[i * 3 + 2] = srcB[i];
                            }
                        }
                    }
                }
                else if (channels == 4)
                {
                    // RGBA图像
                    mat.Depth = 4;
                    mat.Stride = width * 4;
                    int pixelCount = width * height;
                    int dataSize = pixelCount * 4;

                    // Halcon没有直接的4通道获取，需要分别获取
                    HOperatorSet.Decompose4(hImage, out HObject ch1, out HObject ch2, out HObject ch3, out HObject ch4);

                    using (ch1) using (ch2) using (ch3) using (ch4)
                    {
                        HOperatorSet.GetImagePointer1(ch1, out HTuple ptr1, out _, out _, out _);
                        HOperatorSet.GetImagePointer1(ch2, out HTuple ptr2, out _, out _, out _);
                        HOperatorSet.GetImagePointer1(ch3, out HTuple ptr3, out _, out _, out _);
                        HOperatorSet.GetImagePointer1(ch4, out HTuple ptr4, out _, out _, out _);

                        mat.RawData = Marshal.AllocHGlobal(dataSize);

                        unsafe
                        {
                            byte* dst = (byte*)mat.RawData;
                            byte* srcR = (byte*)ptr1.IP;
                            byte* srcG = (byte*)ptr2.IP;
                            byte* srcB = (byte*)ptr3.IP;
                            byte* srcA = (byte*)ptr4.IP;

                            if (outputBGR)
                            {
                                for (int i = 0; i < pixelCount; i++)
                                {
                                    dst[i * 4] = srcB[i];
                                    dst[i * 4 + 1] = srcG[i];
                                    dst[i * 4 + 2] = srcR[i];
                                    dst[i * 4 + 3] = srcA[i];
                                }
                            }
                            else
                            {
                                for (int i = 0; i < pixelCount; i++)
                                {
                                    dst[i * 4] = srcR[i];
                                    dst[i * 4 + 1] = srcG[i];
                                    dst[i * 4 + 2] = srcB[i];
                                    dst[i * 4 + 3] = srcA[i];
                                }
                            }
                        }
                    }
                }
                else
                {
                    return new JZMat();
                }

                return mat;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"HImageToJZMat转换失败: {ex.Message}");
                return new JZMat();
            }
        }

        /// <summary>
        /// JZMat 转换为 HImage
        /// </summary>
        /// <param name="mat">源JZMat</param>
        /// <param name="isBGR">彩色图像数据是否为BGR顺序，默认true</param>
        /// <returns>HImage对象，使用后需Dispose；失败返回null</returns>
        public static HImage JZMatToHImage(JZMat mat, bool isBGR = true)
        {
            if (mat.RawData == IntPtr.Zero || mat.Width <= 0 || mat.Height <= 0)
                return null;

            try
            {
                int width = mat.Width;
                int height = mat.Height;
                int stride = mat.Stride > 0 ? mat.Stride : width * mat.Depth;

                HImage hImage = new HImage();

                switch (mat.Depth)
                {
                    case 1: // 8bit灰度
                        if (stride == width)
                        {
                            // 无padding，直接使用
                            hImage.GenImage1("byte", width, height, mat.RawData);
                        }
                        else
                        {
                            // 有padding，需要复制去除padding
                            byte[] pixels = new byte[width * height];
                            for (int y = 0; y < height; y++)
                            {
                                Marshal.Copy(IntPtr.Add(mat.RawData, y * stride), pixels, y * width, width);
                            }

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
                        break;

                    case 2: // 16bit灰度
                        if (stride == width * 2)
                        {
                            hImage.GenImage1("uint2", width, height, mat.RawData);
                        }
                        else
                        {
                            ushort[] pixels = new ushort[width * height];
                            unsafe
                            {
                                for (int y = 0; y < height; y++)
                                {
                                    fixed (ushort* dst = &pixels[y * width])
                                    {
                                        Buffer.MemoryCopy(
                                            (void*)IntPtr.Add(mat.RawData, y * stride),
                                            dst, width * 2, width * 2);
                                    }
                                }
                            }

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
                        break;

                    case 3: // RGB/BGR
                        {
                            int pixelCount = width * height;
                            byte[] r = new byte[pixelCount];
                            byte[] g = new byte[pixelCount];
                            byte[] b = new byte[pixelCount];

                            // 读取所有像素数据
                            byte[] allPixels = new byte[stride * height];
                            Marshal.Copy(mat.RawData, allPixels, 0, allPixels.Length);

                            // 分离通道
                            int idx = 0;
                            for (int y = 0; y < height; y++)
                            {
                                int rowStart = y * stride;
                                for (int x = 0; x < width; x++)
                                {
                                    int pixelStart = rowStart + x * 3;
                                    if (isBGR)
                                    {
                                        b[idx] = allPixels[pixelStart];
                                        g[idx] = allPixels[pixelStart + 1];
                                        r[idx] = allPixels[pixelStart + 2];
                                    }
                                    else
                                    {
                                        r[idx] = allPixels[pixelStart];
                                        g[idx] = allPixels[pixelStart + 1];
                                        b[idx] = allPixels[pixelStart + 2];
                                    }
                                    idx++;
                                }
                            }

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
                        break;

                    case 4: // RGBA/BGRA
                        {
                            int pixelCount = width * height;
                            byte[] r = new byte[pixelCount];
                            byte[] g = new byte[pixelCount];
                            byte[] b = new byte[pixelCount];

                            byte[] allPixels = new byte[stride * height];
                            Marshal.Copy(mat.RawData, allPixels, 0, allPixels.Length);

                            int idx = 0;
                            for (int y = 0; y < height; y++)
                            {
                                int rowStart = y * stride;
                                for (int x = 0; x < width; x++)
                                {
                                    int pixelStart = rowStart + x * 4;
                                    if (isBGR)
                                    {
                                        b[idx] = allPixels[pixelStart];
                                        g[idx] = allPixels[pixelStart + 1];
                                        r[idx] = allPixels[pixelStart + 2];
                                        // Alpha通道忽略
                                    }
                                    else
                                    {
                                        r[idx] = allPixels[pixelStart];
                                        g[idx] = allPixels[pixelStart + 1];
                                        b[idx] = allPixels[pixelStart + 2];
                                    }
                                    idx++;
                                }
                            }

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
                        break;

                    default:
                        // 未知深度，按8bit灰度处理
                        hImage.GenImage1("byte", width, height, mat.RawData);
                        break;
                }

                return hImage;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"JZMatToHImage转换失败: {ex.Message}");
                return null;
            }
        }

        #endregion

        #region 静态方法 -> HImage 与 Bitmap 互转

        /// <summary>
        /// Halcon HImage → System.Drawing.Bitmap
        /// 自动识别通道数和像素类型，选择合适的转换方式
        /// </summary>
        /// <param name="hImage">Halcon HImage 图像对象</param>
        /// <returns>System.Drawing.Bitmap，使用后需 Dispose；失败返回 null</returns>
        public static Bitmap HImageToBitmap(HImage hImage)
        {
            if (hImage == null)
            {
                LogService.Instance.Warn("HImageToBitmap: 输入 HImage 为空");
                return null;
            }

            try
            {
                // 获取图像基本信息
                hImage.GetImageSize(out int width, out int height);
                int channels = hImage.CountChannels();

                switch (channels)
                {
                    case 1:
                        return HImageGrayToBitmap(hImage, width, height);

                    case 3:
                        return HImageColorToBitmap(hImage, width, height);

                    case 4:
                        return HImageRgbaToBitmap(hImage, width, height);

                    default:
                        // 其他通道数：尝试转灰度后再处理
                        LogService.Instance.Warn($"HImageToBitmap: 不常见的通道数 {channels}，尝试转灰度处理");
                        using (HImage grayImage = hImage.Rgb1ToGray())
                        {
                            grayImage.GetImageSize(out int gw, out int gh);
                            return HImageGrayToBitmap(grayImage, gw, gh);
                        }
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"HImageToBitmap 转换失败: {ex.Message}");
                return null;
            }
        }


        /// <summary>
        /// 单通道灰度 HImage → Bitmap
        /// 支持的像素类型：
        ///   "byte"  → 8位灰度  → Format8bppIndexed  （最常见）
        ///   "uint2" → 16位灰度 → Format16bppGrayScale
        ///   "real"  → 32位浮点 → 先归一化到0~255 → Format8bppIndexed
        /// Stride 对齐问题：
        ///   Halcon:  stride = width（无填充，紧密排列）
        ///   Bitmap:  stride = 4的倍数 ≥ width（可能有填充字节）
        /// </summary>
        private static Bitmap HImageGrayToBitmap(HImage hImage, int width, int height)
        {
            // 获取像素数据指针和类型
            IntPtr pointer = hImage.GetImagePointer1(out string type, out int w, out int h);

            switch (type.ToLower())
            {
                // ─────────── 8位灰度（最常见） ───────────
                case "byte":
                    {
                        // 创建 8bpp 灰度 Bitmap
                        Bitmap bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format8bppIndexed);

                        // 设置灰度调色板（8bppIndexed 必须设置，否则显示为彩色乱图）
                        SetGrayscalePalette(bitmap);

                        // 锁定 Bitmap 内存，准备写入像素数据
                        BitmapData bmpData = bitmap.LockBits(
                            new Rectangle(0, 0, width, height),
                            ImageLockMode.WriteOnly,
                            System.Drawing.Imaging.PixelFormat.Format8bppIndexed);

                        try
                        {
                            int bmpStride = bmpData.Stride;       // Bitmap 每行字节数（4的倍数）
                            int halconStride = width;              // Halcon 每行字节数（= width）

                            if (bmpStride == halconStride)
                            {
                                // stride 相同 → 可以整块拷贝（性能最优）
                                unsafe
                                {
                                    Buffer.MemoryCopy(
                                        (void*)pointer,
                                        (void*)bmpData.Scan0,
                                        (long)bmpStride * height,
                                        (long)halconStride * height);
                                }
                            }
                            else
                            {
                                // stride 不同 → 必须逐行拷贝
                                for (int row = 0; row < height; row++)
                                {
                                    IntPtr srcRow = IntPtr.Add(pointer, row * halconStride);
                                    IntPtr dstRow = IntPtr.Add(bmpData.Scan0, row * bmpStride);

                                    unsafe
                                    {
                                        Buffer.MemoryCopy(
                                            (void*)srcRow,
                                            (void*)dstRow,
                                            halconStride,
                                            halconStride);
                                    }
                                }
                            }
                        }
                        finally
                        {
                            bitmap.UnlockBits(bmpData);
                        }

                        return bitmap;
                    }

                // ─────────── 16位灰度 ───────────
                case "uint2":
                case "int2":
                    {
                        Bitmap bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format16bppGrayScale);

                        BitmapData bmpData = bitmap.LockBits(
                            new Rectangle(0, 0, width, height),
                            ImageLockMode.WriteOnly,
                            System.Drawing.Imaging.PixelFormat.Format16bppGrayScale);

                        try
                        {
                            int bmpStride = bmpData.Stride;
                            int halconStride = width * 2;  // 每像素2字节

                            for (int row = 0; row < height; row++)
                            {
                                IntPtr srcRow = IntPtr.Add(pointer, row * halconStride);
                                IntPtr dstRow = IntPtr.Add(bmpData.Scan0, row * bmpStride);

                                unsafe
                                {
                                    Buffer.MemoryCopy(
                                        (void*)srcRow,
                                        (void*)dstRow,
                                        halconStride,
                                        halconStride);
                                }
                            }
                        }
                        finally
                        {
                            bitmap.UnlockBits(bmpData);
                        }

                        return bitmap;
                    }

                // ─────────── 32位浮点 → 归一化为8位 ───────────
                case "real":
                    {
                        int pixelCount = width * height;

                        // 先把浮点数据读出来
                        float[] floatData = new float[pixelCount];
                        Marshal.Copy(pointer, floatData, 0, pixelCount);

                        // 找最大最小值用于归一化
                        float min = float.MaxValue, max = float.MinValue;
                        for (int i = 0; i < pixelCount; i++)
                        {
                            if (floatData[i] < min) min = floatData[i];
                            if (floatData[i] > max) max = floatData[i];
                        }

                        float range = max - min;
                        if (range < float.Epsilon) range = 1.0f;  // 避免除以0

                        // 归一化到 0~255
                        byte[] byteData = new byte[pixelCount];
                        for (int i = 0; i < pixelCount; i++)
                        {
                            byteData[i] = (byte)Math.Clamp((floatData[i] - min) / range * 255.0f, 0, 255);
                        }

                        // 创建 8bpp 灰度 Bitmap
                        Bitmap bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format8bppIndexed);
                        SetGrayscalePalette(bitmap);

                        BitmapData bmpData = bitmap.LockBits(
                            new Rectangle(0, 0, width, height),
                            ImageLockMode.WriteOnly,
                            System.Drawing.Imaging.PixelFormat.Format8bppIndexed);

                        try
                        {
                            int bmpStride = bmpData.Stride;
                            for (int row = 0; row < height; row++)
                            {
                                Marshal.Copy(byteData, row * width, IntPtr.Add(bmpData.Scan0, row * bmpStride), width);
                            }
                        }
                        finally
                        {
                            bitmap.UnlockBits(bmpData);
                        }

                        return bitmap;
                    }

                default:
                    LogService.Instance.Warn($"HImageGrayToBitmap: 不支持的像素类型 '{type}'，按 byte 处理");
                    goto case "byte";
            }
        }


        /// <summary>
        /// 【私有】3通道彩色 HImage → 24bpp Bitmap
        /// 
        /// 核心转换逻辑：
        ///   Halcon 平面存储 (R平面, G平面, B平面) → Bitmap 交织存储 (B,G,R, B,G,R, ...)
        ///                                                          ↑
        ///                                                  注意：Bitmap 是 BGR 顺序！
        /// 
        ///   Halcon 内存：                         Bitmap 内存：
        ///   ptrR → [R0 R1 R2 R3 R4 ...]          Scan0 → [B0 G0 R0  B1 G1 R1  ...]
        ///   ptrG → [G0 G1 G2 G3 G4 ...]                     ↑  ↑  ↑
        ///   ptrB → [B0 B1 B2 B3 B4 ...]                  第0像素的3个字节
        /// </summary>
        private static Bitmap HImageColorToBitmap(HImage hImage, int width, int height)
        {
            // 获取三个通道的内存指针
            hImage.GetImagePointer3(
                out IntPtr ptrR, out IntPtr ptrG, out IntPtr ptrB,
                out string type, out int w, out int h);

            int pixelCount = width * height;

            // 从非托管内存拷贝三个通道的数据到托管数组
            byte[] r = new byte[pixelCount];
            byte[] g = new byte[pixelCount];
            byte[] b = new byte[pixelCount];

            Marshal.Copy(ptrR, r, 0, pixelCount);
            Marshal.Copy(ptrG, g, 0, pixelCount);
            Marshal.Copy(ptrB, b, 0, pixelCount);

            // 创建 24bpp Bitmap
            Bitmap bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);

            BitmapData bmpData = bitmap.LockBits(
                new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly,
                System.Drawing.Imaging.PixelFormat.Format24bppRgb);

            try
            {
                int bmpStride = bmpData.Stride;  // Bitmap 每行字节数（含可能的填充）

                // 逐行组装 BGR 交织数据
                byte[] rowBuffer = new byte[bmpStride];

                for (int row = 0; row < height; row++)
                {
                    int rowOffset = row * width;  // 当前行在平面数组中的起始索引

                    for (int col = 0; col < width; col++)
                    {
                        int srcIdx = rowOffset + col;    // 平面数组中的像素索引
                        int dstIdx = col * 3;             // 行缓冲区中的字节偏移

                        // Bitmap 是 BGR 顺序（不是 RGB！）
                        rowBuffer[dstIdx + 0] = b[srcIdx];  // Blue
                        rowBuffer[dstIdx + 1] = g[srcIdx];  // Green
                        rowBuffer[dstIdx + 2] = r[srcIdx];  // Red
                    }

                    // 把组装好的一行数据拷贝到 Bitmap 内存
                    Marshal.Copy(rowBuffer, 0, IntPtr.Add(bmpData.Scan0, row * bmpStride), bmpStride);
                }
            }
            finally
            {
                bitmap.UnlockBits(bmpData);
            }

            return bitmap;
        }


        /// <summary>
        /// 【私有】4通道 RGBA HImage → 32bpp Bitmap
        /// 
        ///   Halcon 4通道 → Decompose4 拆分为4个单通道 → BGRA 交织写入 Bitmap
        /// </summary>
        private static Bitmap HImageRgbaToBitmap(HImage hImage, int width, int height)
        {
            // Halcon 没有直接的 GetImagePointer4，需要先拆分通道
            HOperatorSet.Decompose4(hImage,
                out HObject ch1, out HObject ch2, out HObject ch3, out HObject ch4);

            try
            {
                int pixelCount = width * height;

                // 获取各通道指针并拷贝数据
                HOperatorSet.GetImagePointer1(ch1, out HTuple ptr1, out _, out _, out _);
                HOperatorSet.GetImagePointer1(ch2, out HTuple ptr2, out _, out _, out _);
                HOperatorSet.GetImagePointer1(ch3, out HTuple ptr3, out _, out _, out _);
                HOperatorSet.GetImagePointer1(ch4, out HTuple ptr4, out _, out _, out _);

                byte[] r = new byte[pixelCount];
                byte[] g = new byte[pixelCount];
                byte[] b = new byte[pixelCount];
                byte[] a = new byte[pixelCount];

                Marshal.Copy(ptr1.IP, r, 0, pixelCount);
                Marshal.Copy(ptr2.IP, g, 0, pixelCount);
                Marshal.Copy(ptr3.IP, b, 0, pixelCount);
                Marshal.Copy(ptr4.IP, a, 0, pixelCount);

                // 创建 32bpp ARGB Bitmap
                Bitmap bitmap = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);

                BitmapData bmpData = bitmap.LockBits(
                    new Rectangle(0, 0, width, height),
                    ImageLockMode.WriteOnly,
                    System.Drawing.Imaging.PixelFormat.Format32bppArgb);

                try
                {
                    int bmpStride = bmpData.Stride;
                    byte[] rowBuffer = new byte[bmpStride];

                    for (int row = 0; row < height; row++)
                    {
                        int rowOffset = row * width;

                        for (int col = 0; col < width; col++)
                        {
                            int srcIdx = rowOffset + col;
                            int dstIdx = col * 4;

                            // Format32bppArgb 的字节顺序：B, G, R, A
                            rowBuffer[dstIdx + 0] = b[srcIdx];  // Blue
                            rowBuffer[dstIdx + 1] = g[srcIdx];  // Green
                            rowBuffer[dstIdx + 2] = r[srcIdx];  // Red
                            rowBuffer[dstIdx + 3] = a[srcIdx];  // Alpha
                        }

                        Marshal.Copy(rowBuffer, 0, IntPtr.Add(bmpData.Scan0, row * bmpStride), bmpStride);
                    }
                }
                finally
                {
                    bitmap.UnlockBits(bmpData);
                }

                return bitmap;
            }
            finally
            {
                ch1?.Dispose();
                ch2?.Dispose();
                ch3?.Dispose();
                ch4?.Dispose();
            }
        }

        #endregion

        #region  -> HImage 与 Open CV 的 Image<Gray, byte> 转换

        /// <summary>
        /// Halcon HImage → Emgu CV Image&lt;Gray, byte&gt;
        /// 
        /// 直接内存拷贝，仅一次数据复制，适合高频调用场景
        /// 
        /// 通道处理：
        ///   - 1通道 byte → 直接拷贝（最快路径）
        ///   - 1通道 uint2/int2 → 右移8位取高字节
        ///   - 1通道 real → 自动归一化到 0~255
        ///   - 多通道 → 自动 Rgb1ToGray() 后递归处理
        /// 
        /// Stride 对齐：
        ///   Halcon:  stride = width（紧密排列，无填充）
        ///   Emgu CV: stride = 4的倍数 ≥ width（与 OpenCV Mat 一致）
        /// </summary>
        /// <param name="hImage">Halcon HImage 图像对象</param>
        /// <returns>Image&lt;Gray, byte&gt;，使用后需 Dispose；失败返回 null</returns>
        public static Image<Gray, byte> HImageToEmguGray(HImage hImage)
        {
            if (hImage == null)
            {
                LogService.Instance.Warn("HImageToEmguGray: 输入 HImage 为空");
                return null;
            }

            try
            {
                hImage.GetImageSize(out int width, out int height);
                int channels = hImage.CountChannels();

                // ── 多通道 → 先转灰度后递归 ──
                if (channels > 1)
                {
                    LogService.Instance.Info($"HImageToEmguGray: {channels}通道 → 自动转灰度");
                    using HImage grayHImage = hImage.Rgb1ToGray();
                    return HImageToEmguGray(grayHImage);
                }

                // ── 单通道处理 ──
                IntPtr pointer = hImage.GetImagePointer1(out string type, out int w, out int h);
                Image<Gray, byte> result = new Image<Gray, byte>(width, height);

                try
                {
                    int emguStride = result.Mat.Step;

                    switch (type.ToLower())
                    {
                        case "byte":
                            CopyGrayByteDirect(pointer, result.Mat.DataPointer, width, height, emguStride);
                            break;

                        case "uint2":
                        case "int2":
                            ConvertGray16To8(pointer, result.Mat.DataPointer, width, height, emguStride);
                            break;

                        case "real":
                            ConvertGrayFloatTo8(pointer, result.Mat.DataPointer, width, height, emguStride);
                            break;

                        default:
                            LogService.Instance.Warn($"HImageToEmguGray: 未知像素类型 '{type}'，按 byte 处理");
                            CopyGrayByteDirect(pointer, result.Mat.DataPointer, width, height, emguStride);
                            break;
                    }

                    return result;
                }
                catch
                {
                    result.Dispose();
                    throw;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"HImageToEmguGray 转换失败: {ex.Message}");
                return null;
            }
        }


        /// <summary>
        /// Halcon HImage → Emgu CV Image&lt;Bgr, byte&gt;
        /// 
        /// 直接内存操作，平面格式→交织格式一步完成
        /// 
        /// 内存布局转换：
        ///   Halcon 平面存储:   ptrR→[R0 R1 R2...]  ptrG→[G0 G1 G2...]  ptrB→[B0 B1 B2...]
        ///   Emgu CV 交织存储:  [B0 G0 R0 | B1 G1 R1 | B2 G2 R2 | ...]  (BGR顺序)
        /// 
        /// 通道处理：
        ///   - 1通道 → BGR（B=G=R=gray）
        ///   - 3通道 → 平面拆分后 BGR 交织组装
        ///   - 4通道 → Decompose4 取前3通道，丢弃 Alpha
        /// </summary>
        /// <param name="hImage">Halcon HImage 图像对象</param>
        /// <returns>Image&lt;Bgr, byte&gt;，使用后需 Dispose；失败返回 null</returns>
        public static Image<Bgr, byte> HImageToEmguBgr(HImage hImage)
        {
            if (hImage == null)
            {
                LogService.Instance.Warn("HImageToEmguBgr: 输入 HImage 为空");
                return null;
            }

            try
            {
                hImage.GetImageSize(out int width, out int height);
                int channels = hImage.CountChannels();

                Image<Bgr, byte> result = new Image<Bgr, byte>(width, height);

                try
                {
                    int emguStride = result.Mat.Step;

                    switch (channels)
                    {
                        case 1:
                            ConvertGrayToBgr(hImage, result.Mat.DataPointer, width, height, emguStride);
                            break;

                        case 3:
                            ConvertRgbPlanarToBgrInterleaved(hImage, result.Mat.DataPointer, width, height, emguStride);
                            break;

                        case 4:
                            ConvertRgbaPlanarToBgrInterleaved(hImage, result.Mat.DataPointer, width, height, emguStride);
                            break;

                        default:
                            LogService.Instance.Warn($"HImageToEmguBgr: 不常见的通道数 {channels}，转灰度后处理");
                            result.Dispose();
                            using (HImage grayImage = hImage.Rgb1ToGray())
                            {
                                return HImageToEmguBgr(grayImage);
                            }
                    }

                    return result;
                }
                catch
                {
                    result.Dispose();
                    throw;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"HImageToEmguBgr 转换失败: {ex.Message}");
                return null;
            }
        }


        /// <summary>
        /// Emgu CV Image&lt;Gray, byte&gt; → Halcon HImage
        /// 
        /// 直接内存拷贝，处理 Emgu CV 的 stride 对齐问题
        /// 
        /// Stride 对齐：
        ///   Emgu CV: stride = 4的倍数 ≥ width（与 OpenCV Mat 一致）
        ///   Halcon:  stride = width（紧密排列，无填充）
        ///   当两者不同时，需要逐行拷贝去除填充字节
        /// </summary>
        /// <param name="image">Emgu CV 灰度图像</param>
        /// <returns>HImage 对象，使用后需 Dispose；失败返回 null</returns>
        public static HImage EmguGrayToHImage(Image<Gray, byte> image)
        {
            if (image == null)
            {
                LogService.Instance.Warn("EmguGrayToHImage: 输入 Image<Gray, byte> 为空");
                return null;
            }

            try
            {
                int width = image.Width;
                int height = image.Height;
                int emguStride = image.Mat.Step;  // Emgu CV 每行字节数（4字节对齐）

                HImage hImage = new HImage();

                if (emguStride == width)
                {
                    // ── stride 相同：直接使用数据指针生成（Halcon 内部会拷贝） ──
                    hImage.GenImage1("byte", width, height, image.Mat.DataPointer);
                }
                else
                {
                    // ── stride 不同：需要逐行拷贝去除填充字节 ──
                    // 
                    // Emgu CV 内存布局（假设 width=5, stride=8）：
                    //   [P0 P1 P2 P3 P4 _ _ _]   ← 3个填充字节
                    //   [P5 P6 P7 P8 P9 _ _ _]
                    //   ...
                    // 
                    // Halcon 需要的布局（紧密排列）：
                    //   [P0 P1 P2 P3 P4]
                    //   [P5 P6 P7 P8 P9]
                    //   ...

                    byte[] pixels = new byte[width * height];

                    unsafe
                    {
                        byte* src = (byte*)image.Mat.DataPointer;

                        for (int row = 0; row < height; row++)
                        {
                            Marshal.Copy(
                                (IntPtr)(src + (long)row * emguStride),
                                pixels,
                                row * width,
                                width);
                        }
                    }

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

                return hImage;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"EmguGrayToHImage 转换失败: {ex.Message}");
                return null;
            }
        }


        /// <summary>
        /// Emgu CV Image&lt;Bgr, byte&gt; → Halcon HImage（3通道彩色）
        /// 
        /// 内存布局转换：
        ///   Emgu CV 交织存储 (BGR):  [B0 G0 R0 | B1 G1 R1 | B2 G2 R2 | ...]
        ///   Halcon 平面存储:          ptrR→[R0 R1 R2...]  ptrG→[G0 G1 G2...]  ptrB→[B0 B1 B2...]
        /// 
        /// 需要将 BGR 交织格式拆分为 R/G/B 三个独立平面
        /// </summary>
        /// <param name="image">Emgu CV BGR 彩色图像</param>
        /// <returns>HImage 对象（3通道），使用后需 Dispose；失败返回 null</returns>
        public static HImage EmguBgrToHImage(Image<Bgr, byte> image)
        {
            if (image == null)
            {
                LogService.Instance.Warn("EmguBgrToHImage: 输入 Image<Bgr, byte> 为空");
                return null;
            }

            try
            {
                int width = image.Width;
                int height = image.Height;
                int emguStride = image.Mat.Step;  // 每行字节数（含可能的填充）
                int pixelCount = width * height;

                // 分配三个通道的平面数组
                byte[] r = new byte[pixelCount];
                byte[] g = new byte[pixelCount];
                byte[] b = new byte[pixelCount];

                // ── 从 BGR 交织格式拆分为 R/G/B 平面 ──
                // 
                // 源数据（BGR交织，含stride填充）：
                //   Row0: [B0 G0 R0  B1 G1 R1  B2 G2 R2  _ _ _]  ← 可能有填充
                //   Row1: [B3 G3 R3  B4 G4 R4  B5 G5 R5  _ _ _]
                // 
                // 目标（三个独立平面，紧密排列）：
                //   R: [R0 R1 R2 R3 R4 R5 ...]
                //   G: [G0 G1 G2 G3 G4 G5 ...]
                //   B: [B0 B1 B2 B3 B4 B5 ...]

                unsafe
                {
                    byte* src = (byte*)image.Mat.DataPointer;
                    int idx = 0;

                    for (int row = 0; row < height; row++)
                    {
                        byte* srcRow = src + (long)row * emguStride;

                        for (int col = 0; col < width; col++)
                        {
                            int srcOffset = col * 3;

                            b[idx] = srcRow[srcOffset + 0];  // Blue
                            g[idx] = srcRow[srcOffset + 1];  // Green
                            r[idx] = srcRow[srcOffset + 2];  // Red

                            idx++;
                        }
                    }
                }

                // ── 使用 GenImage3 创建 Halcon 3通道图像 ──
                GCHandle handleR = GCHandle.Alloc(r, GCHandleType.Pinned);
                GCHandle handleG = GCHandle.Alloc(g, GCHandleType.Pinned);
                GCHandle handleB = GCHandle.Alloc(b, GCHandleType.Pinned);

                try
                {
                    HImage hImage = new HImage();
                    hImage.GenImage3("byte", width, height,
                        handleR.AddrOfPinnedObject(),
                        handleG.AddrOfPinnedObject(),
                        handleB.AddrOfPinnedObject());

                    return hImage;
                }
                finally
                {
                    handleR.Free();
                    handleG.Free();
                    handleB.Free();
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"EmguBgrToHImage 转换失败: {ex.Message}");
                return null;
            }
        }
        #endregion

        #region 私有辅助方法 - Emgu CV 转换核心


        /// <summary>
        /// 8bit灰度直接拷贝
        /// Halcon stride = width（无填充），Emgu CV stride = 4字节对齐
        /// stride 相同时整块拷贝，不同时逐行拷贝
        /// </summary>
        private static unsafe void CopyGrayByteDirect(
            IntPtr src, IntPtr dst, int width, int height, int dstStride)
        {
            int srcStride = width;

            if (srcStride == dstStride)
            {
                long totalBytes = (long)srcStride * height;
                Buffer.MemoryCopy((void*)src, (void*)dst, totalBytes, totalBytes);
            }
            else
            {
                byte* pSrc = (byte*)src;
                byte* pDst = (byte*)dst;

                for (int row = 0; row < height; row++)
                {
                    Buffer.MemoryCopy(
                        pSrc + (long)row * srcStride,
                        pDst + (long)row * dstStride,
                        srcStride, srcStride);
                }
            }
        }

        /// <summary>
        /// 16bit灰度 → 8bit
        /// 右移8位取高字节，保留最有意义的信息
        /// 例如：值 0~65535 → 0~255
        /// </summary>
        private static unsafe void ConvertGray16To8(
            IntPtr src, IntPtr dst, int width, int height, int dstStride)
        {
            ushort* pSrc = (ushort*)src;
            byte* pDst = (byte*)dst;

            for (int row = 0; row < height; row++)
            {
                ushort* srcRow = pSrc + (long)row * width;
                byte* dstRow = pDst + (long)row * dstStride;

                for (int col = 0; col < width; col++)
                {
                    dstRow[col] = (byte)(srcRow[col] >> 8);
                }
            }
        }

        /// <summary>
        /// 32bit浮点灰度 → 8bit（自动归一化）
        /// 第一遍扫描找最值，第二遍线性映射到 0~255
        /// </summary>
        private static unsafe void ConvertGrayFloatTo8(
            IntPtr src, IntPtr dst, int width, int height, int dstStride)
        {
            float* pSrc = (float*)src;
            int pixelCount = width * height;

            // 第一遍：找最值
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < pixelCount; i++)
            {
                float v = pSrc[i];
                if (v < min) min = v;
                if (v > max) max = v;
            }

            float range = max - min;
            if (range < float.Epsilon) range = 1.0f;
            float scale = 255.0f / range;

            // 第二遍：归一化写入
            byte* pDst = (byte*)dst;
            for (int row = 0; row < height; row++)
            {
                float* srcRow = pSrc + (long)row * width;
                byte* dstRow = pDst + (long)row * dstStride;

                for (int col = 0; col < width; col++)
                {
                    dstRow[col] = (byte)Math.Clamp((srcRow[col] - min) * scale, 0f, 255f);
                }
            }
        }

        /// <summary>
        /// 灰度 HImage → BGR 交织写入（B=G=R=gray）
        /// 支持 byte / uint2 / real 三种像素类型
        /// </summary>
        private static unsafe void ConvertGrayToBgr(
            HImage hImage, IntPtr dst, int width, int height, int dstStride)
        {
            IntPtr pointer = hImage.GetImagePointer1(out string type, out int w, out int h);
            string typeLower = type.ToLower();

            // ── byte 类型：直接从 Halcon 指针读取 ──
            if (typeLower == "byte")
            {
                byte* pSrc = (byte*)pointer;
                byte* pDst = (byte*)dst;

                for (int row = 0; row < height; row++)
                {
                    byte* srcRow = pSrc + (long)row * width;
                    byte* dstRow = pDst + (long)row * dstStride;

                    for (int col = 0; col < width; col++)
                    {
                        byte gray = srcRow[col];
                        int dstIdx = col * 3;
                        dstRow[dstIdx + 0] = gray; // B
                        dstRow[dstIdx + 1] = gray; // G
                        dstRow[dstIdx + 2] = gray; // R
                    }
                }
                return;
            }

            // ── 非 byte 类型：先转为 byte 数组，再写入 BGR ──
            byte[] grayBytes = new byte[width * height];

            if (typeLower == "uint2" || typeLower == "int2")
            {
                ushort* src16 = (ushort*)pointer;
                for (int i = 0; i < grayBytes.Length; i++)
                {
                    grayBytes[i] = (byte)(src16[i] >> 8);
                }
            }
            else if (typeLower == "real")
            {
                float* srcF = (float*)pointer;
                int pixelCount = grayBytes.Length;

                float min = float.MaxValue, max = float.MinValue;
                for (int i = 0; i < pixelCount; i++)
                {
                    float v = srcF[i];
                    if (v < min) min = v;
                    if (v > max) max = v;
                }

                float range = max - min;
                if (range < float.Epsilon) range = 1.0f;
                float scale = 255.0f / range;

                for (int i = 0; i < pixelCount; i++)
                {
                    grayBytes[i] = (byte)Math.Clamp((srcF[i] - min) * scale, 0f, 255f);
                }
            }
            else
            {
                // 未知类型按 byte 拷贝
                Marshal.Copy(pointer, grayBytes, 0, grayBytes.Length);
            }

            // 写入 BGR
            fixed (byte* pGray = grayBytes)
            {
                byte* pDst = (byte*)dst;

                for (int row = 0; row < height; row++)
                {
                    byte* srcRow = pGray + (long)row * width;
                    byte* dstRow = pDst + (long)row * dstStride;

                    for (int col = 0; col < width; col++)
                    {
                        byte gray = srcRow[col];
                        int dstIdx = col * 3;
                        dstRow[dstIdx + 0] = gray; // B
                        dstRow[dstIdx + 1] = gray; // G
                        dstRow[dstIdx + 2] = gray; // R
                    }
                }
            }
        }

        /// <summary>
        /// 3通道 Halcon 平面格式 → BGR 交织格式
        /// 
        /// 转换过程：
        ///   ptrR[i] → dstRow[col*3 + 2]  (R)
        ///   ptrG[i] → dstRow[col*3 + 1]  (G)
        ///   ptrB[i] → dstRow[col*3 + 0]  (B)
        /// </summary>
        private static unsafe void ConvertRgbPlanarToBgrInterleaved(
            HImage hImage, IntPtr dst, int width, int height, int dstStride)
        {
            hImage.GetImagePointer3(
                out IntPtr ptrR, out IntPtr ptrG, out IntPtr ptrB,
                out string type, out int w, out int h);

            byte* srcR = (byte*)ptrR;
            byte* srcG = (byte*)ptrG;
            byte* srcB = (byte*)ptrB;
            byte* pDst = (byte*)dst;

            for (int row = 0; row < height; row++)
            {
                long srcRowStart = (long)row * width;
                byte* dstRow = pDst + (long)row * dstStride;

                for (int col = 0; col < width; col++)
                {
                    long srcIdx = srcRowStart + col;
                    int dstIdx = col * 3;

                    dstRow[dstIdx + 0] = srcB[srcIdx]; // B
                    dstRow[dstIdx + 1] = srcG[srcIdx]; // G
                    dstRow[dstIdx + 2] = srcR[srcIdx]; // R
                }
            }
        }

        /// <summary>
        /// 4通道 Halcon → BGR 交织（丢弃 Alpha 通道）
        /// 
        /// 使用 HOperatorSet.Decompose4 拆分为4个单通道后取前3通道
        /// </summary>
        private static unsafe void ConvertRgbaPlanarToBgrInterleaved(
            HImage hImage, IntPtr dst, int width, int height, int dstStride)
        {
            HOperatorSet.Decompose4(hImage,
                out HObject ch1, out HObject ch2, out HObject ch3, out HObject ch4);

            try
            {
                HOperatorSet.GetImagePointer1(ch1, out HTuple ptr1, out _, out _, out _);
                HOperatorSet.GetImagePointer1(ch2, out HTuple ptr2, out _, out _, out _);
                HOperatorSet.GetImagePointer1(ch3, out HTuple ptr3, out _, out _, out _);

                byte* srcR = (byte*)ptr1.IP;
                byte* srcG = (byte*)ptr2.IP;
                byte* srcB = (byte*)ptr3.IP;
                byte* pDst = (byte*)dst;

                for (int row = 0; row < height; row++)
                {
                    long srcRowStart = (long)row * width;
                    byte* dstRow = pDst + (long)row * dstStride;

                    for (int col = 0; col < width; col++)
                    {
                        long srcIdx = srcRowStart + col;
                        int dstIdx = col * 3;

                        dstRow[dstIdx + 0] = srcB[srcIdx]; // B
                        dstRow[dstIdx + 1] = srcG[srcIdx]; // G
                        dstRow[dstIdx + 2] = srcR[srcIdx]; // R
                    }
                }
            }
            finally
            {
                ch1?.Dispose();
                ch2?.Dispose();
                ch3?.Dispose();
                ch4?.Dispose();
            }
        }

        #endregion

        #region 静态方法  -> 从其他格式创建 FrameData

        /// <summary>
        /// 从 JZMat 创建 FrameData
        /// </summary>
        public static FrameData FromJZMat(JZMat mat, string cameraId = "", ulong frameId = 0)
        {
            if (mat.RawData == IntPtr.Zero || mat.Width <= 0 || mat.Height <= 0)
                throw new InvalidOperationException("JZMat 无效");

            int dataSize = mat.Stride * mat.Height;
            byte[] data = new byte[dataSize];
            Marshal.Copy(mat.RawData, data, 0, dataSize);

            return new FrameData
            {
                Width = mat.Width,
                Height = mat.Height,
                Data = data,
                DataSize = (ulong)dataSize,
                PixelFormatString = GetPixelFormatStringFromDepth(mat.Depth),
                CameraId = cameraId,
                FrameId = frameId,
                CaptureTime = DateTime.Now
            };
        }

        /// <summary>
        /// 从 OpenCvSharp Mat 创建 FrameData
        /// </summary>
        public static FrameData FromMat(OcvMat mat, string cameraId = "", ulong frameId = 0)
        {
            if (mat == null || mat.Empty())
                throw new InvalidOperationException("Mat 无效");

            int dataSize = (int)(mat.Total() * mat.ElemSize());
            byte[] data = new byte[dataSize];
            Marshal.Copy(mat.Data, data, 0, dataSize);

            return new FrameData
            {
                Width = mat.Width,
                Height = mat.Height,
                Data = data,
                DataSize = (ulong)dataSize,
                PixelFormatString = GetPixelFormatStringFromMatType(mat.Type()),
                CameraId = cameraId,
                FrameId = frameId,
                CaptureTime = DateTime.Now
            };
        }

        /// <summary>
        /// 从 Bitmap 创建 FrameData
        /// </summary>
        public static FrameData FromBitmap(Bitmap bitmap, string cameraId = "", ulong frameId = 0)
        {
            if (bitmap == null)
                throw new ArgumentNullException(nameof(bitmap));

            System.Drawing.Imaging.PixelFormat pixelFormat = bitmap.PixelFormat;
            int depth = Image.GetPixelFormatSize(pixelFormat) / 8;
            int srcStride = bitmap.Width * depth;

            var bmpData = bitmap.LockBits(
                new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                ImageLockMode.ReadOnly,
                pixelFormat);

            try
            {
                byte[] data = new byte[srcStride * bitmap.Height];

                if (srcStride == bmpData.Stride)
                {
                    Marshal.Copy(bmpData.Scan0, data, 0, data.Length);
                }
                else
                {
                    for (int y = 0; y < bitmap.Height; y++)
                    {
                        Marshal.Copy(
                            bmpData.Scan0 + y * bmpData.Stride,
                            data,
                            y * srcStride,
                            srcStride);
                    }
                }

                return new FrameData
                {
                    Width = bitmap.Width,
                    Height = bitmap.Height,
                    Data = data,
                    DataSize = (ulong)data.Length,
                    PixelFormatString = GetPixelFormatStringFromBitmap(pixelFormat),
                    CameraId = cameraId,
                    FrameId = frameId,
                    CaptureTime = DateTime.Now
                };
            }
            finally
            {
                bitmap.UnlockBits(bmpData);
            }
        }

        /// <summary>
        /// 从 Halcon HObject 创建 FrameData
        /// </summary>
        public static FrameData FromHObject(HObject hImage, string cameraId = "", ulong frameId = 0)
        {
            if (hImage == null)
                throw new ArgumentNullException(nameof(hImage));

            HOperatorSet.GetImageSize(hImage, out HTuple width, out HTuple height);
            HOperatorSet.CountChannels(hImage, out HTuple channels);

            int w = width.I;
            int h = height.I;
            int ch = channels.I;

            byte[] data;

            if (ch == 1)
            {
                HOperatorSet.GetImagePointer1(hImage, out HTuple pointer, out HTuple type, out _, out _);
                int dataSize = w * h;
                data = new byte[dataSize];
                Marshal.Copy(pointer.IP, data, 0, dataSize);
            }
            else
            {
                HOperatorSet.GetImagePointer3(hImage,
                    out HTuple ptrR, out HTuple ptrG, out HTuple ptrB,
                    out HTuple type, out _, out _);

                int pixelCount = w * h;
                data = new byte[pixelCount * 3];

                byte[] r = new byte[pixelCount];
                byte[] g = new byte[pixelCount];
                byte[] b = new byte[pixelCount];

                Marshal.Copy(ptrR.IP, r, 0, pixelCount);
                Marshal.Copy(ptrG.IP, g, 0, pixelCount);
                Marshal.Copy(ptrB.IP, b, 0, pixelCount);

                for (int i = 0; i < pixelCount; i++)
                {
                    data[i * 3] = r[i];
                    data[i * 3 + 1] = g[i];
                    data[i * 3 + 2] = b[i];
                }
            }

            return new FrameData
            {
                Width = w,
                Height = h,
                Data = data,
                DataSize = (ulong)data.Length,
                PixelFormatString = ch == 1 ? "Mono8" : "RGB8",
                CameraId = cameraId,
                FrameId = frameId,
                CaptureTime = DateTime.Now
            };
        }

        #endregion

        #region 深拷贝

        /// <summary>
        /// 深拷贝
        /// </summary>
        public FrameData Clone()
        {
            var clone = new FrameData
            {
                Width = Width,
                Height = Height,
                OffsetX = OffsetX,
                OffsetY = OffsetY,
                PixelFormat = PixelFormat,
                PixelFormatString = PixelFormatString,
                DataSize = DataSize,
                Timestamp = Timestamp,
                FrameId = FrameId,
                CameraId = CameraId,
                CaptureTime = CaptureTime
            };

            if (Data != null)
            {
                clone.Data = new byte[Data.Length];
                Buffer.BlockCopy(Data, 0, clone.Data, 0, Data.Length);
            }

            return clone;
        }

        #endregion

        #region 私有辅助方法

        private void ValidateData()
        {
            if (!IsValid)
                throw new InvalidOperationException("FrameData 无效：数据为空或尺寸不正确");
        }

        private int GetDepthFromPixelFormat()
        {
            if (string.IsNullOrEmpty(PixelFormatString))
                return 1;

            return PixelFormatString.ToLower() switch
            {
                "mono8" or "gray8" or "bayer_gr8" or "bayer_rg8" or "bayer_gb8" or "bayer_bg8"
                    or "bayergr8" or "bayerrg8" or "bayergb8" or "bayerbg8" => 1,
                "mono10" or "mono12" or "mono16" => 2,
                "rgb8" or "bgr8" or "yuv422_8" => 3,
                "rgba8" or "bgra8" or "rgb10" or "rgb12" => 4,
                _ => 1
            };
        }

        private int GetChannelsFromPixelFormat()
        {
            if (string.IsNullOrEmpty(PixelFormatString))
                return 1;

            return PixelFormatString.ToLower() switch
            {
                "mono8" or "mono10" or "mono12" or "mono16" or "gray8" => 1,
                "rgb8" or "bgr8" or "yuv422_8" => 3,
                "rgba8" or "bgra8" => 4,
                var s when s.Contains("bayer") => 1,
                _ => 1
            };
        }

        private PixelFormat GetBitmapPixelFormat()
        {
            return Depth switch
            {
                1 => System.Drawing.Imaging.PixelFormat.Format8bppIndexed,
                2 => System.Drawing.Imaging.PixelFormat.Format16bppGrayScale,
                3 => System.Drawing.Imaging.PixelFormat.Format24bppRgb,
                4 => System.Drawing.Imaging.PixelFormat.Format32bppArgb,
                _ => System.Drawing.Imaging.PixelFormat.Format8bppIndexed
            };
        }

        private void CopyDataToBitmap(BitmapData bmpData)
        {
            int srcStride = Stride;
            int dstStride = bmpData.Stride;
            int height = (int)Height;

            if (srcStride == dstStride)
            {
                Marshal.Copy(Data!, 0, bmpData.Scan0, Data!.Length);
            }
            else
            {
                for (int y = 0; y < height; y++)
                {
                    Marshal.Copy(Data!, y * srcStride, bmpData.Scan0 + y * dstStride, srcStride);
                }
            }
        }

        private static void SetGrayscalePalette(Bitmap bitmap)
        {
            var palette = bitmap.Palette;
            for (int i = 0; i < 256; i++)
            {
                palette.Entries[i] = Color.FromArgb(i, i, i);
            }
            bitmap.Palette = palette;
        }

        private MatType GetMatType()
        {
            return PixelFormatString.ToLower() switch
            {
                "mono8" or "gray8" => MatType.CV_8UC1,
                "mono16" => MatType.CV_16UC1,
                "rgb8" or "bgr8" => MatType.CV_8UC3,
                "rgba8" or "bgra8" => MatType.CV_8UC4,
                var s when s.Contains("bayer") => MatType.CV_8UC1,
                _ => Depth switch
                {
                    1 => MatType.CV_8UC1,
                    2 => MatType.CV_16UC1,
                    3 => MatType.CV_8UC3,
                    4 => MatType.CV_8UC4,
                    _ => MatType.CV_8UC1
                }
            };
        }

        private ColorConversionCodes DetectBayerPattern()
        {
            return PixelFormatString.ToLower() switch
            {
                "bayer_rg8" or "bayerrg8" => ColorConversionCodes.BayerRG2BGR,
                "bayer_gr8" or "bayergr8" => ColorConversionCodes.BayerGR2BGR,
                "bayer_bg8" or "bayerbg8" => ColorConversionCodes.BayerBG2BGR,
                "bayer_gb8" or "bayergb8" => ColorConversionCodes.BayerGB2BGR,
                _ => ColorConversionCodes.BayerBG2BGR
            };
        }

        private string DetectHalconBayerType()
        {
            return PixelFormatString.ToLower() switch
            {
                "bayer_rg8" or "bayerrg8" => "rg",
                "bayer_gr8" or "bayergr8" => "gr",
                "bayer_bg8" or "bayerbg8" => "bg",
                "bayer_gb8" or "bayergb8" => "gb",
                _ => "rg"
            };
        }

        private HObject CreateHalconColorImage(int width, int height)
        {
            int pixelCount = width * height;
            byte[] r = new byte[pixelCount];
            byte[] g = new byte[pixelCount];
            byte[] b = new byte[pixelCount];

            bool isBgr = PixelFormatString.ToLower().StartsWith("bgr");

            for (int i = 0; i < pixelCount; i++)
            {
                int idx = i * 3;
                if (isBgr)
                {
                    b[i] = Data![idx];
                    g[i] = Data![idx + 1];
                    r[i] = Data![idx + 2];
                }
                else
                {
                    r[i] = Data![idx];
                    g[i] = Data![idx + 1];
                    b[i] = Data![idx + 2];
                }
            }

            GCHandle rHandle = GCHandle.Alloc(r, GCHandleType.Pinned);
            GCHandle gHandle = GCHandle.Alloc(g, GCHandleType.Pinned);
            GCHandle bHandle = GCHandle.Alloc(b, GCHandleType.Pinned);

            try
            {
                HOperatorSet.GenImage3(out HObject image, "byte",
                    width, height,
                    rHandle.AddrOfPinnedObject(),
                    gHandle.AddrOfPinnedObject(),
                    bHandle.AddrOfPinnedObject());
                return image;
            }
            finally
            {
                rHandle.Free();
                gHandle.Free();
                bHandle.Free();
            }
        }

        private HObject CreateHalconRgbaImage(int width, int height)
        {
            int pixelCount = width * height;
            byte[] r = new byte[pixelCount];
            byte[] g = new byte[pixelCount];
            byte[] b = new byte[pixelCount];

            bool isBgra = PixelFormatString.ToLower().StartsWith("bgra");

            for (int i = 0; i < pixelCount; i++)
            {
                int idx = i * 4;
                if (isBgra)
                {
                    b[i] = Data![idx];
                    g[i] = Data![idx + 1];
                    r[i] = Data![idx + 2];
                }
                else
                {
                    r[i] = Data![idx];
                    g[i] = Data![idx + 1];
                    b[i] = Data![idx + 2];
                }
            }

            GCHandle rHandle = GCHandle.Alloc(r, GCHandleType.Pinned);
            GCHandle gHandle = GCHandle.Alloc(g, GCHandleType.Pinned);
            GCHandle bHandle = GCHandle.Alloc(b, GCHandleType.Pinned);

            try
            {
                HOperatorSet.GenImage3(out HObject image, "byte",
                    width, height,
                    rHandle.AddrOfPinnedObject(),
                    gHandle.AddrOfPinnedObject(),
                    bHandle.AddrOfPinnedObject());
                return image;
            }
            finally
            {
                rHandle.Free();
                gHandle.Free();
                bHandle.Free();
            }
        }

        private static string GetPixelFormatStringFromDepth(int depth)
        {
            return depth switch
            {
                1 => "Mono8",
                2 => "Mono16",
                3 => "RGB8",
                4 => "RGBA8",
                _ => "Mono8"
            };
        }

        private static string GetPixelFormatStringFromMatType(MatType matType)
        {
            return matType.Value switch
            {
                var t when t == MatType.CV_8UC1.Value => "Mono8",
                var t when t == MatType.CV_16UC1.Value => "Mono16",
                var t when t == MatType.CV_8UC3.Value => "BGR8",
                var t when t == MatType.CV_8UC4.Value => "BGRA8",
                _ => "Mono8"
            };
        }

        private static string GetPixelFormatStringFromBitmap(PixelFormat format)
        {
            return format switch
            {
                System.Drawing.Imaging.PixelFormat.Format8bppIndexed => "Mono8",
                System.Drawing.Imaging.PixelFormat.Format16bppGrayScale => "Mono16",
                System.Drawing.Imaging.PixelFormat.Format24bppRgb => "RGB8",
                System.Drawing.Imaging.PixelFormat.Format32bppArgb => "RGBA8",
                _ => "Mono8"
            };
        }


        /// <summary>
        /// 提取像素数据
        /// </summary>
        private static byte[] ExtractPixels(byte[] data, int width, int height, int stride, int bytesPerPixel)
        {
            int dstWidth = width * bytesPerPixel;
            if (stride == dstWidth)
            {
                return data;
            }

            byte[] pixels = new byte[dstWidth * height];
            for (int y = 0; y < height; y++)
            {
                Array.Copy(data, y * stride, pixels, y * dstWidth, dstWidth);
            }
            return pixels;
        }

        /// <summary>
        /// 提取RGB通道
        /// </summary>
        private static void ExtractRGBChannels(byte[] data, int width, int height, int stride,
            byte[] r, byte[] g, byte[] b, string pixelFormatString)
        {
            bool isBGR = pixelFormatString.Contains("BGR", StringComparison.OrdinalIgnoreCase);

            int idx = 0;
            for (int y = 0; y < height; y++)
            {
                int rowStart = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int pixelStart = rowStart + x * 3;
                    if (isBGR)
                    {
                        b[idx] = data[pixelStart];
                        g[idx] = data[pixelStart + 1];
                        r[idx] = data[pixelStart + 2];
                    }
                    else
                    {
                        r[idx] = data[pixelStart];
                        g[idx] = data[pixelStart + 1];
                        b[idx] = data[pixelStart + 2];
                    }
                    idx++;
                }
            }
        }

        /// <summary>
        /// 提取RGBA通道
        /// </summary>
        private static void ExtractRGBAChannels(byte[] data, int width, int height, int stride,
            byte[] r, byte[] g, byte[] b)
        {
            int idx = 0;
            for (int y = 0; y < height; y++)
            {
                int rowStart = y * stride;
                for (int x = 0; x < width; x++)
                {
                    int pixelStart = rowStart + x * 4;
                    r[idx] = data[pixelStart];
                    g[idx] = data[pixelStart + 1];
                    b[idx] = data[pixelStart + 2];
                    idx++;
                }
            }
        }


        /// <summary>
        /// 复制byte数组到Cognex像素内存
        /// </summary>
        private static void CopyToCogPixelMemoryWithStride(byte[] pixels, ICogImage8PixelMemory pixelMemory, int width, int height)
        {
            if (pixelMemory.Stride == width)
            {
                Marshal.Copy(pixels, 0, pixelMemory.Scan0, pixels.Length);
            }
            else
            {
                for (int y = 0; y < height; y++)
                {
                    Marshal.Copy(pixels, y * width, IntPtr.Add(pixelMemory.Scan0, y * pixelMemory.Stride), width);
                }
            }
        }
        #endregion

        #region IDisposable

        private bool _disposed;

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                Data = null;
            }

            _disposed = true;
        }

        ~FrameData()
        {
            Dispose(false);
        }

        #endregion
    }
}