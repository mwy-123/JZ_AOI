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
    public partial class AddUserViewModel : DialogViewModelBase
    {
        public ObservableCollection<UserLevel> UserLevels { get; } = new()
    {
            UserLevel.Admin,
            UserLevel.Engineer,
            UserLevel.Operator
    };

        private UserLevel selectuserLevel;

        public UserLevel SelectUserLevel
        {
            get { return selectuserLevel; }
            set { selectuserLevel = value; OnPropertyChanged(); }
        }

        private string userName;

        public string UserName
        {
            get { return userName; }
            set { userName = value; OnPropertyChanged(); }
        }

        private string passWord;

        public string PassWord
        {
            get { return passWord; }
            set { passWord = value; OnPropertyChanged(); }
        }


        private string confirmPassWord;

        public string ConfirmPassWord
        {
            get { return confirmPassWord; }
            set { confirmPassWord = value; OnPropertyChanged(); }
        }


        private bool isDeleted;

        public bool IsDeleted
        {
            get { return isDeleted; }
            set { isDeleted = value; OnPropertyChanged(); }
        }

        private bool isEnableRecipe;

        public bool IsEnableRecipe
        {
            get { return isEnableRecipe; }
            set { isEnableRecipe = value; OnPropertyChanged(); }
        }

        private bool isEnableHistory;

        public bool IsEnableHistory
        {
            get { return isEnableHistory; }
            set { isEnableHistory = value; OnPropertyChanged(); }
        }

        private bool isEnableManual;

        public bool IsEnableManual
        {
            get { return isEnableManual; }
            set { isEnableManual = value; OnPropertyChanged(); }
        }

        private bool isEnableConfig;

        public bool IsEnableConfig
        {
            get { return isEnableConfig; }
            set { isEnableConfig = value; OnPropertyChanged(); }
        }


        [RelayCommand]
        public void CreateUser()
        {
            if (PassWord != ConfirmPassWord)
            {
                LogService.Instance.Error("两次输入的密码不一致！", "CreateUser");
                return;
            }
            if (UserName.IsNullOrEmpty())
            {
                LogService.Instance.Error("用户名为空！", "CreateUser");
                return;
            }

            //检查表是否存在
            if (!BaseDBService<UserInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
            {
                BaseDBService<UserInfo>.Instance!.Context.CodeFirst.InitTables<UserInfo>();
            }

            if (!BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                BaseDBService<RoleInfo>.Instance!.Context.CodeFirst.InitTables<RoleInfo>();
            }

            var isUserName = BaseDBService<UserInfo>.Instance.Context.Queryable<UserInfo>().Where(r => r.UserName == this.UserName).First();
            if (isUserName != null)
            {
                LogService.Instance.Error("用户名已存在！", "CreateUser");
                return;
            }

            //先插入权限表格  让UserInfo 和 RoleInfo 可以关联起来
            RoleInfo roleInfo = new RoleInfo()
            {
                RoleName = UserName,
                EnableRecipe = IsEnableRecipe,
                EnableHistory = IsEnableHistory,
                EnableManual = IsEnableManual,
                EnableConfig = IsEnableConfig,
                IsDeleted = IsDeleted
            };

            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<RoleInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                //AsInsertable:插入初始数据
                int num = BaseDBService<RoleInfo>.Instance!.AsInsertable(roleInfo).ExecuteCommand();
                //判断插入是否成功
                if (num == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:RoleInfo", "CreateUser");
                    return;
                }
            }

            var roleInfoID = BaseDBService<RoleInfo>.Instance.Context.Queryable<RoleInfo>().Where(r => r.RoleName == this.UserName).First();
            if (roleInfoID != null)
            {
                UserInfo userinfo = new UserInfo()
                {
                    UserName = UserName,
                    Password = PassWord,
                    UserLevel = SelectUserLevel,
                    RoleId = roleInfoID.RoleId,
                    IsDeleted = IsDeleted,
                    RoleInfo = roleInfo
                };
                //IsAnyTable: 判断数据库中是否存在某张表
                if (BaseDBService<UserInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
                {
                    //AsInsertable:插入初始数据
                    int num = BaseDBService<UserInfo>.Instance!.AsInsertable(userinfo).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:RoleInfo", "CreateUser");
                        return;
                    }
                }
            }
            CloseDialog(ButtonResult.OK);
        }

        [RelayCommand]
        public void UserLevelChanged()
        {
            switch (SelectUserLevel)
            {
                case UserLevel.Admin:

                case UserLevel.Engineer:
                    IsDeleted = true;
                    IsEnableRecipe = true;
                    IsEnableHistory = true;
                    IsEnableManual = true;
                    IsEnableConfig = true;
                    break;
                case UserLevel.Operator:
                    IsDeleted = false;
                    IsEnableRecipe = false;
                    IsEnableHistory = false;
                    IsEnableManual = false;
                    IsEnableConfig = false;
                    break;
            }
        }

        [RelayCommand]
        public void Confirm()
        {
            CloseDialog(ButtonResult.OK);
        }

        public override void CloseDialog(ButtonResult dialogResulst = ButtonResult.None)
        {
            base.CloseDialog(dialogResulst);
        }

        public override void OnDialogOpened(object parameter)
        {
            if (parameter is UserLevel level)
            {
                SelectUserLevel = level;
            }
        }
    }
}
