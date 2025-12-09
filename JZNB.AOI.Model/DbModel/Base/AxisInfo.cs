using CommunityToolkit.Mvvm.ComponentModel;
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
        private string _AxisName = eAxisName.X.ToString();

        [SugarColumn(IsNullable = false)]
        public string AxisName
        {
            get { return _AxisName; }
            set { SetProperty(ref _AxisName, value); OnPropertyChanged(); }
        }


        public int AxisNumber { get; set; }


        public int HomeBufferIndex { get; set; }


    }
}
