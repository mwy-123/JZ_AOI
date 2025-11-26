using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.DbModel.Base;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Config.ViewModels
{
    public partial class ConfigMainViewModel:ViewModelBase
    {
        public string ModuleName { get; set; } = "Config";

        EFEMConfigViewModel EFEMConfigVM;
        public ConfigMainViewModel(EFEMConfigViewModel eFEMConfigViewModel)
        {
            EFEMConfigVM = eFEMConfigViewModel;
        }


        [RelayCommand]
        private void SaveConfig()
        {
            var efem = EFEMConfigVM.EFEM;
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

        }

        [RelayCommand]
        private void ReadConfig()
        {
            var efem = BaseDBService<EFEMConfigInfo>.Instance!.AsQueryable().First();
            if(efem != null )
            {
                EFEMConfigVM.EFEM = efem;
                var str = Utils.TryFindResource("ReadEFEMConfigSucceedStr", "Read EFEM Config Succeed");
                LogService.Info(str, ModuleName);
            }
            else
            {
                var str = Utils.TryFindResource("ReadEFEMConfigFailedStr", "Read EFEM Config Failed");
                LogService.Error(str, ModuleName);
            }
        }


    }
}
