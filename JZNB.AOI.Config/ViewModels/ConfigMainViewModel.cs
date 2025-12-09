using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.User;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using PHAI.SEMI.AOI.DAL;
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
        private TabItem selectedItem;

        private readonly CommonConfigViewModel? _commonConfigVM;
        private readonly EFEMConfigViewModel? _efemConfigVM;
        private readonly UserManageViewModel? _userManagerVM;

        public ConfigMainViewModel(
            EFEMConfigViewModel efemConfigViewModel,
            CommonConfigViewModel commonConfigViewModel,
            UserManageViewModel userManagerViewModel)
        {
            _efemConfigVM = efemConfigViewModel;
            _commonConfigVM = commonConfigViewModel;
            _userManagerVM = userManagerViewModel;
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