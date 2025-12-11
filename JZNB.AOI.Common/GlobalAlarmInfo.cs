using JZNB.AOI.Common;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals
{
    /// <summary>
    /// 报警配置信息
    /// </summary>
    public class AlarmConfigInfo
    {
        public AlarmCode Code { get; set; }
        public AlarmType Type { get; set; }
        public AlarmSource Source { get; set; }
        public AlarmLevel Level { get; set; }
        public string Message { get; set; }
        public bool ShowAlarmUI { get; set; }
    }

    /// <summary>
    /// 统一报警编码（一个编码 = 一条完整报警）
    /// </summary>
    public enum AlarmCode
    {
        #region 气压报警 (5001xxx)

        [Description("气压异常")]
        CDA_General = 5001000,

        [Description("LP1气压异常")]
        CDA_LP1_Low = 5001001,

        [Description("LP2气压异常")]
        CDA_LP2_Low = 5001002,

        [Description("主气压过低")]
        CDA_Main_Critical = 5001003,

        #endregion

        #region 真空报警 (5002xxx)

        [Description("真空异常")]
        VAC_General = 5002000,

        [Description("LP1真空吸附失败")]
        VAC_LP1_Fail = 5002001,

        [Description("LP2真空吸附失败")]
        VAC_LP2_Fail = 5002002,

        [Description("机械手真空吸附失败")]
        VAC_Robot_Fail = 5002003,

        #endregion

        #region 门报警 (5003xxx)

        [Description("门状态异常")]
        Door_General = 5003000,

        [Description("LP1门开关超时")]
        Door_LP1_Timeout = 5003001,

        [Description("LP2门开关超时")]
        Door_LP2_Timeout = 5003002,

        [Description("LP1门未关闭")]
        Door_LP1_NotClosed = 5003003,

        [Description("LP2门未关闭")]
        Door_LP2_NotClosed = 5003004,

        #endregion

        #region 轴报警 (5015xxx) - 按轴细分

        [Description("轴异常")]
        Motion_General = 5015000,

        // X轴
        [Description("X轴运动超时")]
        Motion_X_Timeout = 5015101,

        [Description("X轴限位触发")]
        Motion_X_Limit = 5015102,

        [Description("X轴驱动器报警")]
        Motion_X_DriverError = 5015103,

        [Description("X轴回零失败")]
        Motion_X_HomeFail = 5015104,

        // Y轴
        [Description("Y轴运动超时")]
        Motion_Y_Timeout = 5015201,

        [Description("Y轴限位触发")]
        Motion_Y_Limit = 5015202,

        [Description("Y轴驱动器报警")]
        Motion_Y_DriverError = 5015203,

        [Description("Y轴回零失败")]
        Motion_Y_HomeFail = 5015204,

        // Z轴
        [Description("Z轴运动超时")]
        Motion_Z_Timeout = 5015301,

        [Description("Z轴限位触发")]
        Motion_Z_Limit = 5015302,

        [Description("Z轴驱动器报警")]
        Motion_Z_DriverError = 5015303,

        [Description("Z轴回零失败")]
        Motion_Z_HomeFail = 5015304,

        // R轴（旋转轴）
        [Description("R轴运动超时")]
        Motion_R_Timeout = 5015401,

        [Description("R轴限位触发")]
        Motion_R_Limit = 5015402,

        [Description("R轴驱动器报警")]
        Motion_R_DriverError = 5015403,

        [Description("R轴回零失败")]
        Motion_R_HomeFail = 5015404,

        #endregion

        #region 相机报警 (5021xxx) - 按相机细分

        [Description("相机异常")]
        Camera_General = 5021000,

        // 相机1
        [Description("相机1连接失败")]
        Camera1_ConnectFail = 5021101,

        [Description("相机1采图超时")]
        Camera1_GrabTimeout = 5021102,

        [Description("相机1图像质量异常")]
        Camera1_QualityBad = 5021103,

        // 相机2
        [Description("相机2连接失败")]
        Camera2_ConnectFail = 5021201,

        [Description("相机2采图超时")]
        Camera2_GrabTimeout = 5021202,

        [Description("相机2图像质量异常")]
        Camera2_QualityBad = 5021203,

        #endregion

        #region E84报警 (5014xxx)

        [Description("E84通信异常")]
        E84_General = 5014000,

        [Description("E84握手超时")]
        E84_HandshakeTimeout = 5014001,

        [Description("E84信号异常")]
        E84_SignalError = 5014002,

        [Description("E84 LP1握手超时")]
        E84_LP1_Timeout = 5014011,

        [Description("E84 LP2握手超时")]
        E84_LP2_Timeout = 5014012,

        #endregion

        #region 紧急报警 (5019xxx)

        [Description("紧急停止")]
        Emergency_EMO = 5019001,

        [Description("安全光栅触发")]
        Emergency_LightCurtain = 5019002,

        [Description("安全门打开")]
        Emergency_SafetyDoor = 5019003,

        #endregion

        #region 算法报警 (5017xxx)

        [Description("算法异常")]
        Algo_General = 5017000,

        [Description("算法执行失败")]
        Algo_ExecuteFail = 5017001,

        [Description("算法处理超时")]
        Algo_Timeout = 5017002,

        [Description("算法初始化失败")]
        Algo_InitFail = 5017003,

        [Description("算法模型加载失败")]
        Algo_ModelLoadFail = 5017004,

        #endregion

        #region IO报警 (5025xxx)

        [Description("IO异常")]
        IO_General = 5025000,

        [Description("IO等待超时")]
        IO_WaitTimeout = 5025001,

        [Description("IO状态异常")]
        IO_StateError = 5025002,

        #endregion

        #region 数据库报警 (5022xxx)

        [Description("数据库连接异常")]
        DB_ConnectFail = 5022001,

        [Description("数据库写入失败")]
        DB_WriteFail = 5022002,

        [Description("数据库查询失败")]
        DB_QueryFail = 5022003,

        #endregion

        #region Job报警 (5027xxx)

        [Description("Job异常")]
        Job_General = 5027000,

        [Description("Job执行失败")]
        Job_ExecuteFail = 5027001,

        [Description("Job创建失败")]
        Job_CreateFail = 5027002,

        [Description("Job取消")]
        Job_Cancelled = 5027003,

        #endregion

        #region 晶圆报警 (5009xxx)

        [Description("晶圆存在性异常")]
        Wafer_General = 5009000,

        [Description("LP1晶圆检测异常")]
        Wafer_LP1_Detect = 5009001,

        [Description("LP2晶圆检测异常")]
        Wafer_LP2_Detect = 5009002,

        [Description("机械手晶圆丢失")]
        Wafer_Robot_Lost = 5009003,

        [Description("晶圆交叉污染")]
        Wafer_CrossSlot = 5009004,

        #endregion

        #region 温度报警 (5018xxx)

        [Description("温度异常")]
        Temperature_General = 5018000,

        [Description("设备温度过高")]
        Temperature_High = 5018001,

        [Description("设备温度过低")]
        Temperature_Low = 5018002,

        #endregion

        #region 激光报警 (5023xxx)

        [Description("激光异常")]
        Laser_General = 5023000,

        [Description("激光连接失败")]
        Laser_ConnectFail = 5023001,

        [Description("激光测量超时")]
        Laser_MeasureTimeout = 5023002,

        #endregion

        #region 传感器报警 (5026xxx)

        [Description("传感器异常")]
        Sensor_General = 5026000,

        [Description("传感器离线")]
        Sensor_Offline = 5026001,

        [Description("传感器数据异常")]
        Sensor_DataError = 5026002,

        #endregion
    }


    /// <summary>
    /// 全局报警信息  根据自己的需求进行添加
    /// </summary>
    public static class GlobalAlarmInfo
    {
        private static readonly ConcurrentDictionary<AlarmCode, AlarmConfigInfo> _configs = new();

        static GlobalAlarmInfo()
        {
            InitializeConfigs();
        }

        #region 初始化配置

        private static void InitializeConfigs()
        {

            //*********************************紧急报警 (PersonalSafety)*********************************
            //************************* 人身安全级 - 最高优先级，需全机急停 *************************

            Register(AlarmCode.Emergency_EMO,
                AlarmType.EmergencyAlarm,
                AlarmSource.Hardware,
                AlarmLevel.PersonalSafety,
                showUI: true);

            Register(AlarmCode.Emergency_LightCurtain,
                AlarmType.EmergencyAlarm,
                AlarmSource.Hardware,
                AlarmLevel.PersonalSafety,
                showUI: true);

            Register(AlarmCode.Emergency_SafetyDoor,
                AlarmType.EmergencyAlarm,
                AlarmSource.Hardware,
                AlarmLevel.PersonalSafety,
                showUI: true);


            //********************************* 设备安全级报警 (EquipmentSafety)*********************************
            //************************* 可能导致设备硬件损坏，需锁定关键机构 *************************
            // 轴限位触发 - 可能损坏机械结构
            Register(AlarmCode.Motion_X_Limit,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentSafety,
                showUI: true);

            Register(AlarmCode.Motion_Y_Limit,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentSafety,
                showUI: true);

            Register(AlarmCode.Motion_Z_Limit,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentSafety,
                showUI: true);

            Register(AlarmCode.Motion_R_Limit,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentSafety,
                showUI: true);

            // 主气压严重不足 - 可能导致气动机构损坏
            Register(AlarmCode.CDA_Main_Critical,
                AlarmType.CDAAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentSafety,
                showUI: true);

            //********************************* 产品风险级报警 (ProductRiskParameterWarning)*********************************
            //*************************  工艺参数超限，可能导致晶圆/Die损坏   *************************

            // 晶圆相关 - 直接影响产品
            Register(AlarmCode.Wafer_General,
                AlarmType.WaferPresenceAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ProductRiskParameterWarning);

            Register(AlarmCode.Wafer_LP1_Detect,
                AlarmType.WaferPresenceAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ProductRiskParameterWarning);

            Register(AlarmCode.Wafer_LP2_Detect,
                AlarmType.WaferPresenceAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ProductRiskParameterWarning);

            Register(AlarmCode.Wafer_Robot_Lost,
                AlarmType.WaferPresenceAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ProductRiskParameterWarning,
                showUI: true);

            Register(AlarmCode.Wafer_CrossSlot,
                AlarmType.WaferPresenceAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ProductRiskParameterWarning,
                showUI: true);

            // 相机图像质量异常 - 影响检测结果
            Register(AlarmCode.Camera1_QualityBad,
                AlarmType.CameraAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ProductRiskParameterWarning);

            Register(AlarmCode.Camera2_QualityBad,
                AlarmType.CameraAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ProductRiskParameterWarning);

            //********************************* 设备故障级报警 (ParameterControlError)*********************************
            //*************************  核心控制参数失控，表明硬件/软件故障    *************************

            // 温度异常 - 传感器/控制失控
            Register(AlarmCode.Temperature_General,
                AlarmType.TemperatureAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ParameterControlError);

            Register(AlarmCode.Temperature_High,
                AlarmType.TemperatureAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ParameterControlError);

            Register(AlarmCode.Temperature_Low,
                AlarmType.TemperatureAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ParameterControlError);

            // 传感器数据异常 - 信号漂移/失控
            Register(AlarmCode.Sensor_DataError,
                AlarmType.SensorAlarm,
                AlarmSource.Hardware,
                AlarmLevel.ParameterControlError);


            //********************************* 不可恢复故障级 (IrrecoverableError)*********************************
            //*************************  核心模块失效，无自动恢复可能，需人工维修    *************************

            // --- 轴故障 ---
            Register(AlarmCode.Motion_General,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_X_Timeout,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_X_DriverError,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_X_HomeFail,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_Y_Timeout,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_Y_DriverError,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_Y_HomeFail,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_Z_Timeout,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_Z_DriverError,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_Z_HomeFail,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_R_Timeout,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_R_DriverError,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Motion_R_HomeFail,
                AlarmType.MotionAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            // --- 相机故障 ---
            Register(AlarmCode.Camera_General,
                AlarmType.CameraAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Camera1_ConnectFail,
                AlarmType.CameraAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Camera1_GrabTimeout,
                AlarmType.CameraAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Camera2_ConnectFail,
                AlarmType.CameraAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Camera2_GrabTimeout,
                AlarmType.CameraAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            // --- 门故障 ---
            Register(AlarmCode.Door_LP1_Timeout,
                AlarmType.DoorAbnormalAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError,
                showUI: true);

            Register(AlarmCode.Door_LP2_Timeout,
                AlarmType.DoorAbnormalAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError,
                showUI: true);

            // --- 真空故障 ---
            Register(AlarmCode.VAC_LP1_Fail,
                AlarmType.VACAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.VAC_LP2_Fail,
                AlarmType.VACAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.VAC_Robot_Fail,
                AlarmType.VACAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            // --- 激光故障 ---
            Register(AlarmCode.Laser_General,
                AlarmType.LaserAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Laser_ConnectFail,
                AlarmType.LaserAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Laser_MeasureTimeout,
                AlarmType.LaserAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            // --- 传感器离线 ---
            Register(AlarmCode.Sensor_General,
                AlarmType.SensorAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Sensor_Offline,
                AlarmType.SensorAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            // --- IO故障 ---
            Register(AlarmCode.IO_General,
                AlarmType.IOAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.IO_WaitTimeout,
                AlarmType.IOAlarm,
                AlarmSource.Hardware,
                AlarmLevel.IrrecoverableError);

            // --- E84通信故障（Software层） ---
            Register(AlarmCode.E84_General,
                AlarmType.E84Alarm,
                AlarmSource.Software,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.E84_HandshakeTimeout,
                AlarmType.E84Alarm,
                AlarmSource.Software,
                AlarmLevel.IrrecoverableError,
                showUI: true);

            Register(AlarmCode.E84_LP1_Timeout,
                AlarmType.E84Alarm,
                AlarmSource.Software,
                AlarmLevel.IrrecoverableError,
                showUI: true);

            Register(AlarmCode.E84_LP2_Timeout,
                AlarmType.E84Alarm,
                AlarmSource.Software,
                AlarmLevel.IrrecoverableError,
                showUI: true);

            // --- 数据库连接故障（Software层） ---
            Register(AlarmCode.DB_ConnectFail,
                AlarmType.ComToDBAlarm,
                AlarmSource.Software,
                AlarmLevel.IrrecoverableError);

            // --- 算法故障（Algorithm层） ---
            Register(AlarmCode.Algo_General,
                AlarmType.AlgoAlarm,
                AlarmSource.Algorithm,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Algo_ExecuteFail,
                AlarmType.AlgoAlarm,
                AlarmSource.Algorithm,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Algo_InitFail,
                AlarmType.AlgoAlarm,
                AlarmSource.Algorithm,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Algo_ModelLoadFail,
                AlarmType.AlgoAlarm,
                AlarmSource.Algorithm,
                AlarmLevel.IrrecoverableError);

            // --- Job执行故障（Software层） ---
            Register(AlarmCode.Job_General,
                AlarmType.JobAlarm,
                AlarmSource.Software,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Job_ExecuteFail,
                AlarmType.JobAlarm,
                AlarmSource.Software,
                AlarmLevel.IrrecoverableError);

            Register(AlarmCode.Job_CreateFail,
                AlarmType.JobAlarm,
                AlarmSource.Software,
                AlarmLevel.IrrecoverableError);

            //*********************************  设备状态警告级 (EquipmentStatusWarning)*********************************
            //*************************  非致命异常，可继续运行，提醒后续排查      *************************


            // 气压异常 - 非严重情况
            Register(AlarmCode.CDA_General,
                AlarmType.CDAAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentStatusWarning);

            Register(AlarmCode.CDA_LP1_Low,
                AlarmType.CDAAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentStatusWarning);

            Register(AlarmCode.CDA_LP2_Low,
                AlarmType.CDAAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentStatusWarning);

            // 真空一般异常
            Register(AlarmCode.VAC_General,
                AlarmType.VACAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentStatusWarning);

            // 门未关闭（非超时）
            Register(AlarmCode.Door_General,
                AlarmType.DoorAbnormalAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentStatusWarning);

            Register(AlarmCode.Door_LP1_NotClosed,
                AlarmType.DoorAbnormalAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentStatusWarning);

            Register(AlarmCode.Door_LP2_NotClosed,
                AlarmType.DoorAbnormalAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentStatusWarning);

            // E84信号异常（非超时）
            Register(AlarmCode.E84_SignalError,
                AlarmType.E84Alarm,
                AlarmSource.Software,
                AlarmLevel.EquipmentStatusWarning);

            // 算法处理超时（非致命）
            Register(AlarmCode.Algo_Timeout,
                AlarmType.AlgoAlarm,
                AlarmSource.Algorithm,
                AlarmLevel.EquipmentStatusWarning);

            // IO状态异常（非超时）
            Register(AlarmCode.IO_StateError,
                AlarmType.IOAlarm,
                AlarmSource.Hardware,
                AlarmLevel.EquipmentStatusWarning);

            //********************************* 流程关注级 (ProcessAttentionFlag)*********************************
            //*************************  流程关键步骤标记，无故障含义    *************************

            // Job取消 - 用户主动操作，非故障
            Register(AlarmCode.Job_Cancelled,
                AlarmType.JobAlarm,
                AlarmSource.Software,
                AlarmLevel.ProcessAttentionFlag);

            //********************************* 数据完整性警告级 (DataIntegrityWarning)*********************************
            //*************************  可能导致数据丢失/异常，需核对数据完整性    *************************

            // 数据库写入/查询失败
            Register(AlarmCode.DB_WriteFail,
                AlarmType.ComToDBAlarm,
                AlarmSource.Software,
                AlarmLevel.DataIntegrityWarning);

            Register(AlarmCode.DB_QueryFail,
                AlarmType.ComToDBAlarm,
                AlarmSource.Software,
                AlarmLevel.DataIntegrityWarning);
        }

        #endregion

        #region 注册方法

        /// <summary>
        /// 注册报警配置（消息从枚举 Description 自动获取）
        /// </summary>
        private static void Register(AlarmCode code,AlarmType type,AlarmSource source,AlarmLevel level,bool showUI = false)
        {
            _configs[code] = new AlarmConfigInfo
            {
                Code = code,
                Type = type,
                Source = source,
                Level = level,
                Message = GetDescription(code),
                ShowAlarmUI = showUI
            };
        }

        /// <summary>
        /// 获取枚举的 Description 特性
        /// </summary>
        private static string GetDescription(Enum value)
        {
            var field = value.GetType().GetField(value.ToString());
            var attr = field?.GetCustomAttribute<DescriptionAttribute>();
            return attr?.Description ?? value.ToString();
        }

        #endregion

        #region 核心方法

        /// <summary>
        /// 获取配置
        /// </summary>
        public static AlarmConfigInfo GetConfig(AlarmCode code)
        {
            _configs.TryGetValue(code, out var config);
            return config;
        }

        /// <summary>
        /// 获取所有配置
        /// </summary>
        public static IReadOnlyDictionary<AlarmCode, AlarmConfigInfo> GetAllConfigs() => _configs;

        #endregion
    }
}
