
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// ControlState状态枚举
    /// </summary>
    public enum eControlState
    {
        OFFLINE,
        ONLINELOCAL,
        ONLINEREMOTE
    }

    /// <summary>
    /// Slot显示状态枚举
    /// </summary>
    public enum eSlotState
    {
        NoWafer,
        InCarrier,
        InProcess,
        Processed,
        Error
    }

    /// <summary>
    /// LoadPort枚举
    /// </summary>
    public enum eLoadPort
    {
        LP1 = 1,
        LP2
    }

    /// <summary>
    /// Wafer尺寸枚举
    /// </summary>
    public enum WaferSize
    {
        [Display(Name = "4 inch")]
        Inch4,
        [Display(Name = "6 inch")]
        Inch6,
        [Display(Name = "8 inch")]
        Inch8,
        [Display(Name = "12 inch")]
        Inch12
    }

    /// <summary>
    /// Notch类型枚举
    /// </summary>
    public enum FiducialType
    {
        [Display(Name = "Notch")]
        Notch = 1,
        [Display(Name = "Flat")]
        Flat = 2
    }

    /// <summary>
    /// Control Job状态枚举
    /// </summary>
    public enum eControlJobState
    {
        QUEUED = 1,
        SELECTED,
        EXECUTING,
        WAITINGFORSTART,
        PAUSED,
        COMPLETED,
        ABORTED,
        STOPPED
    }

    /// <summary>
    /// 对应EAP ProcessOrder
    /// </summary>
    public enum eProcessOrderMgmt
    {
        ARRIVAL = 1,
        OPTIMIZE = 2,
        LIST = 3
    }


    /// <summary>
    /// 通用状态枚举
    /// </summary>
    public enum eCommonState
    {
        Wait,
        Start,
        Failed,
        Completed
    }

    /// <summary>
    /// ProcessJob状态枚举
    /// </summary>
    public enum eProcessJobState
    {
        QUEUED = 1,
        SETTINGUP,
        PROCESSING,
        PROCESSCOMPLETE,
        PAUSING,
        PAUSED,
        STOPPING,
        STOPPED,
        ABORTED,
        COMPLETED
    }

    /// <summary>
    /// 报警类型
    /// </summary>
    public enum AlarmType
    {
        All,
        /// <summary>
        /// 压力报警
        /// </summary>
        FactoryCDAPresure = 1,
        /// <summary>
        /// 真空系统报警
        /// </summary>
        FactoryVACVacuum = 2,

        /// <summary>
        /// 吸盘真空报警
        /// </summary>
        ChuckVacuum = 3,

        /// <summary>
        /// 吸盘 CDA 压力报警
        /// </summary>
        ChuckCDAPressure = 4,

        /// <summary>
        /// EFEM 模块的真空异常报警
        /// </summary>
        EFEMVacuum = 28,

        /// <summary>
        /// EFEM 模块的 压力报警
        /// </summary>
        EFEMCDAPressure = 29,

        /// <summary>
        /// 载物台安全门信号 1 报警
        /// </summary>
        StageSafetyDoorSignal_1 = 5,

        /// <summary>
        /// 载物台安全门信号 2 报警
        /// </summary>
        StageSafetyDoorSignal_2 = 6,

        /// <summary>
        /// EFEM 安全门信号 1 报警
        /// </summary>
        EFEMSafetyDoorSignal_1 = 7,

        /// <summary>
        /// EFEM 安全门信号 2 报警
        /// </summary>
        EFEMSafetyDoorSignal_2 = 8,

        /// <summary>
        /// 激光功率值异常（失效）报警
        /// </summary>
        LaserPowerValFailed = 9,

        /// <summary>
        /// ISES 参数检查报警
        /// </summary>
        CheckSomeParematerISES = 10,

        /// <summary>
        /// 任务调度执行错误报警
        /// </summary>
        JobScheduleExecuteError = 11,

        /// <summary>
        /// 载具释放失败报警
        /// </summary>
        CarrierReleaseFailed = 12,

        /// <summary>
        /// 晶圆 ID 识别（OCR）错误报警
        /// </summary>
        WaferIDOCRError = 26,

        /// <summary>
        /// 结果过载报警
        /// </summary>
        ResultOverload = 27,

        /// <summary>
        /// 载具槽位映射失败报警
        /// </summary>
        CarrierSlotMapFailed = 13,

        /// <summary>
        /// 取消载具操作失败报警
        /// </summary>
        CancelCarrierFailed = 14,

        /// <summary>
        /// 继续处理载具失败报警
        /// </summary>
        ProceedWithCarrierFailed = 15,

        /// <summary>
        /// 打开载具失败报警
        /// </summary>
        OpenCarrierFailed = 16,

        /// <summary>
        /// 检查配方名称唯一性失败报警
        /// </summary>
        CheckRecipeNameUniqueFailed = 17,

        /// <summary>
        /// 配置错误报警
        /// </summary>
        ConfigError = 18,

        /// <summary>
        /// 检查设备是否有晶圆报警
        /// </summary>
        CheckToolHaveWafer = 19,

        /// <summary>
        /// 机械臂传输错误报警
        /// </summary>
        RobotArmTransferError = 20,

        /// <summary>
        /// 载物台加载晶圆错误报警
        /// </summary>
        StageLoadWaferError = 21,

        /// <summary>
        /// 载物台卸载晶圆错误报警
        /// </summary>
        StageUnloadWaferError = 22,

        /// <summary>
        /// EFEM 的 FFU 错误报警
        /// </summary>
        EFEMFFUError = 23,

        /// <summary>
        /// 准备载具槽位映射错误报警
        /// </summary>
        PrepareCarrierSlotMapError = 24,

        /// <summary>
        /// 关闭载具失败报警
        /// </summary>
        CloseCarrierFailed = 25,

        /// <summary>
        /// 载物台晶圆真空错误报警
        /// </summary>
        StageWaferVacError = 26,

        /// <summary>
        /// 测量时加载映射（图）异常报警
        /// </summary>
        LoadMapAbnormalWhenMeasure = 27,

        /// <summary>
        /// 载物台输入输出（IO）错误报警
        /// </summary>
        StageInIOError,

        /// <summary>
        /// EFEM 的 E84 协议错误报警
        /// </summary>
        EFEME84Error,

        /// <summary>
        /// 温度报警
        /// </summary>
        TemperatureAlarm,

        /// <summary>
        /// EFEM 输入输出（IO）错误报警
        /// </summary>
        EFEMInIOError,

        /// <summary>
        /// 相机报警
        /// </summary>
        CameraAlarm,

        /// <summary>
        /// StageAlarm
        /// </summary>
        StageAlarm,

        /// <summary>
        /// 载物台注水报警
        /// </summary>
        WaterInjectionStageAlarm,

        /// <summary>
        /// EFEM 模块报警
        /// </summary>
        EFEMAlarm,

        /// <summary>
        /// 校准报警
        /// </summary>
        CalibrationAlarm,

        /// <summary>
        /// 配方参数报警
        /// </summary>
        RecipeParamAlarm,

        /// <summary>
        /// 任务报警
        /// </summary>
        JobAlarm,
    }

    /// <summary>
    /// 报警来源
    /// </summary>
    public enum AlarmSource
    {
        /// <summary>
        /// 无特定来源
        /// </summary>
        None,

        /// <summary>
        /// 设备前端模块（EFEM）
        /// </summary>
        EFEM,

        /// <summary>
        /// 传感器
        /// </summary>
        Sensor,

        /// <summary>
        /// 设备门
        /// </summary>
        ToolDoor,

        /// <summary>
        /// 不间断电源
        /// </summary>
        UPS,

        /// <summary>
        /// 系统操作
        /// </summary>
        SystemOperation,

        /// <summary>
        /// 测量任务
        /// </summary>
        MeasureJob,

        /// <summary>
        /// 用户名相关参数
        /// </summary>
        UserSetParemater,

        /// <summary>
        /// 工艺任务
        /// </summary>
        ProcessJob,

        /// <summary>
        /// 控制任务
        /// </summary>
        ControlJob,

        /// <summary>
        /// 载具（如晶圆盒）
        /// </summary>
        Carrier,

        /// <summary>
        /// 加载晶圆
        /// </summary>
        LoadWafer,

        /// <summary>
        /// 卸载晶圆
        /// </summary>
        UnLoadWafer,

        /// <summary>
        /// 晶圆 ID 识别
        /// </summary>
        RecognizeWaferID,

        /// <summary>
        /// IO 变量
        /// </summary>
        IOVariable,


        /// <summary>
        /// 硬件
        /// </summary>
        Hardware,

        /// <summary>
        /// 系统磁盘空间
        /// </summary>
        SystemDiskSpace,

        /// <summary>
        /// 软件版本
        /// </summary>
        SoftwareVersion,

        /// <summary>
        /// 配方名称唯一性
        /// </summary>
        RecipeNameUnique,

        /// <summary>
        /// ISES 相关参数
        /// </summary>
        SomeParematerISES,

        /// <summary>
        /// 镜头或偏振器（ISES 系统）
        /// </summary>
        LensOrPolarISES,
        All
    }


    /// <summary>
    /// 报警级别
    /// </summary>
    public enum AlarmLevel
    {
        All = 10,
        /// <summary>
        /// 没有使用该等级
        /// </summary>
        NotUsed = 0,

        /// <summary>
        /// 可能对人体危险的情况，Job立即停止
        /// </summary>
        PersonalSafety = 1,

        /// <summary>
        /// 可能对设备危险的情况，Job立即停止
        /// </summary>
        EquipmentSafety = 2,

        /// <summary>
        /// 参数变化超出预定义限制，可能损坏产品，Job执行Abort
        /// </summary>
        ParameterControlWarning = 3,

        /// <summary>
        /// 参数变化超出合理的控制限制 - 可能表示设备故障，Job执行Abort
        /// </summary>
        ParamterControlError = 4,

        /// <summary>
        /// 无法恢复的错误,在恢复正常使用设备之前需要采取干预措施。Job执行Abort
        /// </summary>
        IrrecoverableError = 5,

        /// <summary>
        /// 发生意外情况，但操作可以继续，Job继续
        /// </summary>
        EquipmentStatusWarning = 6,

        /// <summary>
        /// 注意标记 - 来自过程程序的信号，表明已经达到特定的步骤，Job继续
        /// </summary>
        AttentionFlags = 7,

        /// <summary>
        /// 数据完整性 - 可能导致数据丢失的情况; 通常与Stream 6有关，Job继续
        /// </summary>
        DataIntegories = 8,
    }


    /// <summary>
    /// 报警状态
    /// </summary>
    public enum AlarmState
    {
        /// <summary>
        /// 报警已触发
        /// </summary>
        Set = 1,

        /// <summary>
        /// 报警已清除
        /// </summary>
        Cleared = 0
    }

    /// <summary>
    /// 报警过滤类型
    /// </summary>
    public enum alarmFilterType
    {
        AlarmLevel,
        AlarmSource,
        AlarmType
    }

    #region AnimationUse
    /// <summary>
    /// Foup Dock状态
    /// </summary>
    public enum FoupDockState
    {
        Dock,
        Undock,
        Unknown
    }

    /// <summary>
    /// Foup Door状态
    /// </summary>
    public enum FoupDoorState
    {
        Open,
        Close,
        Unknown
    }
    /// <summary>
    /// 模块
    /// </summary>
    public enum ModuleName
    {
        ROBOT,
        LP1,
        LP2,
        Aligner,
        Buffer,
        PM,
        LP3,
        TurnOver,
        ID,
        PLC,
        SYSTEM,
        LLA,
        Cassette,
        LoadLock,
        Cooling

    }
    #endregion

    /// <summary>
    /// 手臂枚举
    /// </summary>
    public enum eARM
    {
        ARM1,
        ARM2
    }

    /// <summary>
    /// EFEM部件枚举
    /// </summary>
    public enum eDevice
    {
        ARM1,
        ARM2,
        LP1,
        LP2,
        ALIGNER,
        FLIPPER,
        STAGE
    }

    /// <summary>
    /// EFEM�������ȡ���ϵ�λ��
    /// </summary>
    public enum ePickPlacePostion
    {
        LP1,
        LP2,
        ALIGNER,
        STAGE
    }


    /// <summary>
    /// 动画枚举
    /// </summary>
    public enum eAnimation
    {
        SB_ARM1_LP1_GOTO,
        SB_ARM1_LP1_BACK,
        SB_ARM1_LP2_GOTO,
        SB_ARM1_LP2_BACK,
        SB_ARM2_LP1_GOTO,
        SB_ARM2_LP1_BACK,
        SB_ARM2_LP2_GOTO,
        SB_ARM2_LP2_BACK,

        SB_ARM1_ALIGNER_GOTO,
        SB_ARM1_ALIGNER_BACK,
        SB_ARM2_ALIGNER_GOTO,
        SB_ARM2_ALIGNER_BACK,

        SB_ARM1_FLIPPER_GOTO,
        SB_ARM1_FLIPPER_BACK,
        SB_ARM2_FLIPPER_GOTO,
        SB_ARM2_FLIPPER_BACK,

        SB_ARM1_STAGE_GOTO,
        SB_ARM1_STAGE_BACK,
        SB_ARM2_STAGE_GOTO,
        SB_ARM2_STAGE_BACK

    }

    /// <summary>
    /// Wafer类型
    /// </summary>
    public enum eWaferType
    {
        NoPattern,
        Pattern
    }



    /// <summary>
    /// 弹窗按钮结果枚举
    /// </summary>
    public enum ButtonResult
    {
        None,
        OK,
        Cancel,
        Yes,
        No
    }

    /// <summary>
    /// 权限类型枚举
    /// </summary>
    public enum PermissionType
    {
        Recipe,
        History,
        Manual,
        Config
    }

    public enum eVariableType
    {
        SV,
        DV,
        EC
    }

    public enum eMachineState
    {
        IDLE = 1,
        RUN,
        ALARM
    }

    //public enum SecsFormat
    //{
    //    List = 0b_0000_00,
    //    Binary = 0b_0010_00,
    //    Boolean = 0b_0010_01,
    //    ASCII = 0b_0100_00,
    //    JIS8 = 0b_0100_01,
    //    I8 = 0b_0110_00,
    //    I1 = 0b_0110_01,
    //    I2 = 0b_0110_10,
    //    I4 = 0b_0111_00,
    //    F8 = 0b_1000_00,
    //    F4 = 0b_1001_00,
    //    U8 = 0b_1010_00,
    //    U1 = 0b_1010_01,
    //    U2 = 0b_1010_10,
    //    U4 = 0b_1011_00,
    //}
    public enum eVariableName
    {
        MachineState = 1001,       //SV I1 1:IDLE 2:RUN 3:ALARM 
        EquipmentModel,         //EC ASCII
        ControlState,           //SV I1 1:OFFLINE 2:ONLINELOCAL 3:ONLINEREMOTE
        CurrentControlJob,      //DV ASCII
        CurrentProcessJob,      //DV ASCII
        CurrentControlJobState, //DV I1
        CurrentProcessJobState, //DV I1
        CurrentRecipe,          //SV ASCII
        CurrentLot,          //DV ASCII
        CurrentLoadPort,     //DV I1 1:LP1 2:ONLINELOCAL 3:ONLINEREMOTE
        CurrentCarrierID,     //DV ASCII
        CurrentWaferID,     //DV ASCII
        Rows,                //DV U4
        Columns,             //DV U4
        CurrentRow,          //DV U4
        CurrentColumn,       //DV U4
        DieShift,            //DV F8
        SOH,                 //DVF8
        TTV,                 //DV F8
        Warp,                //DV F8
    }

    public enum eEventName
    {
        MachineStateChanged = 2001,
        ControlStateChenged,
        ControlJobStateChanged,
        ProcessJobStateChanged,
        MaterialArrived,
        MaterialRemoved,
        ReadyToLoad,
        ReadyToUnload,
        CarrierIDAvailable,
        CarrierIDReadFailed,
        CarrierClamped,
        CarrierUnclamped,
        CarrierDocked,
        CarrierUndocked,
        CarrierDoorOpened,
        CarrierDoorClosed,
        CarrierMapAvailable,
        CarrierMapFailed,
        AccessModeChanged,
        ResultSend,
        Occupied,
        Unoccupied,
        WaferProcessStart,
        WaferProcessEnd,
        SlotmapVerifySuccess,
        SlotmapVerifyFailed,

    }

    public enum eCarrierAction
    {
        ProceedWithCarrier,
        ProceedWithSlotMap,
        CarrierRelease
    }

    public enum eHostCommand
    {
        PP_SELECT,
        START
    }


    /// <summary>
    /// 采集卡层级枚举
    /// </summary>
    public enum ParameterLevel
    {
        /// <summary>
        /// 采集卡接口层级
        /// </summary>
        Interface,
        /// <summary>
        /// 设备层级
        /// </summary>
        Device,
        /// <summary>
        /// 相机层级
        /// </summary>
        Camera
    }

    /// <summary>
    /// 连接类型
    /// </summary>
    public enum ConnectionType
    {
        /// <summary>
        /// 直连相机（GigE/USB等）
        /// </summary>
        Direct,

        /// <summary>
        /// 采集卡相机
        /// </summary>
        FrameGrabber
    }

    /// <summary>
    /// 相机状态
    /// </summary>
    public enum CameraStatus
    {
        /// <summary>
        /// 未知
        /// </summary>
        Unknown,

        /// <summary>
        /// 已断开
        /// </summary>
        Disconnected,

        /// <summary>
        /// 连接中
        /// </summary>
        Connecting,

        /// <summary>
        /// 已连接
        /// </summary>
        Connected,

        /// <summary>
        /// 采集中
        /// </summary>
        Grabbing,

        /// <summary>
        /// 错误
        /// </summary>
        Error
    }

    /// <summary>
    /// 触发模式
    /// </summary>
    public enum TriggerMode
    {
        /// <summary>
        /// 关闭触发（自由运行）
        /// </summary>
        Off,

        /// <summary>
        /// 开启触发
        /// </summary>
        On
    }


    /// <summary>
    /// 触发源
    /// </summary>
    public enum TriggerSource
    {
        /// <summary>
        /// 软触发
        /// </summary>
        Software,

        /// <summary>
        /// CXP链路触发
        /// </summary>
        LinkTrigger0,

        /// <summary>
        /// CXP输入
        /// </summary>
        CXPin,

        /// <summary>
        /// 硬件IO Line0
        /// </summary>
        Line0,

        /// <summary>
        /// 硬件IO Line1
        /// </summary>
        Line1,

        /// <summary>
        /// 硬件触发
        /// </summary>
        Hardware
    }

    /// <summary>
    /// 触发激活方式
    /// </summary>
    public enum TriggerActivation
    {
        /// <summary>
        /// 上升沿
        /// </summary>
        RisingEdge,

        /// <summary>
        /// 下降沿
        /// </summary>
        FallingEdge,

        /// <summary>
        /// 任意边沿
        /// </summary>
        AnyEdge,

        /// <summary>
        /// 高电平
        /// </summary>
        LevelHigh,

        /// <summary>
        /// 低电平
        /// </summary>
        LevelLow
    }

    /// <summary>
    /// 像素格式
    /// </summary>
    public enum PixelFmat
    {
        /// <summary>
        /// 单通道灰度8位
        /// </summary>
        Mono8 = 0x01080001,

        /// <summary>
        /// 单通道灰度10位
        /// </summary>
        Mono10 = 0x01100003,

        /// <summary>
        /// 单通道灰度12位
        /// </summary>
        Mono12 = 0x01100005,

        /// <summary>
        /// Bayer RG 8位
        /// </summary>
        BayerRG8 = 0x01080009,

        /// <summary>
        /// Bayer RG 10位
        /// </summary>
        BayerRG10 = 0x0110000D,

        /// <summary>
        /// Bayer RG 12位
        /// </summary>
        BayerRG12 = 0x01100011,

        /// <summary>
        /// RGB8
        /// </summary>
        RGB8 = 0x02180014,

        /// <summary>
        /// BGR8
        /// </summary>
        BGR8 = 0x02180015

    }

    /// <summary>
    /// ROI类型枚举
    /// </summary>
    public enum RoiType
    {
        /// <summary>
        /// 无
        /// </summary>
        None,

        /// <summary>
        /// 矩形
        /// </summary>
        Rectangle,

        /// <summary>
        /// 旋转矩形
        /// </summary>
        RotatedRectangle,

        /// <summary>
        /// 圆形
        /// </summary>
        Circle,

        /// <summary>
        /// 椭圆
        /// </summary>
        Ellipse,

        /// <summary>
        /// 多边形
        /// </summary>
        Polygon,

        /// <summary>
        /// 自由区域
        /// </summary>
        FreeRegion
    }

    /// <summary>
    /// Define Report 返回值
    /// </summary>
    public enum eDRACK
    {
        OK = 0,
        OutOfSpace,
        InvalidFormat,
        RPTIDAlreadyDefined,
        InvalidVID
    }

    /// <summary>
    /// Link Report 返回值
    /// </summary>
    public enum eLRACK
    {
        OK = 0,
        OutOfSpace,
        InvalidFormat,
        CEIDAlreadyDefined,
        InvalidCEID,
        InvalidRPTID
    }

    /// <summary>
    /// Enable Disable Event 返回值
    /// </summary>
    public enum eERACK
    {
        OK = 0,
        Denied
    }

    /// <summary>
    /// 相机调试界面的触发模式枚举
    /// </summary>
    public enum CollectMode
    {
        None,
        /// <summary>
        /// 自由运行
        /// </summary>
        FreeRun,

        /// <summary>
        /// 软触发
        /// </summary>
        Software,   // 

        /// <summary>
        /// 硬触发
        /// </summary>
        Hardware    // 
    }

    /// <summary>
    /// EFEM 品牌
    /// </summary>
    public enum eEFEMBrand
    {
        ST,
        XW,
        FCD
    }

    /// <summary>
    /// 语言选择
    /// </summary>
    public enum eLanguage
    {
        ENG,
        CHN
    }


    public enum eEFEMMode
    {
        Manual,
        Auto
    }


    public enum eCAACK
    {
        OK,
        InvalidCommand,
        CannotPerformNow,
        InvalidDataOrArgument,
        InitialedForAsynchronousCompletion,
        Rejected,
        CommandPerformedWithError
    }

    public enum CameraType
    { 
        RedLightCamera,
        WhiteLightCamera
    }

    public enum LightType : int
    {
        RedLight,
        WhiteLight
    }

    /// <summary>
    /// 供光源工厂创建实例使用的光源控制器品牌
    /// </summary>
    public enum LightBrand : int
    {
        RedLight
    }

    /// <summary>
    /// 通信方式枚举
    /// </summary>
    public enum Protocol : int
    {
        TCP = 0,
        SerialPort
    }

    /// <summary>
    /// 定义功能码枚举 
    /// </summary>
    public enum LightFunctionCode : ushort
    {
        /// <summary>
        /// 亮度寄存器地址 = 1
        /// </summary>
        Intensity = 0x01,

        /// <summary>
        /// 触发模式寄存器地址 = 81
        /// </summary>
        TriggerMode = 0x51,

        /// <summary>
        /// 光源开关寄存器地址 = 1555
        /// </summary>
        LightSwitch = 0x0613
    }

}
