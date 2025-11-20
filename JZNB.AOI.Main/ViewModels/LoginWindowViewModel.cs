using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.Views;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Logging;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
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

        /// <summary>
        /// 错误信息
        /// </summary>
        [ObservableProperty]
        private string _ErrorMessage = "";


        /// <summary>
        /// LoginCommand
        /// </summary>
        /// <param name="win"></param>
        [RelayCommand]
        public void Login(Window win)
        {
            var pwd = UserModel.Password.Trim();
            var username = UserModel.UserName.Trim();
            //查询所有的用户信息
            var users = BaseDBService<UserInfo>.Instance!.AsQueryable().Includes(m => m.RoleInfo).ToList();
            if (users == null)
            {
                var str = Utils.TryFindResource("CannotFindUserStr","Can not find User");
                ErrorMessage = str;
                LogService.Instance.Error(str,ModuleName);
                return;
            }
            //检查用户名是否存在，不区分大小写
            var user = users.FirstOrDefault(m => m.UserName.ToUpper() == username.ToUpper());
            if (user == null)
            {
                var str = Utils.TryFindResource("CannotFindUserStr", "Can not find User");
                ErrorMessage = str;
                LogService.Instance.Error($"{str}: {username}",ModuleName);
                return;
            }
            //检查密码是否一致，不区分大小写
            if (pwd.ToUpper() != user.Password.ToUpper())
            {
                var str = Utils.TryFindResource("PasswordErrorStr", "Password is Error");
                ErrorMessage = str;
                LogService.Instance.Error(str,ModuleName);
                return;
            }
            GlobalData.CurrentUser = user;

            //登录成功，显示主窗体
            var MainWindow = NavService.Services?.GetRequiredService<MainWindow>();
            MainWindow?.Show();

            //关闭登录窗体
            Close(win);
        }

        public LoginWindowViewModel()
        {
            //调试模式自动输入用户名密码
#if DEBUG
            UserModel.UserName = "admin";
            UserModel.Password = "123";
#endif
        }

    }
}
