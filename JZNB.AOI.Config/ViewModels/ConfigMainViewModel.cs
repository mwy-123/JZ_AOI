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
        /// <summary>
        /// 分级视图：管理员
        /// </summary>
        public ICollectionView AdminUsersView { get; }

        /// <summary>
        /// 分级视图：工程师
        /// </summary>
        public ICollectionView EngineerUsersView { get; }

        /// <summary>
        /// 分级视图：操作员
        /// </summary>
        public ICollectionView OperatorUsersView { get; }

        [ObservableProperty]
        private string searchText;

        [ObservableProperty]
        private UserLevel? filterLevel;


        public ObservableCollection<UserLevel> UserLevels { get; } = new ObservableCollection<UserLevel>
        {
            UserLevel.Admin,
            UserLevel.Engineer,
            UserLevel.Operator
        };

        EFEMConfigViewModel EFEMConfigVM;
        public ConfigMainViewModel(EFEMConfigViewModel eFEMConfigViewModel)
        {
            AdminUsersView = new ListCollectionView(UserCards);
            EngineerUsersView = new ListCollectionView(UserCards);
            OperatorUsersView = new ListCollectionView(UserCards);

            AdminUsersView.Filter = o =>
            {
                var u = (UserCardViewModel)o;
                return u.UserLevel == UserLevel.Admin;
            };

            EngineerUsersView.Filter = o =>
            {
                var u = (UserCardViewModel)o;
                return u.UserLevel == UserLevel.Engineer;
            };

            OperatorUsersView.Filter = o =>
            {
                var u = (UserCardViewModel)o;
                return u.UserLevel == UserLevel.Operator;
            };
            ReadUserDB();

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

        private void ReadUserDB()
        {
            var Userlist = GetUserDB();
            UserCards.Clear();
            foreach (var user in Userlist)
            {
                var card = new UserCardViewModel
                {
                    UserName = user.UserName,
                    SvgPathData = GetSvgPathByLevel(user.UserLevel),
                    UserLevel = user.UserLevel,
                    EditUser = new RelayCommand(() => EditUser(user)),
                    DeldateUser = new RelayCommand(() => DeleteUser(user)),
                };
                UserCards.Add(card);
            }
            RefreshAllUserViews();
        }


        /// <summary>
        /// 获取用户等级对应的SVG路径数据
        /// </summary>
        /// <param name="userLevel"></param>
        /// <returns></returns>
        private string GetSvgPathByLevel(UserLevel userLevel)
        {
            string path = string.Empty;
            switch (userLevel)
            {
                case UserLevel.Admin:
                    path = "pack://application:,,,/JZNB.AOI.Resource;component/Assets/Images/Admin.svg";
                    break;
                case UserLevel.Engineer:
                    path = "pack://application:,,,/JZNB.AOI.Resource;component/Assets/Images/Engineer.svg";
                    break;
                case UserLevel.Operator:
                    path = "pack://application:,,,/JZNB.AOI.Resource;component/Assets/Images/Operator.svg";
                    break;
            }
            return path;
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
        private void AddUser(UserLevel userLevel)
        {
            var dlg = NavService.Services!.GetRequiredService<IDialogService>();
            dlg.ShowCustomDialog<AddUserView, AddUserViewModel>(userLevel, false);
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
        private void DeleteUser(UserInfo u)
        {
            var res = MessageBox.Show("确认删除该用户？", "删除用户", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                UserRoleManager.Instance.DeleteUser(u);
                ReadUserDB();
            }
        }

        private void RefreshAllUserViews()
        {
            AdminUsersView.Refresh();
            EngineerUsersView.Refresh();
            OperatorUsersView.Refresh();
        }

    }
}
