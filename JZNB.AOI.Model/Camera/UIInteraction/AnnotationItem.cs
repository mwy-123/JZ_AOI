using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.UIInteraction
{
    /// <summary>
    /// 箭头标注数据模型
    /// </summary>
    public class AnnotationItem
    {
        /// <summary>
        /// 唯一标识
        /// </summary>
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>
        /// 标注类型
        /// </summary>
        public AnnotationType Type { get; set; }

        /// <summary>
        /// 文本内容（用于Text类型）
        /// </summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// 起始行坐标
        /// </summary>
        public double Row { get; set; }

        /// <summary>
        /// 起始列坐标
        /// </summary>
        public double Column { get; set; }

        /// <summary>
        /// 结束行坐标（用于箭头、线段）
        /// </summary>
        public double Row2 { get; set; }

        /// <summary>
        /// 结束列坐标（用于箭头、线段）
        /// </summary>
        public double Column2 { get; set; }

        /// <summary>
        /// 半径/尺寸（用于圆形、十字标记）
        /// </summary>
        public double Radius { get; set; }

        /// <summary>
        /// 箭头头部长度
        /// </summary>
        public double HeadLength { get; set; } = 10;

        /// <summary>
        /// 箭头头部宽度
        /// </summary>
        public double HeadWidth { get; set; } = 5;

        /// <summary>
        /// 颜色
        /// </summary>
        public string Color { get; set; } = "green";

        /// <summary>
        /// 线宽
        /// </summary>
        public int LineWidth { get; set; } = 1;

        /// <summary>
        /// 字体大小
        /// </summary>
        public int FontSize { get; set; } = 12;

        /// <summary>
        /// 是否可见
        /// </summary>
        public bool IsVisible { get; set; } = true;

        /// <summary>
        /// 是否显示背景框（用于Text类型）
        /// </summary>
        public bool ShowBox { get; set; } = false;

        /// <summary>
        /// 分组名称（用于批量操作）
        /// </summary>
        public string Group { get; set; } = "default";
    }
}
