using Dm.util;
using JZNB.AOI.Alarm.ViewModels;
using JZNB.AOI.Auto.ViewModel;
using JZNB.AOI.Common;
using JZNB.AOI.Config.ViewModels;
using JZNB.AOI.Config.Views;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Controls.ViewModels.CameraDebugCali;
using JZNB.AOI.Controls.ViewModels.Common;
using JZNB.AOI.Controls.ViewModels.Data;
using JZNB.AOI.Controls.ViewModels.EAP;
using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Job;
using JZNB.AOI.Controls.ViewModels.Motion;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Controls.ViewModels.Sensor;
using JZNB.AOI.Controls.ViewModels.Tower;
using JZNB.AOI.Controls.ViewModels.Turret;
using JZNB.AOI.Controls.ViewModels.User;
using JZNB.AOI.Controls.Views.Camera;
using JZNB.AOI.Controls.Views.CameraDebugCali;
using JZNB.AOI.Controls.Views.Common;
using JZNB.AOI.Controls.Views.EFEM;
using JZNB.AOI.Controls.Views.Job;
using JZNB.AOI.Controls.Views.Recipe;
using JZNB.AOI.Controls.Views.User;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Globals.Map;
using JZNB.AOI.Globals.Result;
using JZNB.AOI.Log.ViewModels;
using JZNB.AOI.Logging;
using JZNB.AOI.Main.ViewModels;
using JZNB.AOI.Main.Views;
using JZNB.AOI.Manual.ViewModels;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Alarm;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.NinePointCali;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using JZNB.AOI.Model.DbModel;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.EAP;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Model.DbModel.Job.EAP;
using JZNB.AOI.Model.DbModel.Tower;
using JZNB.AOI.Model.Light;
using JZNB.AOI.Model.Map;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.Model.Recipe;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe;
using JZNB.AOI.Recipe.DieGapOpreation;
using JZNB.AOI.Recipe.Crack.ViewModels;
using JZNB.AOI.Recipe.DieShiftModule;
using JZNB.AOI.Service.Alarm;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.EAP;
using JZNB.AOI.Service.EFEM;
using JZNB.AOI.Service.Light;
using JZNB.AOI.Service.Measure;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.Sequence;
using JZNB.AOI.Service.Turret;
using JZNB.AOI.Service.User;
using Microsoft.Extensions.DependencyInjection;
using Secs4Net;
using SqlSugar;
using System.IO.Ports;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using EventInfo = JZNB.AOI.Model.DbModel.Job.EAP.EventInfo;
using JZNB.AOI.Service.Recipe.Crack;
using JZNB.AOI.Service.Recipe;
using JZNB.AOI.Service.Recipe.Theta;
using JZNB.AOI.Service.Recipe.Offset;
using JZNB.AOI.Service.Recipe.DieShiftRecipe;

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
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            LogService.Instance.Init();
            var str = Utils.TryFindResource<string>("AppStartStr", "Application Started");
            LogService.Instance.Info(str, ModuleName);
            //InitDatabase();//默认屏蔽掉
            InitGlobalData();
            AppDomain.CurrentDomain.UnhandledException += new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            Exit += App_Exit;
            ModuleInit();
            RegisterServices();
            NavService.Build();
            InitHardware();
            StartApplication();
        }

        /// <summary>
        /// 从数据库获取全局配置
        /// </summary>
        public void InitGlobalData()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

            #region TestCode
            //dxm
            //GlobalData.MapFileHelper = new SINFMapFileHelper();
            //GlobalData.MapFileHelper = new MTHMapFileHelper();
            //GlobalData.MapFileHelper.SetBinCodes();
            //var result = GlobalData.MapFileHelper!.LoadMapFromFile(@"E:\Backup\项目\ab1项目\导入map\MTH796-01-G7.txt", out MapEntity map);
            //var result = GlobalData.MapFileHelper!.LoadMapFromFile(@"E:\Backup\项目\ab1项目\导入map\333.sinf", out MapEntity map);

            //result = GlobalData.MapFileHelper!.SaveMapToFile(@"E:\Backup\项目\ab1项目\导入map\test.txt", map);

            //List<DieShiftResultInfo> results = new List<DieShiftResultInfo>();

            //for (int i = 1; i <= 10; i++)
            //{
            //    results.add(new DieShiftResultInfo()
            //    {
            //        Time = DateTime.Now,
            //        DieNo = i,
            //        Methods = "CenterOffsetAndAngle",
            //        ReferencePoint1="0001",
            //        ReferencePoint2="0002",
            //        MeasurePoint1="0001",
            //        MeasurePoint2="0002",
            //        Result = true,
            //        DeltaXBase = -6.91,
            //        DeltaYBase = 20.87,
            //        DeltaRBase = -0.84386,
            //        DeltaDistanceBase = 0,
            //        DeltaXRange = 5,
            //        DeltaYRange = 5,
            //        DeltaRRange = 0.2,
            //        DeltaDistanceRange = 5,
            //        DeltaX = -7.51,
            //        DeltaY = 21.7,
            //        DeltaR = -0.83823,
            //        DeltaDistance = 22.9627981744386,
            //        XOffset = -0.6,
            //        YOffset = 0.83,
            //        ROffset = 0.00563,
            //        DistanceOffset = 1.02416
            //    });
            //}
            //DieShiftResultHelper.SaveResultToCsv(results, @"D:\test.csv");




            #endregion

            #region Common
            var commonConfig = BaseDBService<CommonConfigInfo>.Instance!.AsQueryable().First();
            if (commonConfig == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
                LogService.Instance.Error($"{str} Common");
                return;
            }
            GlobalData.CommonConfig = commonConfig;
            LogService.Instance.Info($"CheckEFEMIOEnable is {GlobalData.CommonConfig.CheckEFEMIOEnable}");  
            #endregion

            #region EFEM
            var efemConfig = BaseDBService<EFEMConfigInfo>.Instance!.AsQueryable().First();
            if (efemConfig == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
                LogService.Instance.Error($"{str} EFEM Config");
                return;
            }
            GlobalData.EFEM = efemConfig;
            #endregion

            #region RotationCenterCaliResult
            var rotationCenterCaliResult = BaseDBService<RotationCenterCaliResult>.Instance!.AsQueryable().First();
            if (rotationCenterCaliResult == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
                LogService.Instance.Error($"{str} RotationCenterCaliResult Config");
                return;
            }
            GlobalData.RotationCenterCaliResult = rotationCenterCaliResult;
            #endregion

            #region Tower
            var towerConfig = BaseDBService<TowerConfigInfo>.Instance!.AsQueryable().ToList();
            if (towerConfig == null)
            {
                str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
                LogService.Instance.Error($"{str} Tower Config");
                return;
            }
            GlobalData.TowerConfigs.clear();
            GlobalData.TowerConfigs.AddRange(towerConfig);

            #endregion

            #region EAP
            GlobalData.EAPEvents = JobDBService<EventInfo>.Instance!.AsQueryable().ToList();
            GlobalData.EAPVariables = JobDBService<VariableInfo>.Instance!.AsQueryable().ToList();
            GlobalData.EAPEventReport = JobDBService<EventReportInfo>.Instance!.AsQueryable().ToList();
            GlobalData.EAPReports = JobDBService<ReportInfo>.Instance!.AsQueryable().ToList();
            GlobalData.EAPConfig = BaseDBService<EAPConfigInfo>.Instance!.AsQueryable().First();
            if (GlobalData.EAPConfig != null)
            {
                LogService.Instance.Debug(GlobalData.EAPConfig.toString(), ModuleName);
            }
            
            #endregion


            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

        }

        private void StartApplication()
        {
            var loginWindow = new LoginWindow();

            if (loginWindow.ShowDialog() == true)
            {
                var initWindow = NavService.Services!.GetRequiredService<InitWindow>();
                if(initWindow.ShowDialog()==true)
                {
                    // 初始化完成，创建并显示主窗口
                    var mainWindow = NavService.Services!.GetRequiredService<MainWindow>();
                    MainWindow = mainWindow; // 设置为应用程序主窗口
                    mainWindow.Show();
                }
               
            }
            else
            {
                // 用户取消登录，退出应用
                Shutdown();
            }
        }
        private void InitHardware()
        {
            var str = "";

            #region RotationCenterCaliResult
            //var rotationCali = BaseDBService<RotationCenterCaliResult>.Instance!.AsQueryable().First();
            //if (rotationCali == null)
            //{
            //    LogService.Instance.Error("未能找到旋转中心标定数据表", ModuleName);
            //    return;
            //}
            //GlobalData.RotationCenterCaliResult = rotationCali;

            #endregion

            #region SystemCaliData

            //var systemCaliData = BaseDBService<SystemCaliData>.Instance!
            //    .AsQueryable()
            //    .Includes(s => s.Cameras,
            //        c => c.LensCalibrationList)
            //    .First();


            var writeles = BaseDBService<LensCalibration>.Instance!
                .AsQueryable()
                .Where(l => l.CameraCaliId == 1)
                .ToList();

            var writecamera = BaseDBService<CameraCalibration>.Instance!
                .AsQueryable()
                .Where(c => c.CameraCaliId == 1)
                .First();

            writecamera.LensCalibrationList = writeles;

            var redles = BaseDBService<LensCalibration>.Instance!
                .AsQueryable()
                .Where(l => l.CameraCaliId == 2)
                .ToList();

            var redcamera = BaseDBService<CameraCalibration>.Instance!
                .AsQueryable()
                .Where(c => c.CameraCaliId == 2)
                .First();

            redcamera.LensCalibrationList = redles;

            var sohCalibration = BaseDBService<SohCalibration>.Instance!
            .AsQueryable()
            .First();

            SystemCaliData systemCali = new SystemCaliData();
            systemCali.Cameras.Add(writecamera);
            systemCali.Cameras.Add(redcamera);
            systemCali.Soh = sohCalibration;


            // 将完整数据赋值给全局变量
            GlobalData.SystemCaliData = systemCali;
            #endregion


          
            #region motion
            if (GlobalData.CommonConfig.ACSEnable)
            {
                GlobalData.MotionParams = BaseDBService<MotionParam>.Instance!.AsQueryable().ToList();
                GlobalData.AxisInfos = BaseDBService<AxisInfo>.Instance!.AsQueryable().ToList();
                var motion = NavService.Services?.GetRequiredService<IMotionService>();
                if (!motion!.Connect("10.0.0.100"))
                {
                    LogService.Instance.Error("ACS Connected Failed", "ACS");
                    return;
                }

                var tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eAxisName.X.toString());
                if (tmp == null)
                {
                    LogService.Instance.Error("Can not find axis X infomation");
                    return;
                }

                var axisX = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);


                tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eAxisName.Y.toString());
                if (tmp == null)
                {
                    LogService.Instance.Error("Can not find axis Y infomation");
                    return;
                }

                var axisY1 = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);

                tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eAxisName.Y2.toString());
                if (tmp == null)
                {
                    LogService.Instance.Error("Can not find axis Y infomation");
                    return;
                }
                var axisY2 = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);

                tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eAxisName.Z.toString());
                if (tmp == null)
                {
                    LogService.Instance.Error("Can not find axis Z infomation");
                    return;
                }

                var axisZ = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);

                tmp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == eAxisName.R.toString());
                if (tmp == null)
                {
                    LogService.Instance.Error("Can not find axis R infomation");
                    return;
                }

                var axisR = new MotionAxis(tmp.AxisNumber, tmp.HomeBufferIndex, tmp.AxisName);
                motion.SetAllAxises(axisX, axisY1, axisY2, axisZ, axisR);



                var para = GlobalData.MotionParams.FirstOrDefault(m => m.AxisName == eAxisName.X.toString() && m.Type == eType.HIGH.toString());
                if (para == null)
                {
                    LogService.Instance.Error("Can not find axis X parameter");
                    return;
                }
                motion!.AxisX!.SetParam(para);
                para = GlobalData.MotionParams.FirstOrDefault(m => m.AxisName == eAxisName.Y.toString() && m.Type == eType.HIGH.toString());
                if (para == null)
                {
                    LogService.Instance.Error("Can not find axis Y parameter");
                    return;
                }
                motion!.AxisY!.SetParam(para);
                motion!.AxisY2!.SetParam(para);
                para = GlobalData.MotionParams.FirstOrDefault(m => m.AxisName == eAxisName.Z.toString() && m.Type == eType.HIGH.toString());
                if (para == null)
                {
                    LogService.Instance.Error("Can not find axis Z parameter");
                    return;
                }
                motion!.AxisZ!.SetParam(para);
                para = GlobalData.MotionParams.FirstOrDefault(m => m.AxisName == eAxisName.R.toString() && m.Type == eType.HIGH.toString());
                if (para == null)
                {
                    LogService.Instance.Error("Can not find axis R parameter");
                    return;
                }
                motion!.AxisR!.SetParam(para);
            }
            #endregion

            #region Sensor
            var sensor = NavService.Services?.GetRequiredService<IHeightMeasureSensorService>();

            sensor.Connect("192.168.81.150");
            #endregion


        }
        void RegisterServices()
        {
            NavService.Container.AddSingleton<MainWindowViewModel>();
            NavService.Container.AddSingleton<MainWindow>();

            NavService.Container.AddSingleton<InitWindowViewModel>();
            NavService.Container.AddSingleton<InitWindow>();

            NavService.Container.AddSingleton<LoginWindowViewModel>();
            NavService.Container.AddSingleton<RecipeViewModel>();

            NavService.Container.AddSingleton<AutoMainViewModel>();
            NavService.Container.AddSingleton<ManualMainUCModel>();

            NavService.Container.AddKeyedSingleton<LoadPortViewModel>("LP1");
            NavService.Container.AddKeyedSingleton<LoadPortViewModel>("LP2");

            NavService.Container.AddSingleton<IDialogService, DialogService>();

            NavService.Container.AddSingleton<IAlarmService, AlarmService>();
            NavService.Container.AddSingleton<IUserService, UserService>();
            NavService.Container.AddSingleton<CrackViewModel>();
            NavService.Container.AddSingleton<ConfigMainViewModel>();
            NavService.Container.AddSingleton<LogViewModel>();
            NavService.Container.AddSingleton<AlarmViewModel>();
            NavService.Container.AddSingleton<CameraViewModel>();
            NavService.Container.AddSingleton<JobMonitorViewModel>();
            NavService.Container.AddSingleton<EFEMConfigViewModel>();

            NavService.Container.AddSingleton<ISequenceService, SequenceService>();
            NavService.Container.AddSingleton<ICameraService, CameraService>();
            NavService.Container.AddSingleton<EFEMConfigViewModel>();
            NavService.Container.AddSingleton<ConfigMainViewModel>();
            NavService.Container.AddSingleton<EFEMControlViewModel>();
            NavService.Container.AddSingleton<MotionService>();
            NavService.Container.AddSingleton<CrackService>();
            NavService.Container.AddSingleton<UserManageViewModel>();

            NavService.Container.AddSingleton<CommonConfigViewModel>();
            NavService.Container.AddSingleton<ILightService, LightService>();

            NavService.Container.AddTransient<AddUserView>();
            NavService.Container.AddTransient<AddUserViewModel>();

            NavService.Container.AddTransient<EditUserView>();
            NavService.Container.AddTransient<EditUserViewModel>();

            NavService.Container.AddTransient<EraserToolWindow>();
            NavService.Container.AddTransient<EraserToolWindowViewModel>();

            NavService.Container.AddSingleton<InOutViewModel>();

            NavService.Container.AddSingleton<AxisViewModel>();
            NavService.Container.AddSingleton<RotationCenterCaliViewModel>();
            NavService.Container.AddSingleton<SOHAdjustCoplanarityViewMode>();


            NavService.Container.AddSingleton<SingleAxisViewModel>();
            NavService.Container.AddSingleton<IMotionService, MotionService>();
            NavService.Container.AddSingleton<MotionSafetyController>();
            NavService.Container.AddSingleton<TurretViewModel>();
            NavService.Container.AddSingleton<ITurretService, MFTurretService>();

            NavService.Container.AddSingleton<SensorViewModel>();
            NavService.Container.AddSingleton<IHeightMeasureSensorService, STILSensorService>();


            NavService.Container.AddSingleton<IMeasureService, MeasureService>();
            NavService.Container.AddSingleton<ICaliService, CaliService>();
            NavService.Container.AddSingleton<PxielSizeCaliViewModel>();
            NavService.Container.AddSingleton<CaliBoardRotAngleViewModel>();

            NavService.Container.AddSingleton<MotionParamConfigViewModel>();
            NavService.Container.AddSingleton<MovePointListViewModel>();
            NavService.Container.AddSingleton<WaferMapTestView>();
            NavService.Container.AddSingleton<WaferMapTestViewModel>();

            NavService.Container.AddSingleton<TowerConfigViewModel>();
            NavService.Container.AddKeyedTransient<IUserControl, AbortUC>("Abort");
            NavService.Container.AddKeyedTransient<IUserControl, WaferPresenceUC>("WaferPresence");
            NavService.Container.AddSingleton<WaferPresenceViewModel>();

            NavService.Container.AddSingleton<ClarityDetectionViewModel>();
                
            NavService.Container.AddSingleton<SelectRecipeTreeViewModel>();
            NavService.Container.AddSingleton<SelectRecipeTreeView>();
            RegisterEFEMService();

            NavService.Container.AddSingleton<EAPService>();

            NavService.Container.AddSingleton<DieShiftDataViewModel>();
            NavService.Container.AddSingleton<EAPConfigViewModel>();

            NavService.Container.AddSingleton<WaferThetaAlignmentByMarkService>();
              
            NavService.Container.AddKeyedSingleton<IRecipeService,WaferThetaAlignmentByMarkService>("Theta");
            NavService.Container.AddKeyedSingleton<IRecipeService,WaferOffsetAlignmentByMarkService>("Offset");
            NavService.Container.AddKeyedSingleton<IRecipeService,CrackService>("Crack");
            NavService.Container.AddKeyedSingleton<IRecipeService,DieShiftService>("DieShift");

        }
        void RegisterEFEMService()
        {
            if (!Enum.TryParse<eEFEMBrand>(GlobalData.EFEM.Brand, out eEFEMBrand brand))
            {
                var str = Utils.TryFindResource("EFEMBrandError", " EFEM Brand Error");
                LogService.Instance.Error($"{str}", ModuleName);
                return;

            }
            switch (brand)
            {
                case eEFEMBrand.ST:
                    NavService.Container.AddSingleton<BaseEFEMService, STEFEMService>();
                    break;
                case eEFEMBrand.XW:
                    NavService.Container.AddSingleton<BaseEFEMService, XWEFEMService>();
                    break;
                default:
                    NavService.Container.AddSingleton<BaseEFEMService, FCDEFEMService>();
                    break;
            }

        }
        void ModuleInit()
        {
            RecipeModule.RegisterModule();
            DieShiftModule.RegisterModule();
            DieGapOpreationModule.RegisterModule();
        }
        /// <summary>
        /// 数据库初始化
        /// </summary>
        private void InitDatabase()
        {
            InitBaseDataBase();
            InitLogDataBase();
            InitJobDataBase();
        }
        private void InitLogDataBase()
        {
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
        }
        private void InitBaseDataBase()
        {
            //SqlSugar 的 BaseDB 数据库创建（不存在则创建，存在则返回成功）
            var res = BaseDBService<UserInfo>.Instance!.CreateDatabase();
            if (!res)
            {
                var str = Utils.TryFindResource("CreateDbFailedStr", "Create Database Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }

            #region CommonConfig

            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<CommonConfigInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(CommonConfigInfo), false))
            {
                if (!BaseDBService<CommonConfigInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(CommonConfigInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:CommonConfigInfo", ModuleName);
                    return;
                }
            }
            //根据 CommonConfigInfo 模型特性创建对应表结构
            BaseDBService<CommonConfigInfo>.Instance!.Context.CodeFirst.InitTables<CommonConfigInfo>();
            if (!BaseDBService<CommonConfigInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(CommonConfigInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:CommonConfigInfo", ModuleName);
                return;
            }
            if (BaseDBService<CommonConfigInfo>.Instance!.AsInsertable(new CommonConfigInfo()).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:CommonConfigInfo", ModuleName);
                return;
            }

            #endregion

            #region RoleInfo_UserInfo
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(RoleInfo), false))
            {
                if (!BaseDBService<RoleInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(RoleInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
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
            if (BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
            {
                RoleName = "admin",
                EnableRecipe = true,
                EnableConfig = true,
                EnableHistory = true,
                EnableManual = true,
            }).ExecuteCommand() == 0)
            {

                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }

            if (BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
            {
                RoleName = "Engineer",
                EnableRecipe = true,
                EnableConfig = true,
                EnableHistory = true,
                EnableManual = true,
            }).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }



            if (BaseDBService<RoleInfo>.Instance!.AsInsertable(new RoleInfo()
            {
                RoleName = "Operator",
                EnableHistory = false,
                EnableRecipe = false,
                EnableConfig = false,
                EnableManual = true,
            }).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                return;
            }

            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<UserInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
            {
                if (!BaseDBService<UserInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(UserInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                    return;
                }
            }

            //根据 UserInfo 模型特性创建对应表结构
            BaseDBService<UserInfo>.Instance!.Context.CodeFirst.InitTables<UserInfo>();
            //判断表是否创建成功
            if (!BaseDBService<UserInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(UserInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }

            if (BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
            {
                UserName = "admin",
                Password = "123",
                RoleId = 1
            }).ExecuteCommand() == 0)
            {
                LogService.Instance.Error($"insert user failed");
                return;
            }

            if (BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
            {
                UserName = "Engineer",
                Password = "123",
                RoleId = 2
            }).ExecuteCommand() == 0)
            {
                LogService.Instance.Error($"insert user failed");
                return;
            }
            if (BaseDBService<UserInfo>.Instance!.AsInsertable(new UserInfo()
            {
                UserName = "Operator",
                Password = "123",
                RoleId = 3
            }).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:UserInfo", ModuleName);
                return;
            }

            #endregion


            #region EFEMConfigInfo
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<EFEMConfigInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(EFEMConfigInfo), false))
            {
                if (!BaseDBService<EFEMConfigInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(EFEMConfigInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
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
            if (BaseDBService<EFEMConfigInfo>.Instance!.AsInsertable(new EFEMConfigInfo()).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:EFEMConfigInfo", ModuleName);
                return;
            }
            #endregion


            #region AlarmMode
            if (BaseDBService<AlarmMode>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(AlarmMode), false))
            {
                if (!BaseDBService<AlarmMode>.Instance!.Context.DbMaintenance.DropTable(nameof(AlarmMode)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:RoleInfo", ModuleName);
                    return;
                }
            }

            //IsAnyTable: 判断数据库中是否存在某张表
            if (!BaseDBService<AlarmMode>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(AlarmMode), false))
            {
                // 若不存在AlarmMode表格 创建
                // 根据 AlarmMode 模型特性创建对应表结构
                BaseDBService<AlarmMode>.Instance!.Context.CodeFirst.InitTables<AlarmMode>();
                if (!BaseDBService<AlarmMode>.Instance.Context.DbMaintenance.IsAnyTable(nameof(AlarmMode), false))
                {
                    var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                    LogService.Instance.Error($"{str}:AlarmMode", ModuleName);
                    return;
                }

                if (BaseDBService<AlarmMode>.Instance!.AsInsertable(new AlarmMode()).ExecuteCommand() == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:AlarmMode", ModuleName);
                    return;
                }
            }

            #endregion

            #region Light
            //IsAnyTable: 判断数据库中是否存在某张表
            if (!BaseDBService<LightInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(LightInfo), false))
            {

                //根据 LightInfo 模型特性创建对应表结构 
                BaseDBService<LightInfo>.Instance!.Context.CodeFirst.InitTables<LightInfo>();
                if (!BaseDBService<LightInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(LightInfo), false))
                {
                    var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                    LogService.Instance.Error($"{str}:LightInfo", ModuleName);
                    return;
                }

                var isExistRedlight = BaseDBService<LightInfo>.Instance.Context.Queryable<LightInfo>().Where(r => r.CameraType == CameraType.RedLightCamera).First();
                if (isExistRedlight == null)
                {
                    //AsInsertable:插入初始数据
                    int num = BaseDBService<LightInfo>.Instance!.AsInsertable(new LightInfo()
                    {
                        // ===== 基本信息 =====
                        LightID = 1,                              // 外部关联ID
                        Enable = true,                            // 启用光源控制器
                        CameraType = CameraType.RedLightCamera,           // 光源类型：红光
                        LightBrand = LightBrand.RedLight,         // 光源厂商
                        Communicate = Protocol.TCP,               // 通讯方式：TCP

                        // ===== TCP连接参数 =====
                        TcpIpAddress = "192.168.0.7",             // 红光控制器IP地址
                        TcpPort = 10000,                          // 红光控制器端口

                        // ===== Modbus通讯参数 =====
                        SlaveId = 1,                              // Modbus从站地址
                        ChannelNum = 1,                           // 控制器通道号
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LightInfo", ModuleName);
                        return;
                    }
                }


                var isExistWhitelight = BaseDBService<LightInfo>.Instance.Context.Queryable<LightInfo>().Where(r => r.CameraType == CameraType.WhiteLightCamera).First();
                if (isExistWhitelight == null)
                {
                    //AsInsertable:插入初始数据
                    int num = BaseDBService<LightInfo>.Instance!.AsInsertable(new LightInfo()
                    {
                        // ===== 基本信息 =====
                        LightID = 2,                              // 外部关联ID
                        Enable = true,                            // 启用光源控制器
                        CameraType = CameraType.WhiteLightCamera,           // 光源类型：红光
                        LightBrand = LightBrand.WhiteLight,         // 光源厂商
                        Communicate = Protocol.TCP,               // 通讯方式：TCP

                        // ===== TCP连接参数 =====
                        TcpIpAddress = "192.168.0.2",             // 红光控制器IP地址
                        TcpPort = 40001,                          // 红光控制器端口

                        // ===== Modbus通讯参数 =====
                        SlaveId = 2,                              // Modbus从站地址
                        ChannelNum = 2,                           // 控制器通道号
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LightInfo", ModuleName);
                        return;
                    }
                }
            }



            #endregion

            #region AxisInfo
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<AxisInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(AxisInfo), false))
            {
                if (!BaseDBService<AxisInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(AxisInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:AxisInfo", ModuleName);
                    return;
                }
            }
            //根据 AxisInfo 模型特性创建对应表结构

            BaseDBService<AxisInfo>.Instance!.Context.CodeFirst.InitTables<AxisInfo>();
            if (!BaseDBService<AxisInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(AxisInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:AxisInfo", ModuleName);
                return;
            }

            List<AxisInfo> info = new List<AxisInfo>();
            info.add(new AxisInfo() { AxisName = eAxisName.X.toString(), AxisNumber = 1, HomeBufferIndex = 0, PositiveSoftLimit = 466, NegativeSoftLimit = -50 });
            info.add(new AxisInfo() { AxisName = eAxisName.Y.toString(), AxisNumber = 0, HomeBufferIndex = 1 ,PositiveSoftLimit = 463, NegativeSoftLimit = -55 });
            info.add(new AxisInfo() { AxisName = eAxisName.Y2.toString(), AxisNumber = 2, HomeBufferIndex = 1 });
            info.add(new AxisInfo() { AxisName = eAxisName.Z.toString(), AxisNumber = 4, HomeBufferIndex = 2, PositiveSoftLimit = 28, NegativeSoftLimit = -43 });
            info.add(new AxisInfo() { AxisName = eAxisName.R.toString(), AxisNumber = 6, HomeBufferIndex = 5/*, PositiveSoftLimit = 360, NegativeSoftLimit = -360*/ });
            if (BaseDBService<AxisInfo>.Instance!.AsInsertable(info).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:AxisInfo", ModuleName);
                return;
            }
            #endregion

            #region MotionParam
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<MotionParam>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(MotionParam), false))
            {
                if (!BaseDBService<MotionParam>.Instance!.Context.DbMaintenance.DropTable(nameof(MotionParam)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:MotionParam", ModuleName);
                    return;
                }
            }
            //根据 MotionInfo 模型特性创建对应表结构

            BaseDBService<MotionParam>.Instance!.Context.CodeFirst.InitTables<MotionParam>();
            if (!BaseDBService<MotionParam>.Instance.Context.DbMaintenance.IsAnyTable(nameof(MotionParam), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:MotionParam", ModuleName);
                return;
            }
            List<MotionParam> motion = new List<MotionParam>();
            #region HIGH
            motion.add(new MotionParam()
            {
                Type = eType.HIGH.toString(),
                AxisName = eAxisName.X.toString(),
                Velocity = 500,
                Acceleration = 5000,
                Deceleration = 5000,
                KillDeceleration = 10000,
                Jerk = 50000
            });
            motion.add(new MotionParam()
            {
                Type = eType.HIGH.toString(),
                AxisName = eAxisName.Y.toString(),
                Velocity = 500,
                Acceleration = 5000,
                Deceleration = 5000,
                KillDeceleration = 10000,
                Jerk = 50000
            });
            motion.add(new MotionParam()
            {
                Type = eType.HIGH.toString(),
                AxisName = eAxisName.Z.toString(),
                Velocity = 50,
                Acceleration = 500,
                Deceleration = 500,
                KillDeceleration = 1000,
                Jerk = 5000
            });
            motion.add(new MotionParam()
            {
                Type = eType.HIGH.toString(),
                AxisName = eAxisName.R.toString(),
                Velocity = 2,
                Acceleration = 20,
                Deceleration = 20,
                KillDeceleration = 40,
                Jerk = 200
            });
            #endregion
            #region LOW
            motion.add(new MotionParam()
            {
                Type = eType.LOW.toString(),
                AxisName = eAxisName.X.toString(),
                Velocity = 100,
                Acceleration = 1000,
                Deceleration = 1000,
                KillDeceleration = 2000,
                Jerk = 10000
            });
            motion.add(new MotionParam()
            {
                Type = eType.LOW.toString(),
                AxisName = eAxisName.Y.toString(),
                Velocity = 100,
                Acceleration = 1000,
                Deceleration = 1000,
                KillDeceleration = 2000,
                Jerk = 10000
            });
            motion.add(new MotionParam()
            {
                Type = eType.LOW.toString(),
                AxisName = eAxisName.Z.toString(),
                Velocity = 30,
                Acceleration = 300,
                Deceleration = 300,
                KillDeceleration = 600,
                Jerk = 3000
            });
            motion.add(new MotionParam()
            {
                Type = eType.LOW.toString(),
                AxisName = eAxisName.R.toString(),
                Velocity = 1,
                Acceleration = 10,
                Deceleration = 10,
                KillDeceleration = 20,
                Jerk = 100
            });
            #endregion
            if (BaseDBService<MotionParam>.Instance!.AsInsertable(motion).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:MotionParam", ModuleName);
                return;
            }
            #endregion

            #region MovePointInfo
            if (!BaseDBService<MovePointInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(MovePointInfo), false))
            {
                //IsAnyTable: 判断数据库中是否存在某张表
                if (BaseDBService<MovePointInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(MovePointInfo), false))
                {
                    if (!BaseDBService<MovePointInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(MovePointInfo)))
                    {
                        var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                        LogService.Instance.Error($"{str}:AxisInfo", ModuleName);
                        return;
                    }
                }
                //根据 AxisInfo 模型特性创建对应表结构

                BaseDBService<MovePointInfo>.Instance!.Context.CodeFirst.InitTables<MovePointInfo>();
                if (!BaseDBService<MovePointInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(MovePointInfo), false))
                {
                    var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                    LogService.Instance.Error($"{str}:AxisInfo", ModuleName);
                    return;
                }
            }

            #endregion

            #region BopixelCameraConfig
            if (!BaseDBService<BopixelCameraConfig>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(BopixelCameraConfig), false))
            {
                //若不存在 BopixelCameraConfig 表格  创建
                //根据 BopixelCameraConfig 模型特性创建对应表结构
                BaseDBService<BopixelCameraConfig>.Instance!.Context.CodeFirst.InitTables<BopixelCameraConfig>();

                BopixelCameraConfig bopixelCameraConfig = new BopixelCameraConfig
                {
                    Name = "RedLightCamera",
                    CameraIndex = 0,
                    ConnectionType = ConnectionType.FrameGrabber,
                    TransportLayerType = "CXP",
                    IsAvailable = true,
                    CameraType = CameraType.RedLightCamera,
                    BufferCount = 32,
                    PixelFmat = PixelFmat.Mono12,
                    ExposureTime = 1000.0,
                    Gain = 0.0,
                    IsXFlip = true,
                    IsYFlip = true,
                    FrameRate = 100.0,
                    TriggerMode = TriggerMode.Off,
                    TriggerSource = TriggerSource.Software,
                    LineInverter = LineInverter.True,
                    DeviceFramePeriod = 10000.0,
                    DeviceExposureTime = 1000.0,
                    DevicePulseNumber = 1
                };

                if (BaseDBService<BopixelCameraConfig>.Instance!.AsInsertable(bopixelCameraConfig).ExecuteCommand() == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:BopixelCameraConfig", ModuleName);
                    return;
                }

                BopixelCameraConfig bopixelCameraConfig2 = new BopixelCameraConfig
                {
                    Name = "WhiteLightCamera",
                    CameraIndex = 1,
                    ConnectionType = ConnectionType.FrameGrabber,
                    TransportLayerType = "CXP",
                    CameraType = CameraType.WhiteLightCamera,
                    IsAvailable = true,
                    BufferCount = 32,
                    PixelFmat = PixelFmat.Mono12,
                    ExposureTime = 1000.0,
                    Gain = 0.0,
                    IsXFlip = true,
                    IsYFlip = true,
                    FrameRate = 100.0,
                    TriggerMode = TriggerMode.Off,
                    TriggerSource = TriggerSource.Software,
                    LineInverter = LineInverter.True,
                    DeviceFramePeriod = 10000.0,
                    DeviceExposureTime = 1000.0,
                    DevicePulseNumber = 1
                };

                if (BaseDBService<BopixelCameraConfig>.Instance!.AsInsertable(bopixelCameraConfig2).ExecuteCommand() == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:BopixelCameraConfig", ModuleName);
                    return;
                }
            }

            #endregion

            #region RotationCenterResult
            if (BaseDBService<RotationCenterCaliResult>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(RotationCenterCaliResult), false))
            {
                if (!BaseDBService<RotationCenterCaliResult>.Instance!.Context.DbMaintenance.DropTable(nameof(RotationCenterCaliResult)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:RotationCenterCaliResult", ModuleName);
                    return;
                }
            }

            if (!BaseDBService<RotationCenterCaliResult>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(RotationCenterCaliResult), false))
            {
                //若不存在 RotationCenterCaliResult 表格  创建
                //根据 RotationCenterCaliResult 模型特性创建对应表结构
                BaseDBService<RotationCenterCaliResult>.Instance!.Context.CodeFirst.InitTables<RotationCenterCaliResult>();

                RotationCenterCaliResult rotationCenterCaliResult = new RotationCenterCaliResult
                {

                };

                if (BaseDBService<RotationCenterCaliResult>.Instance!.AsInsertable(rotationCenterCaliResult).ExecuteCommand() == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:RotationCenterCaliResult", ModuleName);
                    return;
                }
            }

            #endregion


            InitTurretAndLensDatabase();
            InitSystemCalibrationDatabase();

            #region Tower

            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<TowerConfigInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(TowerConfigInfo), false))
            {
                if (!BaseDBService<TowerConfigInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(TowerConfigInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:TowerConfigInfo", ModuleName);
                    return;
                }
            }
            //根据 TowerConfigInfo 模型特性创建对应表结构
            BaseDBService<TowerConfigInfo>.Instance!.Context.CodeFirst.InitTables<TowerConfigInfo>();
            if (!BaseDBService<TowerConfigInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(TowerConfigInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:TowerConfigInfo", ModuleName);
                return;
            }
            var towerStates = Enum.GetNames(typeof(eTowerState)).ToList();
            towerStates.ForEach(state =>
            {
                if (BaseDBService<TowerConfigInfo>.Instance!.AsInsertable(new TowerConfigInfo()
                {
                    TowerState = state,
                    BlueLedState = eLedState.OFF.toString(),
                    GreenLedState = eLedState.OFF.toString(),
                    YellowLedState = eLedState.OFF.toString(),
                    RedLedState = eLedState.OFF.toString(),
                    BuzzerState = eBuzzerState.OFF.toString(),

                }).ExecuteCommand() == 0)
                {
                    var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                    LogService.Instance.Error($"{str}:TowerConfigInfo", ModuleName);
                    return;
                }
            });

            #endregion

            #region EAP
            //IsAnyTable: 判断数据库中是否存在某张表
            if (BaseDBService<EAPConfigInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(EAPConfigInfo), false))
            {
                if (!BaseDBService<TowerConfigInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(EAPConfigInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:EAPConfigInfo", ModuleName);
                    return;
                }
            }
            //根据 EAPConfigInfo 模型特性创建对应表结构
            BaseDBService<EAPConfigInfo>.Instance!.Context.CodeFirst.InitTables<EAPConfigInfo>();
            if (!BaseDBService<EAPConfigInfo>.Instance.Context.DbMaintenance.IsAnyTable(nameof(EAPConfigInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:EAPConfigInfo", ModuleName);
                return;
            }
            if (BaseDBService<EAPConfigInfo>.Instance!.AsInsertable(new EAPConfigInfo()).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:EAPConfigInfo", ModuleName);
                return;
            }
            #endregion

        }
        private void InitJobDataBase()
        {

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
                if (!JobDBService<ControlJob>.Instance!.Context.DbMaintenance.DropTable(nameof(ControlJob)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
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
                if (!JobDBService<ProcessJob>.Instance!.Context.DbMaintenance.DropTable(nameof(ProcessJob)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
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
                if (!JobDBService<LotInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(LotInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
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
                if (!JobDBService<CycleInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(CycleInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:CycleInfo", ModuleName);
                    return;
                }
            }

            //根据 CycleInfo 模型特性创建对应表结构 
            JobDBService<CycleInfo>.Instance!.Context.CodeFirst.InitTables<CycleInfo>();
            if (!JobDBService<CycleInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(CycleInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:CycleInfo", ModuleName);
                return;
            }
            #endregion

            #region VariableInfo
            InitVariables();
            //IsAnyTable: 判断数据库中是否存在VariableInfo表
            if (JobDBService<VariableInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(VariableInfo), false))
            {
                if (!JobDBService<VariableInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(VariableInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:VariableInfo", ModuleName);
                    return;
                }
            }

            //根据 VariableInfo 模型特性创建对应表结构 
            JobDBService<VariableInfo>.Instance!.Context.CodeFirst.InitTables<VariableInfo>();
            if (!JobDBService<VariableInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(VariableInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:VariableInfo", ModuleName);
                return;
            }
            if (JobDBService<VariableInfo>.Instance.AsInsertable(GlobalData.EAPVariables).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:VariableInfo", ModuleName);
                return;
            }
            #endregion

            #region ReportInfo          
            //IsAnyTable: 判断数据库中是否存在ReportInfo表
            if (JobDBService<ReportInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ReportInfo), false))
            {
                if (!JobDBService<ReportInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(ReportInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:ReportInfo", ModuleName);
                    return;
                }
            }

            //根据 VariableInfo 模型特性创建对应表结构 
            JobDBService<ReportInfo>.Instance!.Context.CodeFirst.InitTables<ReportInfo>();
            if (!JobDBService<ReportInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(ReportInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:ReportInfo", ModuleName);
                return;
            }

            #endregion

            #region EventInfo
            InitEvents();
            //IsAnyTable: 判断数据库中是否存在VariableInfo表
            if (JobDBService<EventInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(EventInfo), false))
            {
                if (!JobDBService<EventInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(EventInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:EventInfo", ModuleName);
                    return;
                }
            }

            //根据 EventInfo 模型特性创建对应表结构 
            JobDBService<EventInfo>.Instance!.Context.CodeFirst.InitTables<EventInfo>();
            if (!JobDBService<EventInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(EventInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:EventInfo", ModuleName);
                return;
            }
            if (JobDBService<EventInfo>.Instance.AsInsertable(GlobalData.EAPEvents).ExecuteCommand() == 0)
            {
                var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                LogService.Instance.Error($"{str}:EventInfo", ModuleName);
                return;
            }
            #endregion

            #region EventReportInfo
            if (JobDBService<EventReportInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(EventReportInfo), false))
            {
                if (!JobDBService<EventReportInfo>.Instance!.Context.DbMaintenance.DropTable(nameof(EventReportInfo)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:EventReportInfo", ModuleName);
                    return;
                }
            }
            //根据 ControlJob 模型特性创建对应表结构 
            JobDBService<EventReportInfo>.Instance!.Context.CodeFirst.InitTables<EventReportInfo>();
            if (!JobDBService<EventReportInfo>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(EventReportInfo), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:EventReportInfo", ModuleName);
                return;
            }
            #endregion

            #region WaferPresence
            //IsAnyTable: 判断数据库中是否存在WaferPresence表
            if (JobDBService<WaferPresence>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(WaferPresence), false))
            {
                if (!JobDBService<WaferPresence>.Instance!.Context.DbMaintenance.DropTable(nameof(WaferPresence)))
                {
                    var str = Utils.TryFindResource("DropTableFailedStr", " Drop Table Failed");
                    LogService.Instance.Error($"{str}:WaferPresence", ModuleName);
                    return;
                }
            }

            //根据 LotInfo 模型特性创建对应表结构 
            JobDBService<WaferPresence>.Instance!.Context.CodeFirst.InitTables<WaferPresence>();
            if (!JobDBService<WaferPresence>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(WaferPresence), false))
            {
                var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                LogService.Instance.Error($"{str}:WaferPresence", ModuleName);
                return;
            }
            #endregion
        }

        private void InitTurretAndLensDatabase()
        {
            #region 转塔镜头参数
            // ==================== Step 1: 创建表（如果不存在）====================

            // 1.1 创建 PixelSizeCaliResult 表
            if (!BaseDBService<PixelSizeCaliResult>.Instance!.Context.DbMaintenance
                .IsAnyTable(nameof(PixelSizeCaliResult), false))
            {
                BaseDBService<PixelSizeCaliResult>.Instance!.Context.CodeFirst
                    .InitTables<PixelSizeCaliResult>();
            }

            // 1.2 创建 TurretConfig 表
            if (!BaseDBService<TurretConfig>.Instance!.Context.DbMaintenance
                .IsAnyTable(nameof(TurretConfig), false))
            {
                BaseDBService<TurretConfig>.Instance!.Context.CodeFirst
                    .InitTables<TurretConfig>();
            }

            // 1.3 创建 LensConfig 表
            if (!BaseDBService<LensConfig>.Instance!.Context.DbMaintenance
                .IsAnyTable(nameof(LensConfig), false))
            {
                BaseDBService<LensConfig>.Instance!.Context.CodeFirst
                    .InitTables<LensConfig>();
            }

            // ==================== Step 2: 检查数据是否已存在 ====================
            var existingTurrets = BaseDBService<TurretConfig>.Instance!.GetList();
            if (existingTurrets != null && existingTurrets.Count > 0)
            {
                LogService.Instance.Info("转塔配置数据已存在，跳过初始化", ModuleName);
                return;
            }

            // ==================== Step 3: 插入初始数据（自定义每个硬件参数）====================

            // =====================================================================
            // 【红光相机转塔】
            // =====================================================================
            var redTurret = new TurretConfig
            {
                CameraType = CameraType.RedLightCamera,
                Name = "红光相机转塔",
                Enable = true,
                LensCount = 3,
                CurrentLensIndex = Magnification.Lens_5X,
                TurretBrand = ETurretBrand.MFOPT,
                Protocol = Protocol.SerialPort,
                TcpIpAddress = "192.168.1.100",
                TcpPort = 5000,
                SerialPort = 80,                     // COM3
                SerialPortBaudRate = 115200,
                SerialPortDataBits = 8,
                SerialPortParity = Parity.Even,
                SerialPortStopBits = StopBits.One,
                SerialPortHandshake = Handshake.RequestToSend,
                VelocitySet = 600,
                PulseLength = 384,
                SwitchTimeout = 5000,
                StabilizationDelay = 200
            };
            int redTurretId = BaseDBService<TurretConfig>.Instance!
                .AsInsertable(redTurret).ExecuteReturnIdentity();

            // ----- 红光 5X 镜头 -----
            var redLens5xCali = new PixelSizeCaliResult
            {
                Success = false,
                PixelSizeX = 0,
                PixelSizeY = 0,
                RotationDeg = 0,
                RmsError = 0,
                MaxError = 0,
                HomMat2D = new double[6] { 1, 0, 0, 0, 1, 0 },
                PointCount = 0
            };
            int redLens5xCaliId = BaseDBService<PixelSizeCaliResult>.Instance!
                .AsInsertable(redLens5xCali).ExecuteReturnIdentity();

            var redLens5x = new LensConfig
            {
                TurretId = redTurretId,
                PixelSizeCaliID = redLens5xCaliId,
                Name = "红光5X镜头",
                Enable = true,
                Magnification = Magnification.Lens_5X,
                Pos = -13950,
                IsReference = false,
                OffsetX = 0,
                OffsetY = 0,
                OffsetZ = 0,
                OffsetAngle = 0
            };
            BaseDBService<LensConfig>.Instance!.AsInsertable(redLens5x).ExecuteCommand();

            // ----- 红光 10X 镜头 -----
            var redLens10xCali = new PixelSizeCaliResult
            {
                Success = false,
                PixelSizeX = 0,
                PixelSizeY = 0,
                RotationDeg = 0,
                RmsError = 0,
                MaxError = 0,
                HomMat2D = new double[6] { 1, 0, 0, 0, 1, 0 },
                PointCount = 0
            };
            int redLens10xCaliId = BaseDBService<PixelSizeCaliResult>.Instance!
                .AsInsertable(redLens10xCali).ExecuteReturnIdentity();

            var redLens10x = new LensConfig
            {
                TurretId = redTurretId,
                PixelSizeCaliID = redLens10xCaliId,
                Name = "红光10X镜头",
                Enable = true,
                Magnification = Magnification.Lens_10X,
                Pos = -404000,
                IsReference = false,
                OffsetX = 0,
                OffsetY = 0,
                OffsetZ = 0,
                OffsetAngle = 0
            };
            BaseDBService<LensConfig>.Instance!.AsInsertable(redLens10x).ExecuteCommand();

            // =====================================================================
            // 【白光相机转塔】
            // =====================================================================
            var whiteTurret = new TurretConfig
            {
                CameraType = CameraType.WhiteLightCamera,
                Name = "白光相机转塔",
                Enable = true,
                LensCount = 3,
                CurrentLensIndex = Magnification.Lens_2X,
                TurretBrand = ETurretBrand.MFOPT,
                Protocol = Protocol.SerialPort,
                TcpIpAddress = "192.168.1.101",
                TcpPort = 5001,
                SerialPort = 7,                     // COM4
                SerialPortBaudRate = 115200,
                SerialPortDataBits = 8,
                SerialPortParity = Parity.Even,
                SerialPortStopBits = StopBits.One,
                SerialPortHandshake = Handshake.RequestToSend,
                VelocitySet = 600,                  // 不同速度
                PulseLength = 384,
                SwitchTimeout = 5000,
                StabilizationDelay = 200
            };
            int whiteTurretId = BaseDBService<TurretConfig>.Instance!
                .AsInsertable(whiteTurret).ExecuteReturnIdentity();

            // ----- 白光 5X 镜头 -----
            var whiteLens5xCali = new PixelSizeCaliResult
            {
                Success = false,
                PixelSizeX = 0,
                PixelSizeY = 0,
                RotationDeg = 0,
                RmsError = 0,
                MaxError = 0,
                HomMat2D = new double[6] { 1, 0, 0, 0, 1, 0 },
                PointCount = 0
            };
            int whiteLens5xCaliId = BaseDBService<PixelSizeCaliResult>.Instance!
                .AsInsertable(whiteLens5xCali).ExecuteReturnIdentity();

            var whiteLens5x = new LensConfig
            {
                TurretId = whiteTurretId,
                PixelSizeCaliID = whiteLens5xCaliId,
                Name = "白光2X镜头",
                Enable = true,
                Magnification = Magnification.Lens_2X,
                Pos = -400000,
                IsReference = false,
                OffsetX = 0,
                OffsetY = 0,
                OffsetZ = 0,
                OffsetAngle = 0
            };
            BaseDBService<LensConfig>.Instance!.AsInsertable(whiteLens5x).ExecuteCommand();

            // ----- 白光 10X 镜头 -----
            var whiteLens10xCali = new PixelSizeCaliResult
            {
                Success = false,
                PixelSizeX = 0,
                PixelSizeY = 0,
                RotationDeg = 0,
                RmsError = 0,
                MaxError = 0,
                HomMat2D = new double[6] { 1, 0, 0, 0, 1, 0 },
                PointCount = 0
            };
            int whiteLens10xCaliId = BaseDBService<PixelSizeCaliResult>.Instance!
                .AsInsertable(whiteLens10xCali).ExecuteReturnIdentity();

            var whiteLens10x = new LensConfig
            {
                TurretId = whiteTurretId,
                PixelSizeCaliID = whiteLens10xCaliId,
                Name = "白光10X镜头",
                Enable = true,
                Magnification = Magnification.Lens_10X,
                Pos = -10000,
                IsReference = false,
                OffsetX = 0,
                OffsetY = 0,
                OffsetZ = 0,
                OffsetAngle = 0
            };
            BaseDBService<LensConfig>.Instance!.AsInsertable(whiteLens10x).ExecuteCommand();

            #endregion
            LogService.Instance.Info("TurretConfig, LensConfig, PixelSizeCaliResult 初始化完成", ModuleName);
        }



        /// <summary>
        /// 初始化系统标定数据相关表
        /// SystemCaliData -> CameraCalibration -> LensCalibration
        ///                -> SohCalibration
        /// </summary>
        private void InitSystemCalibrationDatabase()
        {
            #region 系统标定数据相关表

            if (!BaseDBService<SystemCaliData>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(SystemCaliData), false))
            {

                //根据 LightInfo 模型特性创建对应表结构 
                BaseDBService<SystemCaliData>.Instance!.Context.CodeFirst.InitTables<SystemCaliData>();
                if (!BaseDBService<SystemCaliData>.Instance.Context.DbMaintenance.IsAnyTable(nameof(SystemCaliData), false))
                {
                    var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                    LogService.Instance.Error($"{str}:SystemCaliData", ModuleName);
                    return;
                }

                var isExistRedlight = BaseDBService<SystemCaliData>.Instance.Context.Queryable<SystemCaliData>().First();
                if (isExistRedlight == null)
                {
                    //AsInsertable:插入初始数据
                    int num = BaseDBService<SystemCaliData>.Instance!.AsInsertable(new SystemCaliData()
                    {
                        IsValid = false
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:SystemCaliData", ModuleName);
                        return;
                    }
                }
            }

            var isExistsystemCaliData = BaseDBService<SystemCaliData>.Instance.Context.Queryable<SystemCaliData>().First();

            //相机标定数据层表
            if (!BaseDBService<CameraCalibration>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(CameraCalibration), false))
            {
                BaseDBService<CameraCalibration>.Instance!.Context.CodeFirst.InitTables<CameraCalibration>();
                if (!BaseDBService<CameraCalibration>.Instance.Context.DbMaintenance.IsAnyTable(nameof(CameraCalibration), false))
                {
                    var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                    LogService.Instance.Error($"{str}:CameraCalibration", ModuleName);
                    return;
                }

                var isExistRedlight = BaseDBService<CameraCalibration>.Instance.Context.Queryable<CameraCalibration>().First();
                if (isExistRedlight == null)
                {
                    //AsInsertable:插入初始数据
                    int num = BaseDBService<CameraCalibration>.Instance!.AsInsertable(new CameraCalibration()
                    {
                        SystemCaliDataId = isExistsystemCaliData.SystemCaliDataId,
                        CameraId = CameraType.WhiteLightCamera,
                        CameraName = "WhiteLightCamera"
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:CameraCalibration", ModuleName);
                        return;
                    }

                    num = BaseDBService<CameraCalibration>.Instance!.AsInsertable(new CameraCalibration()
                    {
                        SystemCaliDataId = isExistsystemCaliData.SystemCaliDataId,
                        CameraId = CameraType.RedLightCamera,
                        CameraName = "RedLightCamera"
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:CameraCalibration", ModuleName);
                        return;
                    }
                }
            }

            //SOH标定数据层表
            if (!BaseDBService<SohCalibration>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(SohCalibration), false))
            {

                //根据 LightInfo 模型特性创建对应表结构 
                BaseDBService<SohCalibration>.Instance!.Context.CodeFirst.InitTables<SohCalibration>();
                if (!BaseDBService<SohCalibration>.Instance.Context.DbMaintenance.IsAnyTable(nameof(SohCalibration), false))
                {
                    var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                    LogService.Instance.Error($"{str}:SohCalibration", ModuleName);
                    return;
                }

                var isExistRedlight = BaseDBService<SohCalibration>.Instance.Context.Queryable<SohCalibration>().First();
                if (isExistRedlight == null)
                {
                    //AsInsertable:插入初始数据
                    int num = BaseDBService<SohCalibration>.Instance!.AsInsertable(new SohCalibration()
                    {
                        SystemCaliDataId = isExistsystemCaliData.SystemCaliDataId,
                        MarkPosition = new Position3D(0, 0, 0)
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:SohCalibration", ModuleName);
                        return;
                    }
                }
            }

            //镜头标定数据层表
            if (!BaseDBService<LensCalibration>.Instance!.Context.DbMaintenance.IsAnyTable(nameof(LensCalibration), false))
            {

                //根据 LightInfo 模型特性创建对应表结构 
                BaseDBService<LensCalibration>.Instance!.Context.CodeFirst.InitTables<LensCalibration>();
                if (!BaseDBService<LensCalibration>.Instance.Context.DbMaintenance.IsAnyTable(nameof(LensCalibration), false))
                {
                    var str = Utils.TryFindResource("CreateTableFailedStr", "Create Table Failed");
                    LogService.Instance.Error($"{str}:LensCalibration", ModuleName);
                    return;
                }

                var isExistwhitecamcali = BaseDBService<CameraCalibration>.Instance.Context.Queryable<CameraCalibration>().Where(s => s.CameraId == CameraType.WhiteLightCamera).First();
                var isExistredcamcali = BaseDBService<CameraCalibration>.Instance.Context.Queryable<CameraCalibration>().Where(s => s.CameraId == CameraType.RedLightCamera).First();


                var isExistLens = BaseDBService<LensCalibration>.Instance.Context.Queryable<LensCalibration>().First();
                if (isExistLens == null)
                {
                    //AsInsertable:插入初始数据
                    int num = BaseDBService<LensCalibration>.Instance!.AsInsertable(new LensCalibration()
                    {
                        CameraCaliId = isExistwhitecamcali.CameraCaliId,
                        LensType = Magnification.Lens_2X,
                        MarkPosition = new Position3D(0, 0, 0),
                        IsCalibrated = false
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LensCalibration", ModuleName);
                        return;
                    }

                     num = BaseDBService<LensCalibration>.Instance!.AsInsertable(new LensCalibration()
                    {
                        CameraCaliId = isExistwhitecamcali.CameraCaliId,
                        LensType = Magnification.Lens_10X,
                        MarkPosition = new Position3D(0, 0, 0),
                        IsCalibrated = false
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LensCalibration", ModuleName);
                        return;
                    }

                    num = BaseDBService<LensCalibration>.Instance!.AsInsertable(new LensCalibration()
                    {
                        CameraCaliId = isExistredcamcali.CameraCaliId,
                        LensType = Magnification.Lens_5X,
                        MarkPosition = new Position3D(0, 0, 0),
                        IsCalibrated = false
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LensCalibration", ModuleName);
                        return;
                    }

                    num = BaseDBService<LensCalibration>.Instance!.AsInsertable(new LensCalibration()
                    {
                        CameraCaliId = isExistredcamcali.CameraCaliId,
                        LensType = Magnification.Lens_10X,
                        MarkPosition = new Position3D(0, 0, 0),
                        IsCalibrated = false
                    }).ExecuteCommand();
                    //判断插入是否成功
                    if (num == 0)
                    {
                        var str = Utils.TryFindResource("InsertDataFailedStr", "Insert Data Failed");
                        LogService.Instance.Error($"{str}:LensCalibration", ModuleName);
                        return;
                    }
                }
            }
            #endregion

            LogService.Instance.Info("SystemCaliData, CameraCalibration, LensCalibration, SohCalibration 初始化完成", ModuleName);
        }

        private void InitVariables()
        {
            GlobalData.EAPVariables.Clear();
            var names = Enum.GetNames(typeof(eVariableName));

            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.MachineState,
                Name = eVariableName.MachineState.ToString(),
                Type = "SV",
                ValueFormat = SecsFormat.U1.ToString()

            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.EquipmentModel,
                Name = eVariableName.EquipmentModel.ToString(),
                Type = "EC",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.ControlState,
                Name = eVariableName.ControlState.ToString(),
                Type = "SV",
                ValueFormat = SecsFormat.U1.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentControlJob,
                Name = eVariableName.CurrentControlJob.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentProcessJob,
                Name = eVariableName.CurrentProcessJob.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentControlJobState,
                Name = eVariableName.CurrentControlJobState.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.U1.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentProcessJobState,
                Name = eVariableName.CurrentProcessJobState.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.U1.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentRecipe,
                Name = eVariableName.CurrentRecipe.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentLot,
                Name = eVariableName.CurrentLot.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentLoadPortNum,
                Name = eVariableName.CurrentLoadPortNum.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.U1.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentCarrierID,
                Name = eVariableName.CurrentCarrierID.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.SlotMap,
                Name = eVariableName.SlotMap.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.AccessMode,
                Name = eVariableName.AccessMode.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.U1.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentSubstrateID,
                Name = eVariableName.CurrentSubstrateID.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentSubstrateLocation,
                Name = eVariableName.CurrentSubstrateLocation.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.Rows,
                Name = eVariableName.Rows.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.U4.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.Columns,
                Name = eVariableName.Columns.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.U4.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentRow,
                Name = eVariableName.CurrentRow.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.U4.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.CurrentColumn,
                Name = eVariableName.CurrentColumn.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.U4.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.DieShift,
                Name = eVariableName.DieShift.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.SOH,
                Name = eVariableName.SOH.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.TTV,
                Name = eVariableName.TTV.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
            GlobalData.EAPVariables.Add(new VariableInfo()
            {
                VarID = (int)eVariableName.Warp,
                Name = eVariableName.Warp.ToString(),
                Type = "DV",
                ValueFormat = SecsFormat.ASCII.ToString()
            });
        }

        private void InitEvents()
        {
            GlobalData.EAPEvents.Clear();
            var names = Enum.GetNames(typeof(eEventName));

            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.MachineStateChanged,
                Name = eEventName.MachineStateChanged.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.ControlStateChanged,
                Name = eEventName.ControlStateChanged.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.ControlJobStateChanged,
                Name = eEventName.ControlJobStateChanged.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.ProcessJobStateChanged,
                Name = eEventName.ProcessJobStateChanged.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.MaterialArrived,
                Name = eEventName.MaterialArrived.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.MaterialRemoved,
                Name = eEventName.MaterialRemoved.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.ReadyToLoad,
                Name = eEventName.ReadyToLoad.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.ReadyToUnload,
                Name = eEventName.ReadyToUnload.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierIDAvailable,
                Name = eEventName.CarrierIDAvailable.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierIDReadFailed,
                Name = eEventName.CarrierIDReadFailed.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierClamped,
                Name = eEventName.CarrierClamped.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierUnclamped,
                Name = eEventName.CarrierUnclamped.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierDocked,
                Name = eEventName.CarrierDocked.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierUndocked,
                Name = eEventName.CarrierUndocked.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierDoorOpened,
                Name = eEventName.CarrierDoorOpened.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierDoorClosed,
                Name = eEventName.CarrierDoorClosed.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierMapAvailable,
                Name = eEventName.CarrierMapAvailable.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.CarrierMapFailed,
                Name = eEventName.CarrierMapFailed.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.AccessModeChanged,
                Name = eEventName.AccessModeChanged.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.ResultSend,
                Name = eEventName.ResultSend.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.Occupied,
                Name = eEventName.Occupied.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.Unoccupied,
                Name = eEventName.Unoccupied.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.WaferProcessStart,
                Name = eEventName.WaferProcessStart.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.WaferProcessEnd,
                Name = eEventName.WaferProcessEnd.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.SlotmapVerifySuccess,
                Name = eEventName.SlotmapVerifySuccess.ToString()
            });
            GlobalData.EAPEvents.Add(new EventInfo()
            {
                CEID = (int)eEventName.SlotmapVerifyFailed,
                Name = eEventName.SlotmapVerifyFailed.ToString()
            });
        }

        private void App_Exit(object sender, ExitEventArgs e)
        {
            var str = Utils.TryFindResource<string>("AppExitStr", "Application Exit");
            LogService.Instance.Info(str, "App");

            GlobalData.StopJob = true;
            GlobalData.StopTimer = true;

            IAlarmService? alarmService = NavService.Services!.GetRequiredService<IAlarmService>();
            ICameraService? cameraService = NavService.Services!.GetService<ICameraService>();
            BaseEFEMService? efemService = NavService.Services!.GetService<BaseEFEMService>();

            cameraService?.Dispose();
            //统一取消所有报警订阅
            alarmService.UnsubscribeAll();

            efemService?.Disconnect();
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
