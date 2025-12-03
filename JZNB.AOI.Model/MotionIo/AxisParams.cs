using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.MotionIo
{
    public partial class AxisParams : ViewModelBase
    {
        /// <summary>
        /// 速度
        /// </summary>
        [ObservableProperty]
        public double[] _Speed;

        /// <summary>
        /// 位置
        /// </summary>
        [ObservableProperty]
        public double[] _Pos;
        
    }
}
