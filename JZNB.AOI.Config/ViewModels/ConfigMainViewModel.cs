using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Globals;
using JZNB.AOI.Config.Service;
using JZNB.AOI.Config.Views;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Dialog;
using Microsoft.Extensions.DependencyInjection;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using JZNB.AOI.Controls.ViewModels.Common;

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

        /// <summary>
        /// 用户列表集合
        /// </summary>
        public ObservableCollection<UserCardViewModel> UserCards { get; } = new();

        [ObservableProperty]
        private string searchText;

        CommonConfigViewModel? CommonConfigVM;
        EFEMConfigViewModel? EFEMConfigVM;
        public ConfigMainViewModel(EFEMConfigViewModel eFEMConfigViewModel, CommonConfigViewModel commonConfigViewModel)
        {
            ReadUserDB();
            EFEMConfigVM = eFEMConfigViewModel;
            CommonConfigVM = commonConfigViewModel;

        }


        [RelayCommand]
        private void ApplyConfig()
        {
            #region CommonConfigInfo
            var commonConfig = CommonConfigVM!.Config;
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
            if(commonConfig!.English !=GlobalData.CommonConfig.English)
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

            var efem = EFEMConfigVM!.EFEM;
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

        private void ReadUserDB()
        {
            var Userlist = GetUserDB();
            UserCards.Clear();
            foreach (var user in Userlist)
            {
                var card = new UserCardViewModel
                {
                    SvgPathData = GetSvgPath(),
                    UserInfo = user,
                    EditUser = new RelayCommand(() => EditUser(user)),
                    DeldateUser = new RelayCommand(() => DeleteUser(user)),
                };
                UserCards.Add(card);
            }
        }


        /// <summary>
        /// 获取用户等级对应的SVG路径数据
        /// </summary>
        /// <param name="userLevel"></param>
        /// <returns></returns>
        private string GetSvgPath()
        {
            return "pack://application:,,,/JZNB.AOI.Resource;component/Assets/Images/Admin.svg";
        }


        public List<UserInfo> GetUserDB()
        {
            var list = new List<UserInfo>();
            if (BaseDBService<UserInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
            {
                list = BaseDBService<UserInfo>.Instance!.AsQueryable().Includes(m => m.RoleInfo).ToList();
            }
            return list;
        }


        [RelayCommand]
        private void AddUser()
        {
            var dlg = NavService.Services!.GetRequiredService<IDialogService>();
            dlg.ShowCustomDialog<AddUserView, AddUserViewModel>(null, false);
            ReadUserDB();
        }


        [RelayCommand]
        private void ReadConfig()
        {
            switch (selectedItem.Tag)
            {
                case "EFEM":
                    var efem = BaseDBService<EFEMConfigInfo>.Instance!.AsQueryable().First();
                    if (efem != null)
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
                    break;
                case "ACS":
                    break;
                case "UserManager":
                    ReadUserDB();
                    break;
                default:
                    break;
            }
        }

        [RelayCommand]
        private void EditUser(UserInfo userInfo)
        {
            var dlg = NavService.Services!.GetRequiredService<IDialogService>();
            dlg.ShowCustomDialog<EditUserView, EditUserViewModel>(userInfo, false);
            ReadUserDB();
        }

        [RelayCommand]
        private void DeleteUser(UserInfo userinfo)
        {
            var res = MessageBox.Show("确认删除该用户？", "删除用户", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                //前面三个定义用户不让删除
                if (userinfo.UserId <= 3)
                {
                    LogService.Error("不能删除默认用户！", ModuleName);
                    return;
                }

                //确认删除的是否是当前用户
                if (GlobalData.CurrentUser?.UserId == userinfo.UserId)
                {
                    UserInfo? user = UserRoleManager.Instance.GetUser(1);
                    if (user != null)
                    {
                        //切换用户  默认登录admin用户
                        UserRoleManager.Instance.Login(user.UserName, user.Password);
                    }
                }

                UserRoleManager.Instance.DeleteUser(userinfo);
                ReadUserDB();
            }
        }

    }
}
