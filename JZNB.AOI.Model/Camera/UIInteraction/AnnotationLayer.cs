using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.UIInteraction
{
    public class AnnotationLayer : DisplayLayer
    {
        public AnnotationLayer() : base(DisplayLayerType.Annotations) { }

        /// <summary>
        /// 标注列表
        /// </summary>
        public List<AnnotationItem> Annotations { get; } = new();

        /// <summary>
        /// 添加标注
        /// </summary>
        public void AddAnnotation(AnnotationItem annotation)
        {
            Annotations.Add(annotation);
            MarkDirty();
        }

        /// <summary>
        /// 清除所有标注
        /// </summary>
        public void ClearAnnotations()
        {
            Annotations.Clear();
            MarkDirty();
        }
    }
}
