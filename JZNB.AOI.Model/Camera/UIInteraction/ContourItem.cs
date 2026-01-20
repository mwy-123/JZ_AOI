using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.UIInteraction
{
    /// <summary>
    /// 轮廓项
    /// </summary>
    public class ContourItem
    {
        /// <summary>
        /// 唯一标识
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// 名称
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 轮廓对象
        /// </summary>
        public HObject? Contour { get; set; }

        /// <summary>
        /// 颜色
        /// </summary>
        public string Color { get; set; } = "green";

        /// <summary>
        /// 线宽
        /// </summary>
        public int LineWidth { get; set; } = 1;

        /// <summary>
        /// 是否可见
        /// </summary>
        public bool IsVisible { get; set; } = true;

        /// <summary>
        /// 分组（用于批量操作）
        /// </summary>
        public string Group { get; set; } = "default";

        public void Dispose()
        {
            Contour?.Dispose();
            Contour = null;
        }
    }
}
