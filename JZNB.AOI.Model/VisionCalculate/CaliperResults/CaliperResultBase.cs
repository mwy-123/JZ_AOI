using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperResults
{
    /// <summary>
    /// 卡尺测量结果基类
    /// </summary>
    public abstract class CaliperResultBase : IDisposable
    {
        /// <summary>
        /// 测量是否成功
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// 卡尺区域XLD轮廓（用于显示）
        /// </summary>
        public HObject CaliperRegions { get; set; }

        /// <summary>
        /// 结果轮廓（用于显示）
        /// </summary>
        public HObject ResultContour { get; set; }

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
                CaliperRegions?.Dispose();
                CaliperRegions = null;
                ResultContour?.Dispose();
                ResultContour = null;
            }

            _disposed = true;
        }

        ~CaliperResultBase()
        {
            Dispose(false);
        }

        #endregion
    }
}
