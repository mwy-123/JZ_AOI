using Cognex.VisionPro;
using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using Microsoft.IdentityModel.Logging;
using OpenCvSharp;
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows;
using PixelFormat = System.Drawing.Imaging.PixelFormat;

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
        /// 拍照的当前Die位置信息
        /// </summary>
        public DieLocaInfo DieLocaInfo { get; set; }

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

            System.Drawing.Imaging.PixelFormat pixelFormat = GetBitmapPixelFormat();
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

        #region 转换为 OpenCvSharp Mat

        /// <summary>
        /// 转换为 OpenCvSharp Mat
        /// </summary>
        /// <param name="copyData">是否复制数据</param>
        /// <returns>Mat 对象，使用后需 Dispose</returns>
        public Mat ToMat(bool copyData = true)
        {
            ValidateData();

            MatType matType = GetMatType();
            int width = (int)Width;
            int height = (int)Height;

            if (copyData)
            {
                // 方式1：创建空 Mat 后复制数据
                var mat = new Mat(height, width, matType);
                Marshal.Copy(Data!, 0, mat.Data, Data!.Length);
                return mat;
            }
            else
            {
                // 方式2：使用 FromPixelData（零拷贝，但需注意数据生命周期）
                // 注意：此模式下 FrameData.Data 必须在 Mat 使用期间保持有效
                return Mat.FromPixelData(height, width, matType, Data!);
            }
        }

        /// <summary>
        /// 转换为 OpenCvSharp Mat（固定内存模式，返回句柄用于手动释放）
        /// </summary>
        /// <param name="handle">GC句柄，使用完成后需调用 handle.Free()</param>
        /// <returns>Mat 对象</returns>
        public Mat ToMatPinned(out GCHandle handle)
        {
            ValidateData();

            MatType matType = GetMatType();
            handle = GCHandle.Alloc(Data, GCHandleType.Pinned);

            return Mat.FromPixelData((int)Height, (int)Width, matType, handle.AddrOfPinnedObject());
        }

        /// <summary>
        /// 转换为 Mat 并进行 Bayer 解码
        /// </summary>
        /// <param name="bayerPattern">Bayer模式，默认自动检测</param>
        /// <returns>解码后的彩色 Mat</returns>
        public Mat ToMatWithBayerDecode(ColorConversionCodes? bayerPattern = null)
        {
            ValidateData();

            using var bayerMat = ToMat(true);
            var colorMat = new Mat();

            var pattern = bayerPattern ?? DetectBayerPattern();
            Cv2.CvtColor(bayerMat, colorMat, pattern);

            return colorMat;
        }

        /// <summary>
        /// 转换为 Mat 并转换颜色空间
        /// </summary>
        /// <param name="code">颜色转换代码</param>
        public Mat ToMatWithColorConvert(ColorConversionCodes code)
        {
            using var srcMat = ToMat(true);
            var dstMat = new Mat();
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
        public static FrameData FromMat(Mat mat, string cameraId = "", ulong frameId = 0)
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

        #region 图像处理辅助方法

        /// <summary>
        /// 缩放图像
        /// </summary>
        /// <param name="scale">缩放比例</param>
        public FrameData Resize(double scale)
        {
            using var srcMat = ToMat();
            using var dstMat = new Mat();
            Cv2.Resize(srcMat, dstMat, new OpenCvSharp.Size(), scale, scale);
            return FromMat(dstMat, CameraId, FrameId);
        }

        /// <summary>
        /// 缩放图像到指定尺寸
        /// </summary>
        public FrameData Resize(int newWidth, int newHeight)
        {
            using var srcMat = ToMat();
            using var dstMat = new Mat();
            Cv2.Resize(srcMat, dstMat, new OpenCvSharp.Size(newWidth, newHeight));
            return FromMat(dstMat, CameraId, FrameId);
        }


        /// <summary>
        /// 旋转图像
        /// </summary>
        /// <param name="angle">旋转角度（度）</param>
        public FrameData Rotate(double angle)
        {
            using var srcMat = ToMat();
            var center = new Point2f(srcMat.Width / 2f, srcMat.Height / 2f);
            using var rotMat = Cv2.GetRotationMatrix2D(center, angle, 1.0);
            using var dstMat = new Mat();
            Cv2.WarpAffine(srcMat, dstMat, rotMat, srcMat.Size());
            return FromMat(dstMat, CameraId, FrameId);
        }

        /// <summary>
        /// 翻转图像
        /// </summary>
        /// <param name="flipCode">0=垂直翻转, 1=水平翻转, -1=双向翻转</param>
        public FrameData Flip(FlipMode flipCode)
        {
            using var srcMat = ToMat();
            using var dstMat = new Mat();
            Cv2.Flip(srcMat, dstMat, flipCode);
            return FromMat(dstMat, CameraId, FrameId);
        }

        /// <summary>
        /// 转换为灰度图
        /// </summary>
        public FrameData ToGray()
        {
            if (!IsColor) return Clone();

            using var srcMat = ToMat();
            using var grayMat = new Mat();
            Cv2.CvtColor(srcMat, grayMat, ColorConversionCodes.BGR2GRAY);
            return FromMat(grayMat, CameraId, FrameId);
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