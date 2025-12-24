using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Tower;
using OpenCvSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Controls.ViewModels.Tower
{
    public partial class TowerConfigViewModel : ViewModelBase
    {
        /// <summary>
        /// 模块名称，生成log用
        /// </summary>
        public string ModuleName { get; set; } = "Tower Config";

        [ObservableProperty]
        private TowerConfigInfo? idleConfig;

        [ObservableProperty]
        private TowerConfigInfo? runConfig;

        [ObservableProperty]
        private TowerConfigInfo? succeedConfig;

        [ObservableProperty]
        private TowerConfigInfo? foupOnConfig;

        [ObservableProperty]
        private TowerConfigInfo? foupOffConfig;

        [ObservableProperty]
        private TowerConfigInfo? alarmConfig;

        public TowerConfigViewModel()
        {
            var str = "";
            var idle = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.IDLE.ToString());
            if(idle == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:IDLE");
                return;
            }
            IdleConfig = idle.Clone();
            var run = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.RUN.ToString());
            if (run == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:RUN");
                return;
            }
            RunConfig = run.Clone();
            var succeed = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.SUCCEED.ToString());
            if (succeed == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:SUCCEED");
                return;
            }
            SucceedConfig = succeed.Clone(); ;
            var foupon = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.FOUPON.ToString());
            if (foupon == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:FOUPON");
                return;
            }
            FoupOnConfig = foupon.Clone();;
            var foupoff = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.FOUPOFF.ToString());
            if (foupoff == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:FOUPOFF");
                return;
            }
            FoupOffConfig = foupoff.Clone();
            var alarm = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.ALARM.ToString());
            if (alarm == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:ALARM");
                return;
            }
            AlarmConfig = alarm.Clone();
        }


    }
}
