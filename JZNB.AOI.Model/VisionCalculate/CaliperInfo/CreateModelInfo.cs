using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.VisionCalculate.CaliperInfo
{
    public class CreateModelInfo : ObservableObject
    {
		private NumLevelsType numLevelsType = NumLevelsType.Auto;
        /// <summary>
        /// 金字塔层数类型
        /// </summary>
        public NumLevelsType NumLevelsType
        {
			get { return numLevelsType; }
			set { numLevelsType = value; OnPropertyChanged(); }
		}


		private double angleStart = -180;
        /// <summary>
        /// 起始角度（度）
        /// </summary>
        public double AngleStart
        {
			get { return angleStart; }
			set { angleStart = value;  OnPropertyChanged(); }
		}

        private double angleEnd = 360;
        /// <summary>
        /// 结束角度（度）
        /// </summary>
        public double AngleEnd
        {
            get { return angleEnd; }
            set { angleEnd = value; OnPropertyChanged(); }
        }

		private MetricType metricType;
        /// <summary>
        /// 匹配度量方式
        /// </summary>
        public MetricType MetricType
        {
			get { return metricType; }
			set { metricType = value; OnPropertyChanged(); }
		}

	}
}
