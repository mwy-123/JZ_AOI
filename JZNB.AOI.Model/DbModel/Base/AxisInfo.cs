using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.DbModel.Base
{
    public class AxisInfo : ObservableObject
    {
        [SugarColumn(IsPrimaryKey =true,IsIdentity =true)]
        public int AxisId { get; set; }

        /// <summary>
        /// 轴名
        /// </summary>
        private string _AxisName = eAxisName.Stage_X.ToString();

        [SugarColumn(IsNullable = false)]
        public string AxisName
        {
            get { return _AxisName; }
            set { SetProperty(ref _AxisName, value); OnPropertyChanged(); }
        }

        /// <summary>
        /// 轴号
        /// </summary>
        public int AxisNumber { get; set; }

        /// <summary>
        /// 回零buffer
        /// </summary>
        public int HomeBufferIndex { get; set; }

        /// <summary>
        /// 正软极限
        /// </summary>
        public double PositiveSoftLimit { get; set; } = 999;
        /// <summary>
        /// 负软极限
        /// </summary>
        public double NegativeSoftLimit { get; set; } = -999;


        
    }
}
