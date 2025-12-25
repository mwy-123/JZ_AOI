using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.VisionCalculate.CaliperInfo
{
    /// <summary>
    /// 圆形卡尺参数
    /// </summary>
    public class CircleCaliperInfo : CaliperInfoBase
    {
        private double centerRow;
        /// <summary>
        /// 圆心行坐标
        /// </summary>
        public double CenterRow
        {
            get => centerRow;
            set { centerRow = value; OnPropertyChanged(); }
        }

        private double centerColumn;
        /// <summary>
        /// 圆心列坐标
        /// </summary>
        public double CenterColumn
        {
            get => centerColumn;
            set { centerColumn = value; OnPropertyChanged(); }
        }

        private double radius = 50;
        /// <summary>
        /// 半径
        /// </summary>
        public double Radius
        {
            get => radius;
            set { radius = Math.Max(1, value); OnPropertyChanged(); }
        }

        private double angleStart = 0;
        /// <summary>
        /// 起始角度（弧度）
        /// </summary>
        public double AngleStart
        {
            get => angleStart;
            set { angleStart = value; OnPropertyChanged(); }
        }

        private double angleExtent = 2 * Math.PI;
        /// <summary>
        /// 角度范围（弧度），默认2π表示完整圆
        /// </summary>
        public double AngleExtent
        {
            get => angleExtent;
            set { angleExtent = value; OnPropertyChanged(); }
        }

        private int caliperCount = 36;
        /// <summary>
        /// 卡尺数量
        /// </summary>
        public int CaliperCount
        {
            get => caliperCount;
            set { caliperCount = Math.Max(3, value); OnPropertyChanged(); }
        }

        private int caliperWidth = 20;
        /// <summary>
        /// 卡尺宽度
        /// </summary>
        public int CaliperWidth
        {
            get => caliperWidth;
            set { caliperWidth = Math.Max(1, value); OnPropertyChanged(); }
        }

        private int caliperHeight = 50;
        /// <summary>
        /// 卡尺高度
        /// </summary>
        public int CaliperHeight
        {
            get => caliperHeight;
            set { caliperHeight = Math.Max(1, value); OnPropertyChanged(); }
        }

        /// <summary>
        /// 起始角度（度）
        /// </summary>
        public double AngleStartDegree
        {
            get => AngleStart * 180.0 / Math.PI;
            set => AngleStart = value * Math.PI / 180.0;
        }

        /// <summary>
        /// 角度范围（度）
        /// </summary>
        public double AngleExtentDegree
        {
            get => AngleExtent * 180.0 / Math.PI;
            set => AngleExtent = value * Math.PI / 180.0;
        }

        /// <summary>
        /// 是否为完整圆
        /// </summary>
        public bool IsFullCircle => Math.Abs(AngleExtent - 2 * Math.PI) < 0.01;
    }
}
