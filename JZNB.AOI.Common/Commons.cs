using CommunityToolkit.Mvvm.Messaging;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// 通用类
    /// </summary>
    public class Commons
    {
        /// <summary>
        /// 控制按钮的使能状态
        /// </summary>
        private static bool _IsBusy;
        public static bool IsBusy
        {
            get { return _IsBusy; }
            set
            {
                _IsBusy = value;
                //给所有的ViewModel发命令，触发命令状态改变
                WeakReferenceMessenger.Default.Send<string, string>("", Commons.TOKEN_UPDATE_COMMAND);
            }
        }


        /// <summary>
        /// EAP远程控制模式
        /// </summary>
        private static bool _EAPRemote;

        public static bool EAPRemote
        {
            get { return _EAPRemote; }
            set 
            {
                _EAPRemote = value;
                //给所有的ViewModel发命令，触发命令状态改变
                WeakReferenceMessenger.Default.Send<string, string>("", Commons.TOKEN_UPDATE_COMMAND);
            }
        }


        /// <summary>
        /// 更新EFEM Token
        /// </summary>
        public static string TOKEN_UPDATE_EFEM = "UPDATE_EFEM";

        /// <summary>
        /// 更新FOUP Token
        /// </summary>
        public static string TOKEN_UPDATE_FOUP = "UPDATE_FOUP";

        /// <summary>
        /// 更新SLOT Token
        /// </summary>
        public static string TOKEN_UPDATE_SLOT = "UPDATE_SLOT";

        /// <summary>
        /// 更新当前循环次数
        /// </summary>
        public static string TOKEN_UPDATE_CYCLE = "UPDATE_CYCLE";

        /// <summary>
        /// 关闭料盒后更新LoadPort UI
        /// </summary>
        public static string TOKEN_UPDATE_LOADPORT_AFTER_CLOSED = "UPDATE_LOADPORT_AFTER_CLOSED";

        /// <summary>
        /// 更新命令状态
        /// </summary>
        public static string TOKEN_UPDATE_COMMAND = "UPDATE_COMMAND";


        /// <summary>
        /// 更新Slot和Recipe选择状态
        /// </summary>
        public static string TOKEN_CLEAR_SELECT = "UPDATE_CLEAR_SELECT";

        /// <summary>
        /// 增加JOB信息到Job监控UI
        /// </summary>
        public static string TOKEN_ADD_MONITOR_JOB = "ADD_MONITOR_JOB";

        /// <summary>
        /// 更新ControlJOB监控状态
        /// </summary>
        public static string TOKEN_UPDATE_MONITOR_CONTROL_JOB = "UPDATE_MONITOR_CONTROL_JOB";

        /// <summary>
        /// 更新ProcessJOB监控状态
        /// </summary>
        public static string TOKEN_UPDATE_MONITOR_PROCESS_JOB = "UPDATE_MONITOR_PROCESS_JOB";

        /// <summary>
        /// 更新HOST状态
        /// </summary>
        public static string TOKEN_UPDATE_HOST = "UPDATE_HOST";

        /// <summary>
        /// Carrier操作
        /// </summary>
        public static string TOKEN_CARRIER_ACTION = "CARRIER_ACTION";

        /// <summary>
        /// 更新料盒号
        /// </summary>
        public static string TOKEN_UPDATE_CARRIER_ID = "UPDATE_CARRIER_ID";

        /// <summary>
        /// 更新待运行配方
        /// </summary>
        public static string TOKEN_UPDATE_PP_SELECT = "UPDATE_PP_SELECT";


        /// <summary>
        /// 运行JOB
        /// </summary>
        public static string TOKEN_RUN_JOB_S2F41 = "RUN_JOB_S2F41";

        /// <summary>
        /// 添加Job
        /// </summary>

        public static string TOKEN_ADD_JOB_S14F9 = "ADD_JOB_S14F9";

        /// <summary>
        /// 更新塔灯
        /// </summary>
        public static string TOKEN_UPDATE_TOWER_LED = "UPDATE_TOWER_LED";

        /// <summary>
        /// 更新蜂鸣器
        /// </summary>
        public static string TOKEN_UPDATE_BUZZER = "UPDATE_BUZZER";



        //结果文件目录
        public static string ResultPath = Directory.GetCurrentDirectory() + @"\Result";

        //结果文件目录

        //配方目录
        public static string RecipeDir = Directory.GetCurrentDirectory() + @"\Recipes";


        //获取图像目录
        public static string AcquireImagesDir = Directory.GetCurrentDirectory() + @"\AcquireImages";

        //BASE数据库链接字符串
        public static string? BaseDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("BaseDBConnStr");

        //JOB数据库链接字符串
        public static string? JobDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("JobDBConnStr");

        //LOG数据库链接字符串
        public static string? LogDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("LogDBConnStr");

    }
}
