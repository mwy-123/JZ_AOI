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

        /// <summary>
        /// 图像显示自适应窗口
        /// </summary>
        public static string TOKEN_IMAGE_FIT_WINDOW = "IMAGE_FIT_WINDOW";

        /// <summary>
        /// 图像显示1：1
        /// </summary>
        public static string TOKEN_IMAGE_ZOOM_1TO1 = "IMAGE_ZOOM_1TO1";

        /// <summary>
        /// 图像显示自适应窗口
        /// </summary>
        public static string TOKEN_IMAGE_CROSSHAIR = "IMAGE_CROSSHAIR";

        /// <summary>
        /// 图像显示1：1
        /// </summary>
        public static string TOKEN_IMAGE_GRID = "IMAGE_GRID";

        
        /// <summary>
        /// 显示标定匹配的特征点
        /// </summary>
        public static string TOKEN_CALI_ROI = "CALI_ROI";

        //**********************************新增的ROI相关Token **********************************//
        /// <summary>
        /// 请求绘制 ROI
        /// </summary>
        public const string TOKEN_DRAW_ROI_REQUEST = "TOKEN_DRAW_ROI_REQUEST";

        /// <summary>
        /// ROI 绘制完成
        /// </summary>
        public const string TOKEN_DRAW_ROI_COMPLETED = "TOKEN_DRAW_ROI_COMPLETED";

        /// <summary>
        /// 刷新 ROI 显示
        /// </summary>
        public const string TOKEN_REFRESH_ROI_DISPLAY = "TOKEN_REFRESH_ROI_DISPLAY";

        /// <summary>
        /// 取消 ROI 绘制
        /// </summary>
        public const string TOKEN_CANCEL_ROI_DRAWING = "TOKEN_CANCEL_ROI_DRAWING";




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
