
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// EAP状态枚举
    /// </summary>
    public enum eEAPState
    {
        OFFLINE,
        REMOTE
    }

    /// <summary>
    /// Wafer显示状态枚举
    /// </summary>
    public enum eWaferVisualState
    {
        NoWafer,
        InCarrier,
        InProcess,
        Processed,
    }

    /// <summary>
    /// LoadPort枚举
    /// </summary>
    public enum eLoadPort
    {
        LP1,
        LP2
    }

    /// <summary>
    /// Wafer尺寸枚举
    /// </summary>
    public enum WaferSize
    {
        [Display(Name = "4 inch")]
        _4Inch,
        [Display(Name = "6 inch")]
        _6Inch,
        [Display(Name = "8 inch")]
        _8Inch,
        [Display(Name = "12 inch")]
        _12Inch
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
        QUEUED,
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
        QUEUED,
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


}
