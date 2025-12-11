using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Motion
{
    public partial class MotionParamConfigViewModel : ViewModelBase
    {
        [ObservableProperty]
        private List<MotionParam> highSpeedParam;
        [ObservableProperty]
        private List<MotionParam> lowSpeedParam;
        [ObservableProperty]
        private List<MotionParam> homeSpeedParam;

        public MotionParamConfigViewModel()
        {
            HighSpeedParam = new List<MotionParam>();
            LowSpeedParam = new List<MotionParam>();
            HomeSpeedParam = new List<MotionParam>();
            //for (int i = 0; i < Enum.GetNames(typeof(eAxisName)).Length; i++)
            //{
            //    HighSpeedParam.Add(new MotionParam());
            //    LowSpeedParam.Add(new MotionParam());
            //    HomeSpeedParam.Add(new MotionParam());
            //}
            //HighSpeedParam = GlobalData.MotionParams!.Where(x => x.Type == eType.HIGH.ToString()).ToList();
            //LowSpeedParam = GlobalData.MotionParams!.Where(x => x.Type == eType.LOW.ToString()).ToList();
            //HomeSpeedParam = GlobalData.MotionParams!.Where(x => x.Type == eType.HOME.ToString()).ToList();
        }

    }
}
