
using System;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// 管理 JZMat 所指向的非托管内存。JZMat 作为轻量视图由此类提供 RawData。
    /// 使用示例：
    /// using (var owner = JZMatOwner.Allocate(w,h,depth)) {
    ///     JZMat view = owner.AsStruct;
    ///     // 使用 view 传递到 P/Invoke 或 ToBitmap 等，确保 owner 在使用期间不被释放
    /// }
    /// </summary>
    public sealed class JZMatOwner : IDisposable
    {
        private sealed class SafeHGlobalHandle : SafeHandleZeroOrMinusOneIsInvalid
        {
            private SafeHGlobalHandle() : base(true) { }

            public SafeHGlobalHandle(IntPtr existing, bool ownsHandle) : base(ownsHandle)
            {
                SetHandle(existing);
            }

            public static SafeHGlobalHandle Allocate(int size)
            {
                IntPtr ptr = Marshal.AllocHGlobal(size);
                if (ptr == IntPtr.Zero) throw new OutOfMemoryException("AllocHGlobal returned zero");
                return new SafeHGlobalHandle(ptr, true);
            }

            protected override bool ReleaseHandle()
            {
                if (!IsInvalid)
                {
                    Marshal.FreeHGlobal(handle);
                }
                return true;
            }
        }

        private SafeHGlobalHandle _handle;
        private bool _disposed;

        public JZMat AsStruct => new JZMat
        {
            RawData = _handle.IsInvalid ? IntPtr.Zero : _handle.DangerousGetHandle(),
            Width = Width,
            Height = Height,
            Depth = Depth,
            Stride = Stride
        };

        public int Width { get; private set; }
        public int Height { get; private set; }
        /// <summary>1:8bit, 2:16bit, 3:RGB(3 bytes)</summary>
        public int Depth { get; private set; }
        public int Stride { get; private set; }

        private JZMatOwner() { }

        public static JZMatOwner Allocate(int width, int height, int depth)
        {
            if (width <= 0 || height <= 0 || depth <= 0) throw new ArgumentException("无效尺寸或深度");
            var owner = new JZMatOwner
            {
                Width = width,
                Height = height,
                Depth = depth,
                Stride = width * depth
            };
            long size = (long)owner.Stride * owner.Height;
            if (size > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(size));
            owner._handle = SafeHGlobalHandle.Allocate((int)size);
            return owner;
        }

        /// <summary>
        /// 包装已存在的指针。如果 ownsHandle 为 true，则 Dispose 时会释放该指针。
        /// </summary>
        public static JZMatOwner FromExisting(IntPtr ptr, int width, int height, int depth, int stride, bool ownsHandle)
        {
            if (ptr == IntPtr.Zero) throw new ArgumentNullException(nameof(ptr));
            var owner = new JZMatOwner
            {
                Width = width,
                Height = height,
                Depth = depth,
                Stride = stride,
                _handle = new SafeHGlobalHandle(ptr, ownsHandle)
            };
            return owner;
        }

        ~JZMatOwner()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            if (_disposed) return;
            _handle?.Dispose();
            _disposed = true;
        }

        /// <summary>
        /// 返回底层指针（谨慎使用）。调用方必须保证 owner 在使用期间存活。
        /// 若需短期内安全读取，调整为使用 DangerousAddRef/DangerousRelease。
        /// </summary>
        public IntPtr GetPointerUnsafe() => _handle.IsInvalid ? IntPtr.Zero : _handle.DangerousGetHandle();
    }
}