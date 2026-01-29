using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Map
{
    public class MapEntity
    {
        /// <summary>
        /// 设备
        /// </summary>
        public string Device { get; set; } = "";

        /// <summary>
        /// 批号
        /// </summary>
        public string Lot { get; set; } = "";

        /// <summary>
        /// 晶圆号
        /// </summary>
        public string WaferID { get; set; } = "";

        /// <summary>
        /// 晶圆缺口方向
        /// </summary>
        public NotchDirection Notch { get; set; }

        /// <summary>
        /// 行数
        /// </summary>
        public int RowCount { get; set; }


        /// <summary>
        /// 列数
        /// </summary>
        public int ColCount { get; set; }

        /// <summary>
        /// Good Die二进制代码
        /// </summary>
        public string BCEQU { get; set; } = "";

        /// <summary>
        /// 参考die 列
        /// </summary>
        public int REFPX { get; set; }

        /// <summary>
        /// 参考Die 行
        /// </summary>
        public int REFPY { get; set; }

        /// <summary>
        /// 计量单位
        /// </summary>
        public string DUTMS { get; set; } = "";

        /// <summary>
        /// Die的数目
        /// </summary>
        public int DieCount { get; set; }

        /// <summary>
        /// Die的宽度
        /// </summary>
        public double DieWidth { get; set; }


        /// <summary>
        /// Die的高度
        /// </summary>
        public double DieHeight { get; set; }


        /// <summary>
        /// 晶圆内径
        /// </summary>
        public double InnerDiameter { get; set; }


        /// <summary>
        /// 晶圆直径
        /// </summary>
        public double WaferDiameter { get; set; }


        /// <summary>
        /// 水平方向边缘失去die的列数
        /// </summary>
        public int HorizontalEdgeLoss { get; set; }


        /// <summary>
        /// 竖直方向边缘失去die的行数
        /// </summary>
        public int VerticalEdgeLoss { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        public string Comment { get; set; } = "";

        /// <summary>
        /// 所有的Die
        /// </summary>
        public List<List<MapDie>>? DieMaps { get; set; }
    }
}
