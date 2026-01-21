using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Common;
using JZNB.AOI.Controls.ViewModels.EAP;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Motion;
using JZNB.AOI.Controls.ViewModels.Tower;
using JZNB.AOI.Controls.ViewModels.User;
using JZNB.AOI.Controls.Views.EFEM;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.EAP;
using JZNB.AOI.Model.DbModel.Tower;
using JZNB.AOI.Service.DbService;
using OpenCvSharp;
using SqlSugar;
using System.Windows;
using System.Windows.Controls;

namespace JZNB.AOI.Config.ViewModels
{
    public partial class ConfigMainViewModel : ViewModelBase
    {
        public string ModuleName { get; set; } = "Config";

        /// <summary>
        /// 当前选择的Tab项
        /// </summary>
        [ObservableProperty]
        private TabItem? selectedItem;

        private readonly CommonConfigViewModel? _commonConfigVM;
        private readonly EFEMConfigViewModel? _efemConfigVM;
        private readonly UserManageViewModel? _userManagerVM;
        private readonly MotionParamConfigViewModel? _motionParamConfigVM;
        private readonly TowerConfigViewModel? _towerConfigVM;
        private readonly EAPConfigViewModel? _eapConfigVM;

        public ConfigMainViewModel(
            EAPConfigViewModel eapConfigViewModel,
            EFEMConfigViewModel efemConfigViewModel,
            CommonConfigViewModel commonConfigViewModel,
            UserManageViewModel userManagerViewModel,
            MotionParamConfigViewModel motionParamConfigViewModel,
            TowerConfigViewModel towerConfigViewModel)
        {
            _eapConfigVM = eapConfigViewModel;
            _efemConfigVM = efemConfigViewModel;
            _commonConfigVM = commonConfigViewModel;
            _userManagerVM = userManagerViewModel;
            _motionParamConfigVM = motionParamConfigViewModel;
            _towerConfigVM = towerConfigViewModel;
        }

        [RelayCommand]
        private void ApplyConfig()
        {
            #region CommonConfigInfo
            var commonConfig = _commonConfigVM!.Config;
            if (!BaseDBService<CommonConfigInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(CommonConfigInfo)))
            {
                var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                LogService.Error($"{str}:CommonConfigInfo", ModuleName);
                return;
            }
            if (BaseDBService<CommonConfigInfo>.Instance!.AsInsertable(commonConfig!).ExecuteCommand() > 0)
            {
                var str = Utils.TryFindResource("SaveCommonConfigSucceedStr", "Save Common Config Succeed");
                LogService.Info(str, ModuleName);
            }
            else
            {
                var str = Utils.TryFindResource("SaveCommonConfigFailedStr", "Save Common Config Failed");
                LogService.Error(str, ModuleName);
                return;
            }
            if (commonConfig!.English != GlobalData.CommonConfig.English)
            {
                if (Utils.ChangeLanguage(commonConfig!.English))
                {
                    var str = Utils.TryFindResource("ChangeLanguageSucceedStr", "Change Language Succeed");
                    LogService.Info(str, ModuleName);
                }
                else
                {
                    var str = Utils.TryFindResource("ChangeLanguageFailedStr", "Change Language Failed");
                    LogService.Error(str, ModuleName);
                    return;
                }
            }
            GlobalData.CommonConfig = commonConfig!;
            #endregion

            #region EFEMConfigInfo
            var efem = _efemConfigVM!.EFEM;
            if (!BaseDBService<EFEMConfigInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(EFEMConfigInfo)))
            {
                var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                LogService.Error($"{str}:EFEMConfigInfo", ModuleName);
                return;
            }
            if (BaseDBService<EFEMConfigInfo>.Instance!.AsInsertable(efem).ExecuteCommand() > 0)
            {
                var str = Utils.TryFindResource("SaveEFEMConfigSucceedStr", "Save EFEM Config Succeed");
                LogService.Info(str, ModuleName);
            }
            else
            {
                var str = Utils.TryFindResource("SaveEFEMConfigFailedStr", "Save EFEM Config Failed");
                LogService.Error(str, ModuleName);
            }
            GlobalData.EFEM = efem;
            #endregion

