using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Service.DbService;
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
        private List<AxisInfo> axisInfo;

        public MotionParamConfigViewModel()
        {
            HighSpeedParam = new List<MotionParam>();
            LowSpeedParam = new List<MotionParam>();
            axisInfo=new List<AxisInfo>();
            if (!GlobalData.CommonConfig.ACSEnable) return;
            var motionParams = BaseDBService<MotionParam>.Instance!.AsQueryable().ToList();
            if (motionParams != null)
            {
                HighSpeedParam = motionParams!.Where(x => x.Type == eType.HIGH.ToString()).ToList();
                LowSpeedParam = motionParams!.Where(x => x.Type == eType.LOW.ToString()).ToList();
            }
            axisInfo= BaseDBService<AxisInfo>.Instance!.AsQueryable().ToList();
        }

    }
}
