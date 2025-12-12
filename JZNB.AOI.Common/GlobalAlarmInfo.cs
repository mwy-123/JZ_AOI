using JZNB.AOI.Common;
using System.Collections.Concurrent;


namespace JZNB.AOI.Globals
{

    /// <summary>
    /// 报警详细信息
    /// </summary>
    public class AlarmInfo
    {
        /// <summary>
        /// 报警类型
        /// </summary>
        public AlarmType Type { get; set; }

        /// <summary>
        /// 报警来源
        /// </summary>
        public AlarmSource Source { get; set; }

        /// <summary>
        /// 报警消息（简短描述）
        /// </summary>
        public string Message { get; set; }

        public AlarmInfo(AlarmType type, AlarmSource source, string message)
        {
            Type = type;
            Source = source;
            Message = message;
        }

        public override string ToString()
        {
            return $"[{(int)Type}] {Message}";
        }
    }


    /// <summary>
    /// 全局报警信息管理类
    /// </summary>
    public static class GlobalAlarmInfo
    {
        #region 私有字段

        /// <summary>
        /// 报警信息字典（AlarmType -> AlarmInfo）
        /// </summary>
        private static readonly ConcurrentDictionary<AlarmType, AlarmInfo> _alarmInfoDict;

        #endregion

        #region 静态构造函数

        static GlobalAlarmInfo()
        {
            _alarmInfoDict = new ConcurrentDictionary<AlarmType, AlarmInfo>();
            InitializeAlarmInfo();
        }

        #endregion

        #region 初始化配置

        /// <summary>
        /// 初始化所有报警信息
        /// </summary>
        private static void InitializeAlarmInfo()
        {
            // ==================== 硬件报警 (Hardware) ====================
            RegisterAlarm(AlarmType.CDAAlarm, AlarmSource.Hardware, "气压异常报警");
            RegisterAlarm(AlarmType.VACAlarm, AlarmSource.Hardware, "真空异常报警");
            RegisterAlarm(AlarmType.DoorAbnormalAlarm, AlarmSource.Hardware, "门状态异常报警");
            RegisterAlarm(AlarmType.LockUnlockAlarm, AlarmSource.Hardware, "锁定/解锁异常报警");
            RegisterAlarm(AlarmType.DockUndockAlarm, AlarmSource.Hardware, "对接/脱开异常报警");
            RegisterAlarm(AlarmType.OpenCloseDoorAlarm, AlarmSource.Hardware, "开关门异常报警");
            RegisterAlarm(AlarmType.LiftAlarm, AlarmSource.Hardware, "升降机构异常报警");
            RegisterAlarm(AlarmType.EmergencyAlarm, AlarmSource.Hardware, "紧急停止报警");
            RegisterAlarm(AlarmType.MotionAlarm, AlarmSource.Hardware, "运动轴异常报警");
            RegisterAlarm(AlarmType.FFUAlarm, AlarmSource.Hardware, "FFU异常报警");
            RegisterAlarm(AlarmType.TemperatureAlarm, AlarmSource.Hardware, "温度异常报警");
            RegisterAlarm(AlarmType.TurrelAlarm, AlarmSource.Hardware, "转塔机构异常报警");
            RegisterAlarm(AlarmType.CameraAlarm, AlarmSource.Hardware, "相机异常报警");
            RegisterAlarm(AlarmType.LaserAlarm, AlarmSource.Hardware, "激光器异常报警");
            RegisterAlarm(AlarmType.IOAlarm, AlarmSource.Hardware, "IO模块异常报警");
            RegisterAlarm(AlarmType.SensorAlarm, AlarmSource.Hardware, "传感器异常报警");

            // ==================== 软件报警 (Software) ====================
            RegisterAlarm(AlarmType.ReadCarrierIDAlarm, AlarmSource.Software, "载具ID读取报警");
            RegisterAlarm(AlarmType.ReadMappingAlarm, AlarmSource.Software, "Mapping信息读取报警");
            RegisterAlarm(AlarmType.WaferPresenceAlarm, AlarmSource.Software, "晶圆存在性异常报警");
            RegisterAlarm(AlarmType.SlotMapVerifyAlarm, AlarmSource.Software, "槽位映射验证报警");
            RegisterAlarm(AlarmType.PickAndPlaceAlarm, AlarmSource.Software, "晶圆取放异常报警");
            RegisterAlarm(AlarmType.E84Alarm, AlarmSource.Software, "E84通信异常报警");
            RegisterAlarm(AlarmType.ComToDBAlarm, AlarmSource.Software, "数据库通信异常报警");
            RegisterAlarm(AlarmType.WaferIDAlarm, AlarmSource.Software, "晶圆ID异常报警");
            RegisterAlarm(AlarmType.JobAlarm, AlarmSource.Software, "Job执行异常报警");
            RegisterAlarm(AlarmType.OtherAlarm, AlarmSource.Software, "其他异常报警");

            // ==================== 算法报警 (Algorithm) ====================
            RegisterAlarm(AlarmType.AlgoAlarm, AlarmSource.Algorithm, "算法执行异常报警");
            RegisterAlarm(AlarmType.ImageAlarm, AlarmSource.Algorithm, "图像异常报警");

            // ==================== 特殊类型 ====================
            RegisterAlarm(AlarmType.All, AlarmSource.All, "全部报警类型");
        }