            #region MotionConfigInfo
            if (GlobalData.CommonConfig.ACSEnable)
            {
                var motionParams = new List<MotionParam>();
                motionParams.AddRange(_motionParamConfigVM!.HighSpeedParam);
                motionParams.AddRange(_motionParamConfigVM!.LowSpeedParam);
                if (!BaseDBService<MotionParam>.Instance!.Context.DbMaintenance.TruncateTable(nameof(MotionParam)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Error($"{str}:ACSConfigInfo", ModuleName);
                    return;
                }

                if (BaseDBService<MotionParam>.Instance!.AsInsertable(motionParams).ExecuteCommand() > 0)
                {
                    //var str = Utils.TryFindResource("SaveACSConfigSucceedStr", "Save ACS Config Succeed");
                    LogService.Info("Save ACS Config Succeed", ModuleName);
                }
                else
                {
                    //var str = Utils.TryFindResource("SaveACSConfigFailedStr", "Save ACS Config Failed");
                    LogService.Error("Save ACS Config Failed", ModuleName);
                    //LogService.Error(str, ModuleName);
                }
                GlobalData.MotionParams = motionParams;
            }
            #endregion

            #region Tower
            GlobalData.TowerConfigs.Clear();
            GlobalData.TowerConfigs.Add(_towerConfigVM!.IdleConfig); 
            GlobalData.TowerConfigs.Add(_towerConfigVM!.RunConfig); 
            GlobalData.TowerConfigs.Add(_towerConfigVM!.SucceedConfig);
            GlobalData.TowerConfigs.Add(_towerConfigVM!.FoupOnConfig); 
            GlobalData.TowerConfigs.Add(_towerConfigVM!.FoupOffConfig);
            GlobalData.TowerConfigs.Add(_towerConfigVM!.AlarmConfig);
            if (!BaseDBService<TowerConfigInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(TowerConfigInfo)))
            {
                var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                LogService.Error($"{str}:TowerConfigInfo", ModuleName);
                return;
            }
            if (BaseDBService<TowerConfigInfo>.Instance!.AsInsertable(GlobalData.TowerConfigs!).ExecuteCommand() > 0)
            {
                var str = Utils.TryFindResource("SaveTowerConfigSucceedStr", "Save Tower Config Succeed");
                LogService.Info(str, ModuleName);
            }
            else
            {
                var str = Utils.TryFindResource("SaveTowerConfigFailedStr", "Save Tower Config Failed");
                LogService.Error(str, ModuleName);
                return;
            }


            #endregion

