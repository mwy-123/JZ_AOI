using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals.Motion
{
    public partial class ACSAxisState : ObservableObject
    {
        /// <summary>
        /// 使能按钮状态
        /// </summary>
        [ObservableProperty]
        private bool axisServo;

        /// <summary>
        /// 轴报警
        /// </summary>
        [ObservableProperty]
        private bool axisAlarm;

        /// <summary>
        /// 轴正限位
        /// </summary>
        [ObservableProperty]
        private bool axisPEL;
        /// <summary>
        /// 轴负限位
        /// </summary>
        [ObservableProperty]
        private bool axisMEL;

        /// <summary>
        /// 轴到达
        /// </summary>
        [ObservableProperty]
        private bool axisArrive;

        [ObservableProperty]
        private string axisName="";


    }
}
