using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Config.Views;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Input;

namespace JZNB.AOI.Config.ViewModels
{
    public partial class EditUserViewModel : DialogViewModelBase
    {
        #region IDialogAware 实现

        public void OnDialogOpened(object parameter)
        {
            // 接收传入的 UserInfo 参数
            if (parameter is UserInfo user)
            {
                LoadUser(user);
            }
        }

        public void OnDialogClosing()
        {
            // 窗口关闭前的处理（如有需要）
        }

        public void OnDialogClosed()
        {
            // 窗口关闭后的处理（如有需要）
        }

        #endregion

        #region 用户属性

        [ObservableProperty]
        private int _userId;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private string _userName = string.Empty;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private string _password = string.Empty;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private string _confirmPassword = string.Empty;

        [ObservableProperty]
        private bool _isDeleted;

        #endregion

        #region 角色权限属性

        [ObservableProperty]
        private int _roleId;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        private string _roleName = string.Empty;

        [ObservableProperty]
        private bool _enableRecipe;

        [ObservableProperty]
        private bool _enableHistory;

        [ObservableProperty]
        private bool _enableManual;

        [ObservableProperty]
        private bool _enableConfig;

        [ObservableProperty]
        private bool _roleIsDeleted;

        #endregion

        #region 其他属性

        [ObservableProperty]
        private string _errorMessage = string.Empty;

        /// <summary>
        /// 保存修改后的用户信息（供外部获取）
        /// </summary>
        public UserInfo? ResultUser { get; private set; }

        /// <summary>
        /// 保存修改后的角色信息（供外部获取）
        /// </summary>
        public RoleInfo? ResultRole { get; private set; }

        #endregion

        #region 构造函数

        public EditUserViewModel()
        {
            // 无参构造函数，供依赖注入使用
        }

        #endregion

        #region 私有方法

        private void LoadUser(UserInfo user)
        {
            UserId = user.UserId;
            UserName = user.UserName;
            Password = user.Password;
            ConfirmPassword = user.Password;
            IsDeleted = user.IsDeleted;

            if (user.RoleInfo != null)
            {
                RoleId = user.RoleInfo.RoleId;
                RoleName = user.RoleInfo.RoleName;
                EnableRecipe = user.RoleInfo.EnableRecipe;
                EnableHistory = user.RoleInfo.EnableHistory;
                EnableManual = user.RoleInfo.EnableManual;
                EnableConfig = user.RoleInfo.EnableConfig;
                RoleIsDeleted = user.RoleInfo.IsDeleted;
            }
        }

        private bool ValidateInput()
        {
            ErrorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(UserName))
            {
                ErrorMessage = "用户名不能为空";
                return false;
            }

            if (UserName.Length < 3)
            {
                ErrorMessage = "用户名至少需要3个字符";
                return false;
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "密码不能为空";
                return false;
            }

            if (Password.Length < 6)
            {
                ErrorMessage = "密码至少需要6个字符";
                return false;
            }

            if (Password != ConfirmPassword)
            {
                ErrorMessage = "两次输入的密码不一致";
                return false;
            }

            if (string.IsNullOrWhiteSpace(RoleName))
            {
                ErrorMessage = "角色名称不能为空";
                return false;
            }

            return true;
        }

        private UserInfo GetUserInfo()
        {
            return new UserInfo
            {
                UserId = UserId,
                UserName = UserName,
                Password = Password,
                RoleId = RoleId,
                IsDeleted = IsDeleted,
                RoleInfo = GetRoleInfo()
            };
        }

        private RoleInfo GetRoleInfo()
        {
            return new RoleInfo
            {
                RoleId = RoleId,
                RoleName = RoleName,
                EnableRecipe = EnableRecipe,
                EnableHistory = EnableHistory,
                EnableManual = EnableManual,
                EnableConfig = EnableConfig,
                IsDeleted = RoleIsDeleted
            };
        }

        #endregion

        #region 命令

        [RelayCommand(CanExecute = nameof(CanSave))]
        private void Save()
        {
            if (!ValidateInput()) return;

            // 保存结果
            ResultUser = GetUserInfo();
            ResultRole = GetRoleInfo();

        }

        private bool CanSave() =>
            !string.IsNullOrWhiteSpace(UserName) &&
            !string.IsNullOrWhiteSpace(Password) &&
            !string.IsNullOrWhiteSpace(ConfirmPassword) &&
            !string.IsNullOrWhiteSpace(RoleName);

        [RelayCommand]
        private void Cancel()
        {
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

        #endregion
    }
}