            #region eap
            var eapConfig = _eapConfigVM!.Config;
            if (!BaseDBService<EAPConfigInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(EAPConfigInfo)))
            {
                var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                LogService.Error($"{str}:EAPConfigInfo", ModuleName);
                return;
            }
            if (BaseDBService<EAPConfigInfo>.Instance!.AsInsertable(eapConfig!).ExecuteCommand() > 0)
            {
                var str = Utils.TryFindResource("SaveEAPConfigSucceedStr", "Save EAP Config Succeed");
                LogService.Info(str, ModuleName);
            }
            else
            {
                var str = Utils.TryFindResource("SaveEAPConfigFailedStr", "Save EAP Config Failed");
                LogService.Error(str, ModuleName);
                return;
            }
            
            GlobalData.EAPConfig = eapConfig!;

            #endregion
        }

        [RelayCommand]
        private void ReadConfig()
        {
            var str = "";
            #region Common
            var commonConfig = BaseDBService<CommonConfigInfo>.Instance!.AsQueryable().First();
            if (commonConfig != null)
            {
                str = Utils.TryFindResource("ReadCommonConfigSucceedStr", "Read EFEM Config Succeed");
                LogService.Info(str, ModuleName);
            }
            else
            {
                str = Utils.TryFindResource("ReadCommonConfigFailedStr", "Read Common Config Failed");
                LogService.Error(str, ModuleName);
                return;
            }
            GlobalData.CommonConfig = commonConfig;
            _commonConfigVM!.Config = GlobalData.CommonConfig.Clone();
            #endregion

            #region EFEM
            var efem = BaseDBService<EFEMConfigInfo>.Instance!.AsQueryable().First();
            if (efem != null)
            {
                GlobalData.EFEM = efem;                
                str = Utils.TryFindResource("ReadEFEMConfigSucceedStr", "Read EFEM Config Succeed");
                LogService.Info(str, ModuleName);
            }
            else
            {
                str = Utils.TryFindResource("ReadEFEMConfigFailedStr", "Read EFEM Config Failed");
                LogService.Error(str, ModuleName);
                return;
            }
            _efemConfigVM!.EFEM = GlobalData.EFEM.Clone();
            #endregion

            #region Tower
            var towerConfig = BaseDBService<TowerConfigInfo>.Instance!.AsQueryable().ToList();
            if (towerConfig != null)
            {
                str = Utils.TryFindResource("ReadTowerConfigSucceedStr", "Read Tower Config Succeed");
                LogService.Info(str, ModuleName);
            }
            else
            {
                str = Utils.TryFindResource("ReadTowerConfigFailedStr", "Read Tower Config Failed");
                LogService.Error(str, ModuleName);
                return;
            }
            GlobalData.TowerConfigs.clear();
            GlobalData.TowerConfigs.AddRange(towerConfig);
            var idle = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.IDLE.ToString());
            if (idle == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:IDLE");
                return;
            }
            _towerConfigVM!.IdleConfig = idle.Clone();
            var run = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.RUN.ToString());
            if (run == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:RUN");
                return;
            }
            _towerConfigVM.RunConfig = run.Clone();
            var succeed = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.SUCCEED.ToString());
            if (succeed == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:SUCCEED");
                return;
            }
            _towerConfigVM.SucceedConfig = succeed.Clone(); ;
            var foupon = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.FOUPON.ToString());
            if (foupon == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:FOUPON");
                return;
            }
            _towerConfigVM.FoupOnConfig = foupon.Clone(); 
            var foupoff = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.FOUPOFF.ToString());
            if (foupoff == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:FOUPOFF");
                return;
            }
            _towerConfigVM.FoupOffConfig = foupoff.Clone();
            var alarm = GlobalData.TowerConfigs.FirstOrDefault(m => m.TowerState == eTowerState.ALARM.ToString());
            if (alarm == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Can not find");
                LogService.Error($"{str}:ALARM");
                return;
            }
            _towerConfigVM.AlarmConfig = alarm.Clone();
            #endregion

            #region ACS
            if (GlobalData.CommonConfig.ACSEnable)
            {
                var motionParams = BaseDBService<MotionParam>.Instance!.AsQueryable().ToList();
                if (motionParams != null)
                {
                    _motionParamConfigVM!.HighSpeedParam = motionParams!.Where(x => x.Type == eType.HIGH.ToString()).ToList();
                    _motionParamConfigVM!.LowSpeedParam = motionParams!.Where(x => x.Type == eType.LOW.ToString()).ToList();
                    str = Utils.TryFindResource("ReadACSConfigSucceedStr", "Read ACS Config Succeed");
                    LogService.Info(str, ModuleName);
                }
                else
                {
                    str = Utils.TryFindResource("ReadACSConfigFailedStr", "Read ACS Config Failed");
                    LogService.Error(str, ModuleName);
                }
            }

            #endregion

            #region UserManager
            _userManagerVM?.ReadUserDB();
            #endregion
         
        }
    }
}