using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.User;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.User;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;

namespace JZNB.AOI.Controls.ViewModels.User
{
    public partial class UserManageViewModel :ViewModelBase
    {
        public string ModuleName { get; set; } = "UserManager";

        /// <summary>
        /// 用户列表集合
        /// </summary>
        public ObservableCollection<UserCardViewModel> UserCards { get; } = new();

        /// <summary>
        /// 搜索文本
        /// </summary>
        [ObservableProperty]
        private string searchText;

        IUserService UserService { get; }


        public UserManageViewModel()
        {
            ReadUserDB();

           UserService = NavService.Services?.GetRequiredService<IUserService>();
        }

        /// <summary>
        /// 刷新用户列表
        /// </summary>
        [RelayCommand]
        public void RefreshUsers()
        {
            ReadUserDB();
        }

        /// <summary>
        /// 读取用户数据库
        /// </summary>
        public void ReadUserDB()
        {
            var userList = GetUserDB();
            UserCards.Clear();
            foreach (var user in userList)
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
        private string GetSvgPath()
        {
            return "pack://application:,,,/JZNB.AOI.Resource;component/Assets/Images/Admin.svg";
        }

        /// <summary>
        /// 获取用户数据库列表
        /// </summary>
        public List<UserInfo> GetUserDB()
        {
            var list = new List<UserInfo>();
            if (BaseDBService<UserInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
            {
                list = BaseDBService<UserInfo>.Instance!.AsQueryable().Includes(m => m.RoleInfo).ToList();
            }
            return list;
        }

        /// <summary>
        /// 添加用户
        /// </summary>
        [RelayCommand]
        private void AddUser()
        {
            var dlg = NavService.Services!.GetRequiredService<IDialogService>();
            dlg.ShowCustomDialog<AddUserView, AddUserViewModel>(null, false);
            ReadUserDB();
        }

        /// <summary>
        /// 编辑用户
        /// </summary>
        [RelayCommand]
        private void EditUser(UserInfo userInfo)
        {
            var dlg = NavService.Services!.GetRequiredService<IDialogService>();
            dlg.ShowCustomDialog<EditUserView, EditUserViewModel>(userInfo, false);
            ReadUserDB();
        }

        /// <summary>
        /// 删除用户
        /// </summary>
        [RelayCommand]
        private void DeleteUser(UserInfo userInfo)
        {
            var res = MessageBox.Show("确认删除该用户？", "删除用户", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                // 前面三个定义用户不让删除
                if (userInfo.UserId <= 3)
                {
                    LogService.Error("不能删除默认用户！", ModuleName);
                    return;
                }

                // 确认删除的是否是当前用户
                if (GlobalData.CurrentUser?.UserId == userInfo.UserId)
                {
                    UserInfo? user = UserService.GetUser(1);
                    if (user != null)
                    {
                        // 切换用户 默认登录admin用户
                        UserService.Login(user.UserName, user.Password);
                    }
                }

                UserService.DeleteUser(userInfo);
                ReadUserDB();
            }
        }
    }
}
