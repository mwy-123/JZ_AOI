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
    public class TowerConfigViewModel : ViewModelBase
    {
        /// <summary>
        /// 模块名称，生成log用
        /// </summary>
        public string ModuleName { get; set; } = "Tower Config";

        public TowerConfigInfo IdleConfig { get; set; } = new TowerConfigInfo() { TowerState = eTowerState.IDLE.ToString() };
        public TowerConfigInfo RunConfig { get; set; } = new TowerConfigInfo() { TowerState = eTowerState.RUN.ToString() };
        public TowerConfigInfo FoupOnConfig { get; set; } = new TowerConfigInfo() { TowerState = eTowerState.FOUPON.ToString() };
        public TowerConfigInfo FoupOffConfig { get; set; } = new TowerConfigInfo() { TowerState = eTowerState.FOUPOFF.ToString() };
        public TowerConfigInfo AlarmConfig { get; set; } = new TowerConfigInfo() { TowerState = eTowerState.ALARM.ToString() };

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
            RunConfig = run.Clone();;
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
