
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Xml.Serialization;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// ControlState状态枚举
    /// </summary>
    public enum eControlState
    {
        OFFLINE,
        ONLINE,
        LOCAL,
        REMOTE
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
        /// <summary>
        /// 气压报警
        /// </summary>
        CDAAlarm = 5001,

        /// <summary>
        /// 真空报警
        /// </summary>
        VACAlarm,

        /// <summary>
        /// 门异常报警
        /// </summary>
        DoorAbnormalAlarm,

        /// <summary>
        /// 载具 ID 读取报警
        /// </summary>
        ReadCarrierIDAlarm,

        /// <summary>
        /// 锁定 / 解锁报警
        /// </summary>
        LockUnlockAlarm,

        /// <summary>
        /// 对接 / 脱开报警
        /// </summary>
        DockUndockAlarm,

        /// <summary>
        /// 开关门报警
        /// </summary>
        OpenCloseDoorAlarm,

        /// <summary>
        /// 走到等待位报警
        /// </summary>
        GoToAlarm,

        /// <summary>
        /// 映射信息读取报警
        /// </summary>
        ReadMappingAlarm,

        /// <summary>
        /// 晶圆存在性报警
        /// </summary>
        WaferPresenceAlarm,

        /// <summary>
        /// EFEM状态报警
        /// </summary>
        EFEMStateAlarm,

        /// <summary>
        /// 载具 ID验证报警
        /// </summary>
        CarrierIDVerifyAlarm,

        /// <summary>
        /// 卡槽映射验证报警
        /// </summary>
        SlotMapVerifyAlarm,

        /// <summary>
        /// 晶圆取放报警
        /// </summary>
        PickAndPlaceAlarm,

        /// <summary>
        /// 升降机构报警
        /// </summary>
        LiftAlarm,

        /// <summary>
        /// E84 通信报警
        /// </summary>
        E84Alarm,

        /// <summary>
        /// 紧急报警
        /// </summary>
        EmergencyAlarm,

        /// <summary>
        /// 轴报警
        /// </summary>
        MotionAlarm,

        /// <summary>
        /// 算法报警
        /// </summary>
        AlgoAlarm,

        /// <summary>
        /// FFU 报警
        /// </summary>
        FFUAlarm,

        /// <summary>
        /// 温度报警
        /// </summary>
        TemperatureAlarm,

        /// <summary>
        /// 转塔机构报警
        /// </summary>
        TurrelAlarm,

        /// <summary>
        /// 相机报警
        /// </summary>
        CameraAlarm,

        /// <summary>
        /// 数据库通信报警
        /// </summary>
        ComToDBAlarm,

        /// <summary>
        /// 激光报警
        /// </summary>
        LaserAlarm,

        /// <summary>
        /// 	晶圆 ID 报警
        /// </summary>
        WaferIDAlarm,

        /// <summary>
        /// IO 报警
        /// </summary>
        IOAlarm,

        /// <summary>
        /// 传感器报警
        /// </summary>
        SensorAlarm,

        /// <summary>
        /// Job 报警
        /// </summary>
        JobAlarm,

        /// <summary>
        /// 图片异常报警
        /// </summary>
        ImageAlarm,

        /// <summary>
        /// 其他报警
        /// </summary>
        OtherAlarm,

        /// <summary>
        /// 软件Alarm
        /// </summary>
        SoftwareAlarm,

        /// <summary>
        /// 全级别筛选（非实际报警级别，用于查询/统计时筛选所有等级）
        /// </summary>
        All = 10
    }

    /// <summary>
    /// 报警来源枚举（半导体设备场景）
    /// </summary>
    public enum AlarmSource
    {
        /// <summary>
        /// 硬件报警：设备物理部件/硬件模块故障（如传感器、电机、相机、气动/真空单元、IO模块等）
        /// 对应场景：CDA压力异常、真空传感器故障、机械臂卡滞、相机硬件损坏、急停按钮触发等
        /// </summary>
        Hardware,

        /// <summary>
        /// 软件报警：系统软件/通信/配置层面故障（如程序逻辑错误、通信协议异常、数据库连接失败、工单配置错误等）
        /// 对应场景：E84通信中断、数据库写入失败、IO信号解析错误、工单参数错误、软件进程崩溃等
        /// </summary>
        Software,

        /// <summary>
        /// 算法报警：内置业务算法执行异常（如晶圆对齐算法、缺陷检测算法、路径规划算法、图像识别算法等）
        /// 对应场景：算法计算超时、特征提取失败、对齐偏差超阈值、图像拼接错误、模型加载失败等
        /// </summary>
        Algorithm,

        /// <summary>
        /// 全级别筛选（非实际报警级别，用于查询/统计时筛选所有等级）
        /// </summary>
        All = 10
    }


    /// <summary>
    /// 核心规则：级别数值越小，优先级越高，对生产的影响越严重
    /// </summary>
    public enum AlarmLevel
    {
        /// <summary>
        /// 未使用等级（兜底占位，无实际业务含义）
        /// </summary>
        NotUsed = 0,

        /// <summary>
        /// 人身安全级（最高优先级）
        /// 场景：可能对操作人员造成人身危险的情况（如急停触发、光栅报警、高压泄漏、激光安全联锁触发）
        /// 处置：Job立即停止，设备全机急停，需人工复位+安全排查后才能重启
        /// </summary>
        PersonalSafety = 1,

        /// <summary>
        /// 设备安全级
        /// 场景：可能导致设备硬件损坏的情况（如电机过载、真空腔体超压、运动轴超程、激光功率异常）
        /// 处置：Job立即停止，设备锁定关键机构，需运维排查故障后恢复
        /// </summary>
        EquipmentSafety = 2,

        /// <summary>
        /// 产品风险级（参数超限）
        /// 场景：工艺参数超出预定义安全阈值，可能导致晶圆/Die损坏（如温度/压力超限、对齐偏差超阈值）
        /// 处置：Job立即终止（Abort），暂停当前批次加工，需复核参数后重启
        /// </summary>
        ProductRiskParameterWarning = 3,

        /// <summary>
        /// 设备故障级（参数失控）
        /// 场景：核心控制参数超出合理范围，表明设备硬件/软件故障（如传感器信号漂移、气动压力失控）
        /// 处置：Job立即终止（Abort），设备进入故障保护状态，需校准/维修后恢复
        /// </summary>
        ParameterControlError = 4,

        /// <summary>
        /// 不可恢复故障级
        /// 场景：设备核心模块失效，无自动恢复可能（如真空泵故障、机械臂卡滞、相机硬件损坏、数据库通信中断）
        /// 处置：Job立即终止（Abort），设备无法继续运行，需人工干预维修（如更换部件、重装软件）
        /// </summary>
        IrrecoverableError = 5,

        /// <summary>
        /// 设备状态警告级
        /// 场景：设备出现非致命异常，但可继续运行（如FFU风速偏低、过滤器堵塞预警、温度接近阈值）
        /// 处置：Job继续执行，系统记录报警日志，提醒运维后续排查（不影响当前工单）
        /// </summary>
        EquipmentStatusWarning = 6,

        /// <summary>
        /// 流程关注级
        /// 场景：生产流程到达关键步骤的标记信号（如晶圆完成对齐、载具对接到位、工单执行到指定工序）
        /// 处置：Job正常继续，仅作为流程节点提示，无故障含义
        /// </summary>
        ProcessAttentionFlag = 7,

        /// <summary>
        /// 数据完整性警告级
        /// 场景：可能导致生产数据丢失/异常的情况（如晶圆ID读取失败、Mapping数据未同步、日志写入超时）
        /// 处置：Job继续执行，系统触发数据备份/重试机制，需后续核对数据完整性（如Stream 6数据链路异常）
        /// </summary>
        DataIntegrityWarning = 8,

        /// <summary>
        /// 全级别筛选（非实际报警级别，用于查询/统计时筛选所有等级）
        /// </summary>
        All = 10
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
        ARM1 = 1,
        ARM2
    }

    /// <summary>
    /// EFEM部件枚举
    /// </summary>
    public enum eEFEMDevice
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
    /// EFEM取放料位置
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
    /// Wafer类型
    /// </summary>
    public enum MarkType
    {
        [Display(Name = "Custom")]
        Custom,
        [Display(Name = "LeftTop Two Corner")]
        LeftTopTwoCorner,
        [Display(Name = "Right Two Corner")]
        RightTopTwoCorner,
        [Display(Name = "Four Corner")]
        FourCorner,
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
        MachineState = 1001,       //SV U1 1:IDLE 2:RUN 3:ALARM 
        EquipmentModel,         //EC ASCII
        ControlState,           //SV U1 1:OFFLINE 2:ONLINELOCAL 3:ONLINEREMOTE
        CurrentControlJob,      //DV ASCII
        CurrentProcessJob,      //DV ASCII
        CurrentControlJobState, //DV U1
        CurrentProcessJobState, //DV U1
        CurrentRecipe,          //SV ASCII
        CurrentLot,          //DV ASCII
        CurrentLoadPortNum,     //DV U1 1:LP1 2:LP2
        CurrentCarrierID,     //DV ASCII
        SlotMap,            //DV ASCII
        AccessMode,         //DV U1 1:AUTO 2:MANUAL
        CurrentSubstrateID,     //DV ASCII
        CurrentSubstrateLocation, //DV ASCII
        Rows,                //DV U4
        Columns,             //DV U4
        CurrentRow,          //DV U4
        CurrentColumn,       //DV U4
        DieShift,            //DV ASCII
        SOH,                 //DV ASCII
        TTV,                 //DV ASCII
        Warp,                //DV ASCII
    }

    public enum eEventName
    {
        MachineStateChanged = 2001,
        ControlStateChanged,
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
        InitCompleted,
    }

    public enum eCarrierAction
    {
        ProceedWithCarrier,
        ProceedWithSlotMap,
        CancelCarrier,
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
    /// 触发极性反转 -> 设置触发上升沿还是下降沿
    /// </summary>
    public enum LineInverter
    {
        /// <summary>
        /// 反转
        /// </summary>
        True,

        /// <summary>
        /// 不反转
        /// </summary>
        False,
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
    }

    /// <summary>
    /// ROI种类--普通ROI/卡尺ROI等，区别在于绘制方式不同
    /// </summary>
    public enum RoiKind
    {
        /// <summary>
        /// 普通ROI
        /// </summary>
        Normal,
        /// <summary>
        /// 卡尺ROI
        /// </summary>
        Callipers,
    }

    public enum RoiColor
    {
        Blue,
        Green,
        Red,
        Yellow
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
        AUTO = 1,
        MANUAL,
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

    /// <summary>
    /// 提供给内部识别是那个相机
    /// </summary>
    public enum CameraType
    {
        RedLightCamera,
        WhiteLightCamera
    }

    /// <summary>
    /// 供光源工厂创建实例使用的光源控制器品牌
    /// </summary>
    public enum LightBrand
    {
        RedLight,
        WhiteLight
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

    /// <summary>
    /// 供内部调用的转塔ID
    /// </summary>
    public enum ETurretID : int
    {
        Turret = 0,
        Turret1,
    }

    /// <summary>
    /// 供转塔工厂创建实例使用的转塔品牌
    /// </summary>
    public enum ETurretBrand : int
    {
        MFOPT = 0,
        Other
    }


    /// <summary>
    /// 放大倍率枚举
    /// </summary>
    /// 
    public enum Magnification
    {
        /// <summary>
        /// 2倍镜头
        /// </summary>
        [Description("2X")]
        Lens_2X = 2,

        /// <summary>
        /// 5倍镜头
        /// </summary>
        [Description("5X")]
        Lens_5X = 5,

        /// <summary>
        /// 10倍镜头
        /// </summary>
        [Description("10X")]
        Lens_10X = 10
    }

    /// <summary>
    /// 喇叭状态
    /// </summary>
    public enum eBuzzerState
    {
        OFF,
        ON,
        KEEP
    }

    /// <summary>
    /// LED状态
    /// </summary>
    public enum eLedState
    {
        ON,
        OFF,
        BLINK,
        KEEP
    };

    /// <summary>
    /// TowerState
    /// </summary>
    public enum eTowerState
    {
        IDLE,
        RUN,
        SUCCEED,
        FOUPON,
        FOUPOFF,
        ALARM
    }

    /// <summary>
    /// Notch方向
    /// </summary>
    public enum NotchDirection:int
    {
        Unknown = -1,
        Top = 270,
        Bottom = 90,
        Left = 0,
        Right = 180
    };

    #region Caliper  卡尺功能  枚举
    /// <summary>
    /// 边缘极性类型
    /// </summary>
    public enum EdgeTransition
    {
        /// <summary>
        /// 所有边缘
        /// </summary>
        [Display(Name = "All")]
        All,

        /// <summary>
        /// 正向边缘（暗到亮）
        /// </summary>
        [Display(Name = "Positive")]
        Positive,

        /// <summary>
        /// 负向边缘（亮到暗）
        /// </summary>
        [Display(Name = "Negative")]
        Negative
    }

    /// <summary>
    /// 边缘选择策略
    /// </summary>
    public enum EdgeSelect
    {
        /// <summary>
        /// 选择所有边缘
        /// </summary>
        [Display(Name = "All")]
        All,

        /// <summary>
        /// 选择第一个边缘
        /// </summary>
        [Display(Name = "First")]
        First,

        /// <summary>
        /// 选择最后一个边缘
        /// </summary>
        [Display(Name = "Last")]
        Last,

        /// <summary>
        /// 选择幅度最大的边缘
        /// </summary>
        [Display(Name = "Max")]
        Max
    }

    /// <summary>
    /// 卡尺类型
    /// </summary>
    public enum CaliperType
    {
        /// <summary>
        /// 线性卡尺
        /// </summary>
        Linear,

        /// <summary>
        /// 圆形卡尺
        /// </summary>
        Circle,
    }

    public enum FitType
    {
        /// <summary>
        /// 最小二乘法
        /// </summary>
        LeastSquares,

        /// <summary>
        /// Tukey鲁棒拟合
        /// </summary>
        Tukey,

        /// <summary>
        /// Huber鲁棒拟合
        /// </summary>
        Huber,

        /// <summary>
        /// RANSAC拟合
        /// </summary>
        Ransac
    }

    /// <summary>
    /// 测量类型
    /// </summary>
    public enum MeasureKind
    {
        /// <summary>
        /// 距离测量
        /// </summary>
        Distance,

        /// <summary>
        /// 角度测量
        /// </summary>
        Angle,

        /// <summary>
        /// 中心偏移测量
        /// </summary>
        CenterOffset,

        /// <summary>
        /// 基准坐标测量
        /// </summary>
        BaseCoordinates,

        /// <summary>
        /// 拟合直线
        /// </summary>
        FittedLine
    }
    #endregion
    /// <summary>
    /// 塔灯枚举
    /// </summary>
    public enum eTowerLed
    {
        RED,
        GREEN,
        BLUE,
        YELLOW,
    }


    /// <summary>
    /// 设备之间的位置关系枚举
    /// 大多作为获取XY和相机Z轴聚焦位的方法入参
    /// </summary>
    public enum DevicePosRelation
    {
        /// <summary>
        /// 白光相机
        /// </summary>
        WhiteLightCamera,

        /// <summary>
        /// 红光相机
        /// </summary>
        RedLightCamera,

        /// <summary>
        /// SOH测高传感器
        /// </summary>
        SOH
    }


    /// <summary>
    /// 显示图层类型（按渲染顺序从底到顶排列）
    /// </summary>
    public enum DisplayLayerType
    {
        /// <summary>
        /// 图像层 - 最底层
        /// </summary>
        Image = 0,

        /// <summary>
        /// 轮廓层 - 算法结果轮廓
        /// </summary>
        Contours = 1,

        /// <summary>
        /// ROI层 - 感兴趣区域
        /// </summary>
        Rois = 2,

        /// <summary>
        /// 辅助线层 - 十字线、网格线
        /// </summary>
        Guides = 3,

        /// <summary>
        /// 标注层 - 文字、箭头等标注
        /// </summary>
        Annotations = 4
    }

    /// <summary>
    /// 标注类型枚举
    /// </summary>
    public enum AnnotationType
    {
        /// <summary>
        /// 文本标注
        /// </summary>
        Text,

        /// <summary>
        /// 十字标注
        /// </summary>
        Cross,

        /// <summary>
        /// 箭头标注
        /// </summary>
        Arrow,

        /// <summary>
        /// 圆形标注
        /// </summary>
        Circle,

        /// <summary>
        /// 线段标注
        /// </summary>
        Line,

        /// <summary>
        /// 矩形标注
        /// </summary>
        Rectangle,

        /// <summary>
        /// 多边形标注
        /// </summary>
        Polygon
    }

    public enum EraserToolType
    {
        None,
        /// <summary>
        /// 擦除
        /// </summary>
        Subtract,
        /// <summary>
        /// 添加
        /// </summary>
        Union
    }
    /// <summary>
    /// 取放料流程状态机
    /// </summary>
    public enum eStateFlow
    {
        Init,
        CheckFlowState,
        PickFromLoadPort_ARM1,
        PickFromLoadPort_ARM2,
        PlaceToAligner_ARM1,
        PlaceToAligner_ARM2,
        Align,
        PickFromAligner_ARM1,
        PickFromAligner_ARM2,
        PickFromFlipper_ARM1,
        PickFromFlipper_ARM2,
        PlaceToFlipper_ARM1,
        PlaceToFlipper_ARM2,
        PlaceToStage_ARM1,
        PlaceToStage_ARM2,
        Measure,
        PickFromStage_ARM1,
        PickFromStage_ARM2,
        PlaceToLoadPort_ARM1,
        PlaceToLoadPort_ARM2,
        Quit,
    }

    /// <summary>
    /// 
    /// </summary>
    public enum eSequenceStep
    {
        Prepare,
        Cycle
    }
    public enum TeachButton
    {
        OK = 0,
        OKCancel = 1,
        YesNoCancel = 3,
        YesNo = 4,
        Next = 5,
        NextCancel = 6,
    }
    public enum ReferencePointType
    {
        //把两个或者多个Mark点连起来得到一个基准点，比如一个Die或者Unit的中心。然后多个Die组成参考坐标系
        ReferenceByDie,
        //把两个或者多个Mark作为参考坐标系
        ReferenceByMark
    }
    public enum CoordinatesType
    {
        //wafer全局坐标系
        WaferCoordinates,
        //一个unit内部坐标系
        UnitCoordinates
    }
    public enum DieShiftFunc
    {
        Distance,
        Angle,
        CenterOffset,
        CenterOffsetAngle,
        DeltaXYAngleRef,
        StandardLCS
    }


    /// <summary>
    /// Crack 的 Die拼接方式
    /// </summary>
    public enum StitchSiteType : int
    {
        /// <summary>
        /// 康耐视硬拼接
        /// </summary>
        [Display(Name = "康耐视硬拼接")]
        CognexDirectStitch = 0,
        /// <summary>
        /// 形状匹配法
        /// </summary>
        [Display(Name = "形状匹配法")]
        JZAlgShapeMatch = 1,
        /// <summary>
        /// 纹理匹配法
        /// </summary>
        [Display(Name = "纹理匹配法")]
        JZAlgTextureMatchingMethod = 2,
        /// <summary>
        /// 全检
        /// </summary>
        [Display(Name = "形状+纹理匹配法")]
        JZAlgShapeMatchAndTextureMatchingMethod = 3,
    }

    public enum SelectDieCorner
    {
        LeftTop,
        RightDown
    }


    /// <summary>
    /// 金字塔层数类型
    /// </summary>
    public enum NumLevelsType
    {
        [Description("自动计算")]
        Auto = 0,

        [Description("1层")]
        Level1 = 1,

        [Description("2层")]
        Level2 = 2,

        [Description("3层")]
        Level3 = 3,

        [Description("4层")]
        Level4 = 4,

        [Description("5层")]
        Level5 = 5,

        [Description("6层")]
        Level6 = 6,

        [Description("7层")]
        Level7 = 7,

        [Description("8层")]
        Level8 = 8,

        [Description("9层")]
        Level9 = 9,

        [Description("10层")]
        Level10 = 10
    }

    /// <summary>
    /// 匹配度量方式
    /// </summary>
    public enum MetricType
    {
        [Description("考虑极性")]
        use_polarity,

        [Description("忽略全局极性")]
        ignore_global_polarity,

        [Description("忽略局部极性")]
        ignore_local_polarity,

        [Description("忽略颜色极性")]
        ignore_color_polarity
    }

    /// <summary>
    /// Site 扫描模式
    /// </summary>
    public enum ScanPatternType : int
    {
        /// <summary>
        /// 逐行扫描（每行都从左到右）
        /// </summary>
        [Display(Name = "逐行扫描")]
        RowByRow = 0,

        /// <summary>
        /// 蛇形扫描（弓字形，奇数行从左到右，偶数行从右到左）
        /// </summary>
        [Display(Name = "蛇形扫描")]
        Snake = 1,
    }

    public enum CrackPosMarkType
    {
        [Display(Name = "对位")]
        Counterpoint,
        [Display(Name = "检测")]
        CheckMark
    }
    public enum CaliperNumber
    {
        One,
        Two,
    }

    /// <summary>
    /// Zone类型枚举
    /// </summary>
    public enum ZoneType
    {
        /// <summary>
        /// 定位区域
        /// </summary>
        Positioning,

        /// <summary>
        /// 检测区域
        /// </summary>
        Inspection,

        /// <summary>
        /// 屏蔽区域
        /// </summary>
        Shielded
    }

    /// <summary>
    /// 图像合并模式
    /// </summary>
    public enum ImageMergeMode
    {
        /// <summary>
        /// 与操作
        /// </summary>
        And,

        /// <summary>
        /// 或操作
        /// </summary>
        Or,

        /// <summary>
        /// 叠加显示
        /// </summary>
        Overlay
    }

    /// <summary>
    /// AI模型类型枚举
    /// </summary>
    public enum EAIModelType
    {
        GrayWaferStreet,
        ColorWaferStreet,
        Classification,
        Segmentation,
        Detection
    }

    /// <summary>
    /// Crack检测晶圆类型
    /// </summary>
    public enum InspectWaferType
    {
        /// <summary>
        /// 缺陷检测
        /// </summary>
        DefectInspect
    }
}
