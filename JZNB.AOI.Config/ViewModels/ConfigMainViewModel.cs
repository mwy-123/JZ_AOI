using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Motion;
using JZNB.AOI.Controls.ViewModels.Tower;
using JZNB.AOI.Controls.ViewModels.User;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.Tower;
using JZNB.AOI.Service.DbService;
using SqlSugar;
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

        public ConfigMainViewModel(
            EFEMConfigViewModel efemConfigViewModel,
            CommonConfigViewModel commonConfigViewModel,
            UserManageViewModel userManagerViewModel,
            MotionParamConfigViewModel motionParamConfigViewModel,
            TowerConfigViewModel towerConfigViewModel)
        {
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
        }

        [RelayCommand]
        private void ReadConfig()
        {
            switch (selectedItem?.Tag?.ToString())
            {
                case "EFEM":
                    var efem = BaseDBService<EFEMConfigInfo>.Instance!.AsQueryable().First();
                    if (efem != null)
                    {
                        _efemConfigVM!.EFEM = efem;
                        var str = Utils.TryFindResource("ReadEFEMConfigSucceedStr", "Read EFEM Config Succeed");
                        LogService.Info(str, ModuleName);
                    }
                    else
                    {
                        var str = Utils.TryFindResource("ReadEFEMConfigFailedStr", "Read EFEM Config Failed");
                        LogService.Error(str, ModuleName);
                    }
                    break;
                case "ACS":
                    if (GlobalData.CommonConfig.ACSEnable)
                    {
                        var motionParams = BaseDBService<MotionParam>.Instance!.AsQueryable().ToList();
                        if (motionParams != null)
                        {
                            _motionParamConfigVM!.HighSpeedParam = motionParams!.Where(x => x.Type == eType.HIGH.ToString()).ToList();
                            _motionParamConfigVM!.LowSpeedParam = motionParams!.Where(x => x.Type == eType.LOW.ToString()).ToList();
                            var str = Utils.TryFindResource("ReadACSConfigSucceedStr", "Read ACS Config Succeed");
                            LogService.Info(str, ModuleName);
                        }
                        else
                        {
                            var str = Utils.TryFindResource("ReadACSConfigFailedStr", "Read ACS Config Failed");
                            LogService.Error(str, ModuleName);
                        }
                    }
                    break;
                case "UserManager":
                    _userManagerVM?.ReadUserDB();
                    break;
                default:
                    break;
            }
        }
    }
}