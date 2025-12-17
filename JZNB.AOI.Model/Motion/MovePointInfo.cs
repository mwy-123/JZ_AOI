using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Motion
{
    public class MovePointInfo : ObservableObject
    {
        /// <summary>
        /// 数据库主键ID
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Index { get; set; }

        /// <summary>
        /// 用户绑定的点位名称（唯一值）
        /// </summary>
        private string pointName="点位名";
        public string PointName
        {
            get { return pointName; }
            set { pointName = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// X轴点位
        /// </summary>
        private double xPoint = 0.0;
        public double XPoint
        {
            get { return xPoint; }
            set { xPoint = value; OnPropertyChanged(); }
        }
        /// <summary>
        /// Y轴点位
        /// </summary>
        private double yPoint = 0.0;
        public double YPoint
        {
            get { return yPoint; }
            set { yPoint = value; OnPropertyChanged(); }
        }
        /// <summary>
        /// Z轴点位
        /// </summary>
        private double zPoint = 0.0;
        public double ZPoint
        {
            get { return zPoint; }
            set { zPoint = value; OnPropertyChanged(); }
        }
        /// <summary>
        /// U轴点位
        /// </summary>
        private double rPoint = 0.0;
        public double RPoint
        {
            get { return rPoint; }
            set { rPoint = value; OnPropertyChanged(); }
        }
    }
}
