using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.MotionIo
{
    public partial class AxisMonitorInfo : ViewModelBase
    {
        /// <summary>
        /// 轴当前位置
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<double> _AxCurPos;
        /// <summary>
        /// 轴报警
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxAlarm;

        /// <summary>
        /// 正限位信号
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxPEL;
        /// <summary>
        /// 负限位信号
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxMEL;
        /// <summary>
        /// 原点信号
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxORG;
        /// <summary>
        /// 急停
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxEMG;
        /// <summary>
        /// 在原点
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxHome;
        /// <summary>
        /// 到达
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxArrive;
        /// <summary>
        /// 使能
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<string> _AxServo;


        public AxisMonitorInfo()
        {
            AxCurPos = new ObservableCollection<double>();
            AxAlarm = new ObservableCollection<string>();
            AxPEL = new ObservableCollection<string>();
            AxMEL = new ObservableCollection<string>();
            AxORG = new ObservableCollection<string>();
            AxEMG = new ObservableCollection<string>();
            AxHome = new ObservableCollection<string>();
            AxArrive = new ObservableCollection<string>();
            AxServo = new ObservableCollection<string>();
            for (int i = 0; i < 4; i++)
            {
                AxCurPos.Add(0);
                AxAlarm.Add("Gray");
                AxPEL.Add("Gray");
                AxMEL.Add("Gray");
                AxORG.Add("Gray");
                AxEMG.Add("Gray");
                AxHome.Add("Gray");
                AxArrive.Add("Gray");
                AxServo.Add("Gray");
            }
        }
    }
}
