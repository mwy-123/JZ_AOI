using JZNB.AOI.Alarm.Service;
using JZNB.AOI.Alarm.ViewModels;
using JZNB.AOI.Auto.ViewModel;
using JZNB.AOI.Common;
using JZNB.AOI.Config.ViewModels;
using JZNB.AOI.Config.Views;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Job;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Controls.Views.EFEM;
using JZNB.AOI.Globals;
using JZNB.AOI.Log.ViewModels;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.ViewModels;
using JZNB.AOI.Main.Views;
using JZNB.AOI.Manual.MotionIO;
using JZNB.AOI.Model;
using JZNB.AOI.Model.DbModel;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Sequence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Logging;
using PHAI.SEMI.AOI.DAL;
using System.Configuration;
using System.Configuration.Internal;
using System.Data;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Threading;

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
            var str = Utils.TryFindResource<string>("AppStartStr", "Application started");
            LogService.Instance.Info(str, ModuleName);
            InitDatabase();
            AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            Exit += App_Exit;
            ModuleInit();
            RegisterServices();
            NavService.Build();
            InitHardware();
            MotionMgr.GetHandler().ReadCfgFromXml();
            //ACSCommunicationCore.GetHandler().Connect("");
            if (new LoginWindow().ShowDialog() == true)
            {
                new MainWindow().ShowDialog();

            }
        }
        private void InitHardware()
        {
            var str = "";

            #region efem
            var configInfo = BaseDBService<EFEMConfigInfo>.Instance!.AsQueryable().First();
            if (configInfo == null)
            {
                str = Utils.TryFindResource("ReadEFEMConfigFailedStr", "Read EFEM Config Failed");
                LogService.Instance.Error(str, ModuleName);
                return;
            }

            GlobalData.EFEM = configInfo;
            str = Utils.TryFindResource("StartInitEFEMStr", "Start to init efem");
            LogService.Instance.Info(str, "EFEM");
            var efem = NavService.Services?.GetRequiredService<IEfemService>();
            string ip = GlobalData.EFEM.IP;
            var port = GlobalData.EFEM.Port;
            efem!.Connect(ip, port);
            str = Utils.TryFindResource("EFEMConnectedStr", "EFEM connected");
            LogService.Instance.Info(str, "EFEM");
            #endregion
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

            NavService.Container.AddSingleton<IAlarmService, AlarmService>();
            NavService.Container.AddSingleton<ConfigMainViewModel>();
            NavService.Container.AddSingleton<LogViewModel>();
            NavService.Container.AddSingleton<AlarmViewModel>();
            NavService.Container.AddSingleton<JobMonitorViewModel>();
            NavService.Container.AddSingleton<EFEMConfigViewModel>();
            NavService.Container.AddSingleton<IEfemService, EFEMService>();
            NavService.Container.AddSingleton<ISequenceService, SequenceService>();
            NavService.Container.AddSingleton<EFEMConfigViewModel>();
            NavService.Container.AddSingleton<ConfigMainViewModel>();
            NavService.Container.AddSingleton<EFEMControlViewModel>();

            NavService.Container.AddTransient<AddUserView>();
            NavService.Container.AddTransient<AddUserViewModel>();

            NavService.Container.AddTransient<EditUserView>();
            NavService.Container.AddTransient<EditUserViewModel>();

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

            #region RoleInfo_UserInfo
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                //TruncateTable: 清空表数据
                //if (!BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(RoleInfo)))
                //{
                //    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                //    LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                //    return;
                //}
            }
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<UserInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
            {
                ////TruncateTable: 清空表数据
                //if (!BaseDBService<UserInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(UserInfo)))
                //{
                //    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                //    LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                //    return;
                //}
            }
            //根据 RoleInfo 模型特性创建对应表结构 
            BaseDBService<RoleInfo>.Instance!.Context.CodeFirst.InitTables<RoleInfo>();
            if (!BaseDBService<RoleInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }
            var isExistadmin = BaseDBService<RoleInfo>.Instance.Context.Queryable<RoleInfo>().Where(r => r.RoleName == "admin").First();
            if (isExistadmin == null)
            {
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
            }

            //判断数据库里面是否有 Engineer
            var isExistEngineer = BaseDBService<RoleInfo>.Instance.Context.Queryable<RoleInfo>().Where(r => r.RoleName == "Engineer").First();
            if (isExistEngineer == null)
            {
                //AsInsertable:插入初始数据
                int num = BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
                {
                    RoleName = "Engineer",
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
            }

            //判断数据库里面是否有 operator
            var isExistoperator = BaseDBService<RoleInfo>.Instance.Context.Queryable<RoleInfo>().Where(r => r.RoleName == "operator").First();
            if (isExistoperator == null)
            {
                //插入初始数据
                int num = BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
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


             var isuseradmin = BaseDBService<UserInfo>.Instance.Context.Queryable<UserInfo>().Where(s => s.UserName == "admin").First();
            if (isuseradmin == null)
            {
                int num = BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
                {
                    UserName = "admin",
                    Password = "123",
                    UserLevel = UserLevel.Admin,
                    RoleId = 1
                }).ExecuteCommand();
                if (num == 0)
                {
                    LogService.Instance.Error($"insert user failed");
                    return;
                }
            }

            var isuserEngineer = BaseDBService<UserInfo>.Instance.Context.Queryable<UserInfo>().Where(s => s.UserName == "Engineer").First();
            if (isuserEngineer == null)
            {
                int num = BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
                {
                    UserName = "Engineer",
                    Password = "123",
                    UserLevel = UserLevel.Engineer,
                    RoleId = 2
                }).ExecuteCommand();
                if (num == 0)
                {
                    LogService.Instance.Error($"insert user failed");
                    return;
                }
            }

            var isuseroperator = BaseDBService<UserInfo>.Instance.Context.Queryable<UserInfo>().Where(s => s.UserName == "operator").First();
            if (isuseroperator == null)
            {
                //插入初始数据
                int num = BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
                {
                    UserName = "operator",
                    Password = "123",
                    UserLevel = UserLevel.Operator,
                    RoleId = 3
                }).ExecuteCommand();
                if (num == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                    return;
                }
            }
            #endregion

            #region EFEMConfigInfo
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<EFEMConfigInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(EFEMConfigInfo), false))
            {
                //TruncateTable: 清空表数据
                if (!BaseDBService<EFEMConfigInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(EFEMConfigInfo)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:EFEMConfigInfo", ModuleName);
                    return;
                }
            }
            //根据 EFEMConfigInfo 模型特性创建对应表结构
            BaseDBService<EFEMConfigInfo>.Instance!.Context.CodeFirst.InitTables<EFEMConfigInfo>();
            if (!BaseDBService<EFEMConfigInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(EFEMConfigInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:EFEMConfigInfo", ModuleName);
                return;
            }
            if(BaseDBService<EFEMConfigInfo>.Instance!.AsInsertable(new EFEMConfigInfo()).ExecuteCommand()==0)            
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }
            #endregion


            #region LogInfo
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
            #endregion

            #region ControlJob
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
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:ControlJob", ModuleName);
                return;
            }

            #endregion

            #region ProcessJob
            //IsAnyTable: 判断数据库中是否存在ProcessJob表
            if (JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ProcessJob), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.TruncateTable(nameof(ProcessJob)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                    return;
                }
            }

            //根据 ProcessJob 模型特性创建对应表结构 
            JobDBService<ProcessJob>.Instance!.Context.CodeFirst.InitTables<ProcessJob>();
            if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ProcessJob), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:ProcessJob", ModuleName);
                return;
            }
            #endregion

            #region LotInfo
            //IsAnyTable: 判断数据库中是否存在CycleInfo表
            if (JobDBService<LotInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(LotInfo), false))
            {
                //TruncateTable: 清空表数据
                if (!JobDBService<LotInfo>.Instance!.Context.DbMaintenance.TruncateTable(nameof(LotInfo)))
                {
                    var str = Utils.TryFindResource("TruncateTableFailedStr", "Truncate Table Failed");
                    LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                    return;
                }
            }

            //根据 LotInfo 模型特性创建对应表结构 
            JobDBService<ProcessJob>.Instance!.Context.CodeFirst.InitTables<LotInfo>();
            if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(LotInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:LotInfo", ModuleName);
                return;
            }
            #endregion 

            #region CycleInfo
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
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:CycleInfo", ModuleName);
                return;
            }
            #endregion



            // 获取数据库操作的上下文对象
            var ctxAlarm = BaseDBService<AlarmMode>.Instance!.Context;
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
            var str = Utils.TryFindResource<string>("UnhandledExceptionStr", "Unhandled Exception");
            LogService.Instance.Info(str, "App");

            //统一取消所有报警订阅
            AlarmManager.Instance.UnsubscribeAll();
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            Exception ex = e.Exception;
            var str = Utils.TryFindResource<string>("UnhandledExceptionStr", "Unhandled Exception");
            string errorMsg = $"{str} : \r\n" + ex.Message + "\r\n" + ex.StackTrace;
            LogService.Instance.Error(errorMsg, "App");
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
            var str = Utils.TryFindResource<string>("UnhandledExceptionStr", "Unhandled Exception");
            string errorMsg = $"{str} : \r\n" + exp.Message + "\r\n" + exp.StackTrace;
            LogService.Instance.Error(errorMsg, "App");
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
