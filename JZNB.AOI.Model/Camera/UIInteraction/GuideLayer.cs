using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.UIInteraction
{
    /// <summary>
    /// 辅助线图层
    /// </summary>
    public class GuideLayer : DisplayLayer
    {
        public GuideLayer() : base(DisplayLayerType.Guides)
        {
            // 初始化 RowColumn
            RowColumn = new RowColumnPos();
        }

        /// <summary>
        /// 是否显示十字线
        /// </summary>
        public bool ShowCrosshair { get; set; }

        /// <summary>
        /// 十字线的中心坐标
        /// </summary>
        public RowColumnPos RowColumn { get; set; }

        /// <summary>
        /// 十字线颜色
        /// </summary>
        public string CrosshairColor { get; set; } = "red";

        /// <summary>
        /// 是否显示网格线
        /// </summary>
        public bool ShowGrid { get; set; }

        /// <summary>
        /// 网格线颜色
        /// </summary>
        public string GridColor { get; set; } = "red";

        /// <summary>
        /// 网格行数
        /// </summary>
        public int GridRows { get; set; } = 3;

        /// <summary>
        /// 网格列数
        /// </summary>
        public int GridCols { get; set; } = 3;

        /// <summary>
        /// 设置十字线显示
        /// </summary>
        public void SetCrosshair(bool show)
        {
            ShowCrosshair = show;
            MarkDirty();
        }

        /// <summary>
        /// 设置十字中心坐标位置
        /// </summary>
        /// <param name="row"></param>
        /// <param name="col"></param>
        public void SetCrosshairCenterPos(double row, double col)
        {
            RowColumn.Row = row;
            RowColumn.Column = col;
        }


        /// <summary>
        /// 获取十字中线坐标的位置
        /// </summary>
        /// <returns></returns>
        public RowColumnPos GetCrosshairCenterPos()
        { 
            return RowColumn;
        }

        /// <summary>
        /// 设置网格线显示
        /// </summary>
        public void SetGrid(bool show, string? color = null, int? rows = null, int? cols = null)
        {
            ShowGrid = show;
            if (color != null) GridColor = color;
            if (rows.HasValue) GridRows = rows.Value;
            if (cols.HasValue) GridCols = cols.Value;
            MarkDirty();
        }
    }
}
