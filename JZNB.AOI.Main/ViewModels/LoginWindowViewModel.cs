using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.Global;
using JZNB.AOI.Main.Views;
using JZNB.AOI.Model.DbModel;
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
    public partial class LoginWindowViewModel : ViewModelBase
    {
        public string ModuleName { get; set; } = "Login";

        [ObservableProperty]
        private UserInfo _UserModel = new();
        [ObservableProperty]
        private string _ErrorMessage = "";

        [RelayCommand]
        public void Login(Window win)
        {
            var pwd = UserModel.Password.Trim();
            var username = UserModel.UserName.Trim();
            var users = BaseDBService<UserInfo>.Instance!.AsQueryable().Includes(m => m.RoleInfo).ToList();
            if (users == null)
            {
                var str = Application.Current.TryFindResource("CannotFindUserStr") as string ?? "Can not find User";
                ErrorMessage = str;
                LogService.Instance.Error(str,ModuleName);
                return;
            }
            var user = users.FirstOrDefault(m => m.UserName.ToUpper() == username.ToUpper());
            if (user == null)
            {
                var str = Application.Current.TryFindResource("CannotFindUserStr") as string ?? "Can not find User";
                ErrorMessage = str;
                LogService.Instance.Error($"{str}: {username}",ModuleName);
                return;
            }
            if (pwd.ToUpper() != user.Password.ToUpper())
            {
                var str = Application.Current.TryFindResource("PasswordErrorStr") as string ?? "Password is Error";
                ErrorMessage = str;
                LogService.Instance.Error(str,ModuleName);
                return;
            }
            Globals.CurrentUser = user;
            var MainWindow = NavService.Services?.GetRequiredService<MainWindow>();
            MainWindow?.Show();
            Close(win);
        }

        public LoginWindowViewModel()
        {
#if DEBUG
            UserModel.UserName = "admin";
            UserModel.Password = "123";
#endif
        }

    }
}
