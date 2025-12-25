using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.CaliBoard
{
    public class CaliBoardAnglePos: Position3D
    {
		private int index;

		/// <summary>
		/// 点位的序号
		/// </summary>
		public int Index
        {
			get { return index; }
			set { index = value;  OnPropertyChanged(); }
		}


		private CaliBoardDebugType caliBoardDebugType;

		/// <summary>
		/// 当前点位功能
		/// </summary>
		public CaliBoardDebugType CaliBoardDebugType
        {
			get { return caliBoardDebugType; }
			set { caliBoardDebugType = value; OnPropertyChanged(); }
        }


	}
}
