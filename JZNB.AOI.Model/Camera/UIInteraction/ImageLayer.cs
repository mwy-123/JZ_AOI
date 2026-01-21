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
        private HImage? image;

        private readonly object _lock = new();

        public ImageLayer() : base(DisplayLayerType.Image) { }

        /// <summary>
        /// 当前图像
        /// </summary>
        public HImage? Image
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

        public void SetImage(HImage img)
        {
            image?.Dispose();
            image = img.CopyImage();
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
