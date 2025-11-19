using JZNB.AOI.Alarm.ViewModels;
using JZNB.AOI.Auto.ViewModel;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Log.ViewModels;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.ViewModels;
using JZNB.AOI.Main.Views;
using JZNB.AOI.Model;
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
using JZNB.AOI.Auto.ViewModel;
using JZNB.AOI.Controls.ViewModels.Job;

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
            InitDatabase();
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
            NavService.Container.AddSingleton<JobMonitorViewModel>();
            NavService.Container.AddSingleton<AlarmViewModel>();
            NavService.Container.AddSingleton<JobMonitorViewModel>();

        }
        void ModuleInit()
        {
            RecipeModule.RegisterModule();
        }
        /// <summary>
        /// 数据库初始化
        /// </summary>
        private void InitDatabase()
        {
            //SqlSugar 的 BaseDB 数据库创建（不存在则创建，存在则返回成功）
            var res = BaseDBService<UserInfo>.Instance!.CreateDatabase();
            if (!res)
            {
                var str = Utils.TryFindResource("CreateDbFailedStr", "Create Database Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }

            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                //TruncateTable: 清空表数据
                if (!BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(RoleInfo)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                    return;
                }
            }
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<UserInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
            {
                //TruncateTable: 清空表数据
                if (!BaseDBService<UserInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(UserInfo)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                    return;
                }
            }
            //根据 RoleInfo 模型特性创建对应表结构 
            BaseDBService<RoleInfo>.Instance!.Context.CodeFirst.InitTables<RoleInfo>();
            if (!BaseDBService<RoleInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }
            //AsInsertable:插入初始数据
            int num = BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
            {
                RoleName = "admin",
                EnableRecipe = true,
                EnableConfig = true,
                EnableHistory = true,
                EnableManual = true,
            }).ExecuteCommand();
            //判断插入是否成功
            if (num == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }

            //插入初始数据
            num = BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
            {
                RoleName = "operator",
                EnableHistory = false,
                EnableRecipe = false,
                EnableConfig = false,
                EnableManual = true,
            }).ExecuteCommand();
            //判断插入是否成功
            if (num == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }


            //根据 UserInfo 模型特性创建对应表结构
            BaseDBService<UserInfo>.Instance!.Context.CodeFirst.InitTables<UserInfo>();
            //判断表是否创建成功
            res = BaseDBService<UserInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false);
            if (!res)
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }
            //插入初始数据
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
            //插入初始数据
            num = BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
            {
                UserName = "operator",
                Password = "123",
                RoleId = 2
            }).ExecuteCommand();
            if (num == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }

            //CreateDatabase() : 创建日志数据库（不存在则创建，存在则返回成功）
            var okLogDb = LogDBService<LogInfo>.Instance!.CreateDatabase();
            if (!okLogDb)
            {
                var str = Utils.TryFindResource("CreateDbFailedStr", "Create Database Failed");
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
                    var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                    LogService.Instance.Error($"{str}:{thisMonthTable}", ModuleName);
                    return;
                }
            }

            //SqlSugar 的 JOB 数据库创建（不存在则创建，存在则返回成功）
            if (!JobDBService<ControlJob>.Instance!.CreateDatabase())
            {
                var str = Utils.TryFindResource("CreateDbFailedStr", "Create Database Failed");
                LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                return;
            }
            //IsAnyTable: 判断数据库中是否存在ControlJob表
            if (JobDBService<ControlJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ControlJob), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<ControlJob>.Instance!.Context.DbMaintenance.TruncateTable(nameof(ControlJob)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                    return;
                }
            }

            //SqlSugar 的 JOB 数据库创建（不存在则创建，存在则返回成功）
            if (!JobDBService<ControlJob>.Instance!.CreateDatabase())
            {
                var str = Utils.TryFindResource("CreateDbFailedStr", "Create Database Failed");
                LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                return;
            }
            //IsAnyTable: 判断数据库中是否存在ControlJob表
            if (JobDBService<ControlJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ControlJob), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<ControlJob>.Instance!.Context.DbMaintenance.TruncateTable(nameof(ControlJob)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                    return;
                }
            }

            //根据 ControlJob 模型特性创建对应表结构 
            JobDBService<ControlJob>.Instance!.Context.CodeFirst.InitTables<ControlJob>();
            if (!JobDBService<ControlJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ControlJob), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                return;
            }

           
            //IsAnyTable: 判断数据库中是否存在ProcessJob表
            if (JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ProcessJob), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.TruncateTable(nameof(ProcessJob)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr","Truncate Table Failed");
                    LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                    return;
                }
            }

            //根据 ProcessJob 模型特性创建对应表结构 
            JobDBService<ProcessJob>.Instance!.Context.CodeFirst.InitTables<ProcessJob>();
            if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ProcessJob), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                return;
            }

            //IsAnyTable: 判断数据库中是否存在CycleInfo表
            if (JobDBService<LotInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(LotInfo), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<LotInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(LotInfo)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr","Truncate Table Failed");
                    LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                    return;
                }
            }

            //根据 LotInfo 模型特性创建对应表结构 
            JobDBService<ProcessJob>.Instance!.Context.CodeFirst.InitTables<LotInfo>();
            if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(LotInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                return;
            }

            //IsAnyTable: 判断数据库中是否存在CycleInfo表
            if (JobDBService<CycleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(CycleInfo), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<CycleInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(CycleInfo)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:CycleInfo", ModuleName);
                    return;
                }
            }

            //根据 LotInfo 模型特性创建对应表结构 
            JobDBService<CycleInfo>.Instance!.Context.CodeFirst.InitTables<CycleInfo>();
            if (!JobDBService<CycleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(CycleInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:CycleInfo", ModuleName);
                return;
            }
            //根据 ControlJob 模型特性创建对应表结构 
            JobDBService<ControlJob>.Instance!.Context.CodeFirst.InitTables<ControlJob>();
            if (!JobDBService<ControlJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ControlJob), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                return;
            }

           
            //IsAnyTable: 判断数据库中是否存在ProcessJob表
            if (JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ProcessJob), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.TruncateTable(nameof(ProcessJob)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr","Truncate Table Failed");
                    LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                    return;
                }
            }

            //根据 ProcessJob 模型特性创建对应表结构 
            JobDBService<ProcessJob>.Instance!.Context.CodeFirst.InitTables<ProcessJob>();
            if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ProcessJob), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                return;
            }

            //IsAnyTable: 判断数据库中是否存在CycleInfo表
            if (JobDBService<LotInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(LotInfo), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<LotInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(LotInfo)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr","Truncate Table Failed");
                    LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                    return;
                }
            }

            //根据 LotInfo 模型特性创建对应表结构 
            JobDBService<ProcessJob>.Instance!.Context.CodeFirst.InitTables<LotInfo>();
            if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(LotInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                return;
            }

            //IsAnyTable: 判断数据库中是否存在CycleInfo表
            if (JobDBService<CycleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(CycleInfo), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<CycleInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(CycleInfo)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:CycleInfo", ModuleName);
                    return;
                }
            }

            //根据 LotInfo 模型特性创建对应表结构 
            JobDBService<CycleInfo>.Instance!.Context.CodeFirst.InitTables<CycleInfo>();
            if (!JobDBService<CycleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(CycleInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr","Create Table Failed");
                LogService.Instance.Error($"{str}:CycleInfo", ModuleName);
                return;
            }

            //CreateDatabase() : 创建报警数据库（不存在则创建，存在则返回成功）
            var okAlarmDb = AlarmDBService<AlarmMode>.Instance!.CreateDatabase();
            if (!okAlarmDb)
            {
                var str = Application.Current.TryFindResource("CreateDbFailedStr") as string ?? "Create Database Failed";
                LogService.Instance.Error($"{str}:AlarmMode", ModuleName);
                return;
            }
            // 获取数据库操作的上下文对象
            var ctxAlarm = AlarmDBService<AlarmMode>.Instance!.Context;
            //获取当前月份的报警表名称
            //SplitHelper<AlarmMode>：获取 AlarmMode 实体的分表辅助工具
            var thisMonth = ctxAlarm.SplitHelper<AlarmMode>().GetTableName(DateTime.Now);
            //判断当前月份的报警表是否存在
            if (!ctxAlarm.DbMaintenance.IsAnyTable(thisMonth, false))
            {
                //SplitTables()：指定对分表进行操作
                //InitTables<AlarmMode>()：根据 AlarmMode 实体的结构，创建对应的分表
                ctxAlarm.CodeFirst.SplitTables().InitTables<AlarmMode>();
                //再次判断当前月份的报警表是否创建成功
                if (!ctxAlarm.DbMaintenance.IsAnyTable(thisMonth, false))
                {
                    var str = Application.Current.TryFindResource("CreateTableFailedStr") as string ?? "Create Table Failed";
                    LogService.Instance.Error($"{str}:{thisMonth}", ModuleName);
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
