using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.Views;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.User;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Logging;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Main.ViewModels
{
    /// <summary>
    /// 登录窗体对应的ViewModel
    /// </summary>
    public partial class LoginWindowViewModel : ViewModelBase
    {
        /// <summary>
        /// 模块名，打印log用
        /// </summary>
        public string ModuleName { get; set; } = "Login";

        /// <summary>
        /// 绑定输入的用户名，密码
        /// </summary>
        [ObservableProperty]
        private UserInfo _UserModel = new();

        IUserService UserService { get; }

        /// <summary>
        /// 错误信息
        /// </summary>
        [ObservableProperty]
        private string _ErrorMessage = "";


        /// <summary>
        /// 用户名列表（从数据库读取）
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<string> _UserNameList = new();

        /// <summary>
        /// 选中的用户名
        /// </summary>
        [ObservableProperty]
        private string _SelectedUserName = "";

        /// <summary>
        /// 是否为切换用户模式（区分首次登录和切换登录）
        /// </summary>
        public bool IsSwitchUserMode { get; set; } = false;


        /// <summary>
        /// 当选中用户名变化时，同步更新UserModel
        /// </summary>
        partial void OnSelectedUserNameChanged(string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                UserModel.UserName = value;
                // 切换用户时清空密码
                UserModel.Password = "";
                ErrorMessage = "";
            }
        }

        /// <summary>
        /// LoginCommand
        /// </summary>
        /// <param name="win"></param>
        [RelayCommand]
        public void Login(Window win)
        {
            // 清空错误信息
            ErrorMessage = "";

            // 验证输入
            if (string.IsNullOrWhiteSpace(SelectedUserName))
            {
                ErrorMessage = Utils.TryFindResource("SelectUserStr", "Please select a user");
                return;
            }

            if (string.IsNullOrWhiteSpace(UserModel.Password))
            {
                ErrorMessage = Utils.TryFindResource("EnterPasswordStr", "Please enter password");
                return;
            }


            // 调用登录验证
            var user = UserService.Login(SelectedUserName, UserModel.Password);

            if (user != null)
            {
                // 登录成功
                var str = Utils.TryFindResource("LoginSuccessStr", "Login successful");
                LogService.Instance?.Info($"{str}: {user.UserName}", ModuleName);

                win.DialogResult = true;
            }
            else
            {
                // 登录失败
                ErrorMessage = Utils.TryFindResource("LoginFailedStr", "Invalid username or password");
            }
        }

        public LoginWindowViewModel()
        {
            UserService = NavService.Services?.GetRequiredService<IUserService>();
            LoadUserNames();
#if DEBUG
            // 调试模式自动填充
            SelectedUserName = "admin";
            UserModel.Password = "123";
#endif
        }

        /// <summary>
        /// 从数据库加载用户名列表
        /// </summary>
        public void LoadUserNames()
        {
            try
            {
                UserNameList.Clear();

                var users = UserService.GetAllUsers();

                if (users != null && users.Count > 0)
                {
                    foreach (var user in users)
                    {
                        if (!string.IsNullOrEmpty(user.UserName))
                        {
                            UserNameList.Add(user.UserName);
                        }
                    }

                    // 默认选择 admin，如果不存在则选择第一个
                    if (UserNameList.Contains("admin"))
                    {
                        SelectedUserName = "admin";
                    }
                    else if (UserNameList.Count > 0)
                    {
                        SelectedUserName = UserNameList[0];
                    }
                }
                else
                {
                    LogService.Instance?.Warn("No users found in database", ModuleName);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance?.Error($"LoadUserNames Error: {ex.Message}", ModuleName);
                ErrorMessage = Utils.TryFindResource("LoadUserFailedStr", "Failed to load user list");
            }
        }

        /// <summary>
        /// 刷新用户列表（供外部调用）
        /// </summary>
        public void RefreshUserList()
        {
            LoadUserNames();
            // 清空密码和错误信息
            UserModel.Password = "";
            ErrorMessage = "";
        }
    }
}