        /// <summary>
        /// 注册报警信息
        /// </summary>
        private static void RegisterAlarm(AlarmType type, AlarmSource source, string message)
        {
            _alarmInfoDict.TryAdd(type, new AlarmInfo(type, source, message));
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 根据报警类型获取报警来源
        /// </summary>
        public static AlarmSource GetAlarmSource(AlarmType alarmType)
        {
            if (_alarmInfoDict.TryGetValue(alarmType, out var alarmInfo))
            {
                return alarmInfo.Source;
            }
            return AlarmSource.Software;
        }

        /// <summary>
        /// 根据报警类型获取报警消息
        /// </summary>
        public static string GetAlarmMessage(AlarmType alarmType)
        {
            if (_alarmInfoDict.TryGetValue(alarmType, out var alarmInfo))
            {
                return alarmInfo.Message;
            }
            return "未知报警类型";
        }

        /// <summary>
        /// 根据报警类型获取报警来源和消息
        /// </summary>
        public static (AlarmSource Source, string Message) GetAlarmSourceAndMessage(AlarmType alarmType)
        {
            if (_alarmInfoDict.TryGetValue(alarmType, out var alarmInfo))
            {
                return (alarmInfo.Source, alarmInfo.Message);
            }
            return (AlarmSource.Software, "未知报警类型");
        }

        /// <summary>
        /// 根据报警类型获取完整报警信息
        /// </summary>
        public static AlarmInfo GetAlarmInfo(AlarmType alarmType)
        {
            if (_alarmInfoDict.TryGetValue(alarmType, out var alarmInfo))
            {
                return alarmInfo;
            }
            return new AlarmInfo(alarmType, AlarmSource.Software, "未知报警类型");
        }

        /// <summary>
        /// 根据报警来源获取所有相关报警类型
        /// </summary>
        public static List<AlarmType> GetAlarmTypesBySource(AlarmSource source)
        {
            if (source == AlarmSource.All)
            {
                return _alarmInfoDict.Keys.Where(k => k != AlarmType.All).ToList();
            }

            return _alarmInfoDict
                .Where(kvp => kvp.Value.Source == source && kvp.Key != AlarmType.All)
                .Select(kvp => kvp.Key)
                .ToList();
        }

        /// <summary>
        /// 获取所有报警信息
        /// </summary>
        public static IReadOnlyDictionary<AlarmType, AlarmInfo> GetAllAlarmInfo()
        {
            return _alarmInfoDict;
        }

        /// <summary>
        /// 检查报警类型是否已注册
        /// </summary>
        public static bool IsAlarmRegistered(AlarmType alarmType)
        {
            return _alarmInfoDict.ContainsKey(alarmType);
        }

        /// <summary>
        /// 根据报警代码获取报警类型
        /// </summary>
        public static AlarmType? GetAlarmTypeByCode(int code)
        {
            if (Enum.IsDefined(typeof(AlarmType), code))
            {
                return (AlarmType)code;
            }
            return null;
        }

        /// <summary>
        /// 动态添加或更新报警信息
        /// </summary>
        public static void RegisterOrUpdateAlarm(AlarmType type, AlarmSource source, string message)
        {
            var alarmInfo = new AlarmInfo(type, source, message);
            _alarmInfoDict.AddOrUpdate(type, alarmInfo, (key, old) => alarmInfo);
        }

        #endregion
    }
}
