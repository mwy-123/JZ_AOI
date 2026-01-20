using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.UIInteraction
{
    public class ContourLayer : DisplayLayer
    {
        public ContourLayer() : base(DisplayLayerType.Contours) { }

        /// <summary>
        /// 轮廓列表
        /// </summary>
        public List<ContourItem> Contours { get; } = new();

        /// <summary>
        /// 添加轮廓
        /// </summary>
        public void AddContour(ContourItem contour)
        {
            Contours.Add(contour);
            MarkDirty();
        }

        public void RemoveContour(ContourItem contour)
        {
            if (Contours.Remove(contour))
            {
                MarkDirty();
            }
        }

        /// <summary>
        /// 清除所有轮廓
        /// </summary>
        public void ClearContours()
        {
            foreach (var c in Contours)
                c.Dispose();
            Contours.Clear();
            MarkDirty();
        }

        public new void Dispose()
        {
            ClearContours();
            base.Dispose();
        }
    }
}
