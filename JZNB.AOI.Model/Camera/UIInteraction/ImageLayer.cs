using HalconDotNet;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.UIInteraction
{
    public class ImageLayer : DisplayLayer
    {
        private HObject? image;

        private readonly object _lock = new();

        public ImageLayer() : base(DisplayLayerType.Image) { }

        /// <summary>
        /// 当前图像
        /// </summary>
        public HObject? Image
        {
            get
            {
                lock (_lock) return image;
            }
            set
            {
                lock (_lock)
                {
                    image?.Dispose();
                    image = value?.CopyObj(1, -1);
                    MarkDirty();
                }
            }
        }


        /// <summary>
        /// 图像宽度
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// 图像高度
        /// </summary>
        public int Height { get; set; }

        public void SetImage(HObject img)
        {
            HOperatorSet.CopyImage(img, out image);
            MarkDirty();
        }

        public new void Dispose()
        {
            lock (_lock)
            {
                image?.Dispose();
                image = null;
            }
            base.Dispose();
        }
    }
}
