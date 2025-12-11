using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Alarm;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Alarm;
using JZNB.AOI.Service.User;
using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.Controls.ViewModels.User
{
    public partial class EditUserViewModel : DialogViewModelBase
    {
        private UserInfo userInfo;

        public UserInfo UserInfo
        {
            get { return userInfo; }
            set { userInfo = value; }
        }


        private string userName;
        public string UserName
        {
            get => userName;
            set { userName = value; OnPropertyChanged(); }
        }

        private string password;
        public string Password
        {
            get => password;
            set { password = value; OnPropertyChanged(); }
        }

        private string confirmPassword;
        public string ConfirmPassword
        {
            get => confirmPassword;
            set { confirmPassword = value; OnPropertyChanged(); }
        }

        [ObservableProperty]
        private bool enableRecipe;

        [ObservableProperty]
        private bool enableHistory;

        [ObservableProperty]
        private bool enableManual;

        [ObservableProperty]
        private bool enableConfig;




        public override void OnDialogOpened(object parameter)
        {
            if (parameter is UserInfo info)
            {
                UserInfo = info;
                UserName = UserInfo.UserName;         
                Password = UserInfo.Password;           
                ConfirmPassword = UserInfo.Password;    
                EnableConfig = UserInfo.RoleInfo?.EnableConfig ?? false;    
                EnableHistory = UserInfo.RoleInfo?.EnableHistory ?? false; 
                EnableManual = UserInfo.RoleInfo?.EnableManual ?? false;    
                EnableRecipe = UserInfo.RoleInfo?.EnableRecipe ?? false;    
            }
        }

        [RelayCommand]
        private void GrantAllPermissions()
        {
            EnableRecipe = true;
            EnableHistory = true;
            EnableManual = true;
            EnableConfig = true;
        }

        [RelayCommand]
        private void ResetPermissions()
        {
            EnableRecipe = false;
            EnableHistory = false;
            EnableManual = false;
            EnableConfig = false;
        }

        [RelayCommand]
        private void Save()
        {
            // 验证密码
            if (Password != ConfirmPassword)
            {
                IAlarmService alarmService = NavService.Services?.GetRequiredService<IAlarmService>();
                alarmService.AddAlarm(new AlarmMode
                {
                    AlarmType = AlarmType.OtherAlarm,
                    AlarmSource = AlarmSource.Software,
                    AlarmLevel = AlarmLevel.DataIntegrityWarning,
                    Message = "修改用户失败：两次输入的密码不一致！",
                });
                // 显示错误提示
                return;
            }

            UserInfo.UserName = UserName;
            UserInfo.Password = Password;
            UserInfo.RoleInfo ??= new RoleInfo();
            UserInfo.RoleInfo.EnableRecipe = EnableRecipe;
            UserInfo.RoleInfo.EnableManual = EnableManual;
            UserInfo.RoleInfo.EnableHistory = EnableHistory;
            UserInfo.RoleInfo.EnableConfig = EnableConfig;

            IUserService userService = NavService.Services?.GetRequiredService<IUserService>();
            userService.UpdateUser(UserInfo);

            CloseDialog(ButtonResult.OK);
        }

        [RelayCommand]
        private void Cancel()
        {
            CloseDialog(ButtonResult.Cancel);
        }
    }
}