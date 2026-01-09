using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.CaliBoard
{
    public class SOHPos : Position3D
    {
		private int index;

		public int Index
		{
			get { return index; }
			set { index = value; }
		}


		private double sOHValue;

		/// <summary>
		/// 测高值
		/// </summary>
		public double SOHValue
        {
			get { return sOHValue; }
			set { sOHValue = value; }
		}

	}
}
