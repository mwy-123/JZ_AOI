using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.RotationCenterCali
{
    public class RotaionCenterThickPos : Position2D
    {
		private int index;

		/// <summary>
		/// 序号
		/// </summary>
		public int Index
		{
			get { return index; }
			set { index = value;  OnPropertyChanged(); }
		}

		public RotaionCenterThickPos()
		{
			X = 0;
			Y = 0;
			Index = 0;
        }

		public RotaionCenterThickPos(int index, double x, double y)
		{
			Index = index;
			X = x;
			Y = y;
		}
    }
}
