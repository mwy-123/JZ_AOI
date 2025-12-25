using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Camera.CaliBoard
{
    /// <summary>
    /// 标定板旋转角度 数据模型
    /// </summary>
    public class CaliBoardRotAngleMode : ObservableObject
    {
        private ObservableCollection<CaliBoardAnglePos> showCaliBoardAngleData;

        public ObservableCollection<CaliBoardAnglePos>  ShowCaliBoardAngleData
        {
            get { return showCaliBoardAngleData; }
            set { showCaliBoardAngleData = value;  OnPropertyChanged(); }
        }

    }
}
