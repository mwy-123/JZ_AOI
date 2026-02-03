using CommunityToolkit.Mvvm.ComponentModel;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Motion
{
   
    public class CommonPosition : ObservableObject
    {
        /// <summary>
        /// 数据库主键ID
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Index { get; set; }

        /// <summary>
        /// 用户绑定的点位名称（唯一值）
        /// </summary>
        private string name = "点位名";
        public string Name
        {
            get { return name; }
            set { name = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// X轴点位
        /// </summary>
        private double x = 0.0;
        public double X
        {
            get { return x; }
            set { x = value; OnPropertyChanged(); }
        }
        /// <summary>
        /// Y轴点位
        /// </summary>
        private double y = 0.0;
        public double Y
        {
            get { return y; }
            set { y = value; OnPropertyChanged(); }
        }
        /// <summary>
        /// Z轴点位
        /// </summary>
        private double z = 0.0;
        public double Z
        {
            get { return z; }
            set { z = value; OnPropertyChanged(); }
        }
        /// <summary>
        /// U轴点位
        /// </summary>
        private double r = 0.0;
        public double R
        {
            get { return r; }
            set { r = value; OnPropertyChanged(); }
        }
    }
}
