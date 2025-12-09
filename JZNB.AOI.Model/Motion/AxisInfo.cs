using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Motion
{
    public partial class AxisInfo : ObservableObject
    {
        /// <summary>
        /// 使能按钮
        /// </summary>
        [ObservableProperty]
        private string? btnAxisServo;


        /// <summary>
        /// 轴报警
        /// </summary>
        [ObservableProperty]
        private string? bAxisAlarm;

        /// <summary>
        /// 轴正限位
        /// </summary>
        [ObservableProperty]
        private string? bAxisPEL;
        /// <summary>
        /// 轴负限位
        /// </summary>
        [ObservableProperty]
        private string? bAxisMEL;

        /// <summary>
        /// 轴到达
        /// </summary>
        [ObservableProperty]
        private string? bAxisArrive;

        /// <summary>
        /// 轴使能
        /// </summary>
        [ObservableProperty]
        private string? bAxisServo;

        /// <summary>
        /// 轴当前位置
        /// </summary>
        [ObservableProperty]
        private string? bAxisCurPos;
        
    }
}
