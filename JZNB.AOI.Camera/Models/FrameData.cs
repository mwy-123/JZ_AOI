using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Models
{
    /// <summary>
    /// 图像帧数据
    /// </summary>
    public class FrameData
    {
        /// <summary>
        /// 图像宽度
        /// </summary>
        public long Width { get; set; }

        /// <summary>
        /// 图像高度
        /// </summary>
        public long Height { get; set; }

        /// <summary>
        /// X偏移
        /// </summary>
        public long OffsetX { get; set; }

        /// <summary>
        /// Y偏移
        /// </summary>
        public long OffsetY { get; set; }

        /// <summary>
        /// 像素格式
        /// </summary>
        public long PixelFormat { get; set; }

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

        /// <summary>
        /// 是否有效
        /// </summary>
        public bool IsValid => Data != null && Data.Length > 0 && Width > 0 && Height > 0;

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

        public void Dispose()
        {
            Data = null;
            GC.SuppressFinalize(this);
        }
    }
}
