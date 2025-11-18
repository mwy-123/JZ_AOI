using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Log.ViewModels;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.ViewModels;
using JZNB.AOI.Main.Views;
using JZNB.AOI.Model.DbModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Dialog;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Logging;
using PHAI.SEMI.AOI.DAL;
using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Threading;
using JZNB.AOI.Recipe;
using JZNB.AOI.Auto.ViewModel;

namespace JZNB.AOI.Main
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public string ModuleName { get; set; } = "App";
        protected override void OnStartup(StartupEventArgs e)
        {
            LogService.Instance.Init();
            var str = Utils.TryFindResource<string>("AppStartStr","Application started");
            LogService.Instance.Info(str, ModuleName);
            //InitDatabase();
            AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            Exit += App_Exit;
            ModuleInit();
            RegisterServices();
            NavService.Build();

            if(new LoginWindow().ShowDialog()==true)
            {
                new MainWindow().ShowDialog();
            }
        }
        void RegisterServices()
        {
            NavService.Container.AddSingleton<MainWindowViewModel>();
            NavService.Container.AddSingleton<MainWindow>();

            NavService.Container.AddSingleton<LoginWindowViewModel>();
            NavService.Container.AddSingleton<RecipeViewModel>();

            NavService.Container.AddSingleton<AutoMainViewModel>();

            NavService.Container.AddKeyedSingleton<LoadPortViewModel>("LP1");
            NavService.Container.AddKeyedSingleton<LoadPortViewModel>("LP2");

            NavService.Container.AddSingleton<IDialogService, DialogService>();

            NavService.Container.AddSingleton<LogViewModel>();

        }
        void ModuleInit()
        {
            RecipeModule.RegisterModule();
        }
        private void InitDatabase()
        {

            var res = BaseDBService<UserInfo>.Instance!.CreateDatabase();
            if (!res)
            {
                var str = Utils.TryFindResource<string>("CreateDbFailedStr","Create Database Failed");
                LogService.Instance.Error($"{str}:UserInfo",ModuleName);
                return;
            }
            if (BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                if (!BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(RoleInfo)))
                {
                    var str = Utils.TryFindResource<string>("TruncateTableFailedStr","Truncate Table Failed");
                    LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                    return;
                }
            }
            if (BaseDBService<UserInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
            {

                if (!BaseDBService<UserInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(UserInfo)))
                {
                    var str = Utils.TryFindResource<string>("TruncateTableFailedStr","Truncate Table Failed");
                    LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                    return;
                }
            }

            BaseDBService<RoleInfo>.Instance!.Context.CodeFirst.InitTables<RoleInfo>();
            if (!BaseDBService<RoleInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                var str = Utils.TryFindResource<string>("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }
            int num = BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
            {
                RoleName = "admin",             
                EnableRecipe = true,
                EnableConfig = true,
                EnableHistory = true,
                EnableManual = true,
            }).ExecuteCommand();
            if (num == 0)
            {
                var str = Utils.TryFindResource<string>("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }
            num = BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
            {
                RoleName = "operator",               
                EnableHistory = false,
                EnableRecipe = false,
                EnableConfig = false,
                EnableManual = true,
            }).ExecuteCommand();
            if (num == 0)
            {
                var str = Utils.TryFindResource<string>("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }



            BaseDBService<UserInfo>.Instance!.Context.CodeFirst.InitTables<UserInfo>();

            res = BaseDBService<UserInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false);
            if (!res)
            {
                var str = Utils.TryFindResource<string>("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }
            num = BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
            {
                UserName = "admin",
                Password = "123",
                RoleId = 1
            }).ExecuteCommand();
            if (num == 0)
            {
                LogService.Instance.Error($"insert user failed");
                return;
            }
            num = BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
            {
                UserName = "operator",
                Password = "123",
                RoleId = 2
            }).ExecuteCommand();
            if (num == 0)
            {
                var str = Utils.TryFindResource<string>("InsertDataFailedStr","Insert Data Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }


            //CreateDatabase() : 创建日志数据库（不存在则创建，存在则返回成功）
            var okLogDb = LogDBService<LogInfo>.Instance!.CreateDatabase();
            if (!okLogDb)
            {
                var str = Application.Current.TryFindResource("CreateDbFailedStr") as string ?? "Create Database Failed";
                LogService.Instance.Error($"{str}:LogInfo", ModuleName);
                return;
            }
            // 获取数据库操作的上下文对象
            var ctxLog = LogDBService<LogInfo>.Instance!.Context;
            //获取当前月份的日志表名称
            //SplitHelper<LogInfo>：获取 LogInfo 实体的分表辅助工具
            var thisMonthTable = ctxLog.SplitHelper<LogInfo>().GetTableName(DateTime.Now);
            //判断当前月份的日志表是否存在
            if (!ctxLog.DbMaintenance.IsAnyTable(thisMonthTable, false))
            {
                //SplitTables()：指定对分表进行操作
                //InitTables<LogInfo>()：根据 LogInfo 实体的结构，创建对应的分表
                ctxLog.CodeFirst.SplitTables().InitTables<LogInfo>();
                //再次判断当前月份的日志表是否创建成功
                if (!ctxLog.DbMaintenance.IsAnyTable(thisMonthTable, false))
                {
                    var str = Application.Current.TryFindResource("CreateTableFailedStr") as string ?? "Create Table Failed";
                    LogService.Instance.Error($"{str}:{thisMonthTable}", ModuleName);
                    return;
                }
            }
        }

        private void App_Exit(object sender, ExitEventArgs e)
        {
            var str = Utils.TryFindResource<string>("UnhandledExceptionStr","Unhandled Exception");
            LogService.Instance.Info(str, "App");
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            Exception ex = e.Exception;
            var str = Utils.TryFindResource<string>("UnhandledExceptionStr","Unhandled Exception");
            string errorMsg = $"{str} : \r\n" + ex.Message + "\r\n" + ex.StackTrace;
            LogService.Instance.Error(errorMsg);
            this.Dispatcher.Invoke(new Action(() =>
            {
                var service = NavService.Services?.GetRequiredService<IDialogService>();
                if (service != null)
                {
                    str = Utils.TryFindResource<string>("ErrorStr", "Error");
                    service.ShowDialog(str!, errorMsg);
                }
            }));
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {

            Exception exp = (Exception)e.ExceptionObject;
            var str = Utils.TryFindResource<string>("UnhandledExceptionStr","Unhandled Exception");
            string errorMsg = $"{str} : \r\n" + exp.Message + "\r\n" + exp.StackTrace;
            LogService.Instance.Error(errorMsg);
            this.Dispatcher.Invoke(new Action(() =>
            {
                var service = NavService.Services?.GetRequiredService<IDialogService>();
                if (service != null)
                {
                    str = Utils.TryFindResource<string>("ErrorStr", "Error");
                    service.ShowDialog(str!, errorMsg);
                }
            }));

        }

       
    }

}
