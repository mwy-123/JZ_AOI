using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.ROI
{
   /// <summary>
   /// 绘制箭头参数
   /// </summary>
    public class DrawArrowInfo
    {
        /// <summary>
        /// 起始行坐标
        /// </summary>
        public double StartRow { get; set; }

        /// <summary>
        /// 起始列坐标
        /// </summary>
        public double StartCol { get; set; }

        /// <summary>
        /// 结束行坐标
        /// </summary>
        public double EndRow { get; set; }

        /// <summary>
        /// 结束列坐标
        /// </summary>
        public double EndCol { get; set; }

        /// <summary>
        /// 箭头（箭羽）的长度
        /// </summary>
        public double HeadLength { get; set; }

        /// <summary>
        /// 箭头（箭羽）的宽度
        /// </summary>
        public double HeadWidth { get; set; }
    }
}