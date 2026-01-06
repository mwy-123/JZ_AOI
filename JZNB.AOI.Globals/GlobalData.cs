using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Globals.Map;
using JZNB.AOI.Globals.Tower;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Model.DbModel.Job.EAP;
using JZNB.AOI.Model.DbModel.Tower;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Controls.Primitives;

namespace JZNB.AOI.Globals
{
    public static class GlobalData
    { 

        public static CommonConfigInfo CommonConfig { get; set; } = new CommonConfigInfo();
        /// <summary>
        /// 异常停止标志
        /// </summary>
        public static bool EmergencyStop { get; set; }

        /// <summary>
        /// 停止当前Job
        /// </summary>
        public static bool AbortCurrentJob = false;

        /// <summary>
        /// 停止所有Job
        /// </summary>
        public static bool AbortAllJob = false;

        /// <summary>
        /// 控制Job运行
        /// </summary>
        public static ManualResetEvent JobEvent = new ManualResetEvent(false);

        /// <summary>
        /// 停止更新时间显示
        /// </summary>
        public static bool StopTimer { get; set; } = false;

        /// <summary>
        /// 停止Job运行
        /// </summary>
        public static bool StopJob { get; set; } = false;

        /// <summary>
        /// 登录用户信息
        /// </summary>
        public static UserInfo? CurrentUser { get; set; }

        /// <summary>
        /// 日志文件的根目录路径
        /// <para>默认值："D:\\Logs"</para>
        /// </summary>
        public static string RootPath { get; set; } = "D:\\Logs";


        /// <summary>
        /// Control Job列表
        /// </summary>
        public static BlockingCollection<ControlJob> CJList = new BlockingCollection<ControlJob>();

        /// <summary>
        /// EFEM配置信息
        /// </summary>
        public static EFEMConfigInfo EFEM { get; set; } = new EFEMConfigInfo();

        /// <summary>
        /// 存储所有的VID
        /// </summary>
        public static List<VariableInfo> EAPVariables { get; set; } = new List<VariableInfo>();

        /// <summary>
        /// 存储所有的EVENT
        /// </summary>
        public static List<EventInfo> EAPEvents { get; set; } = new List<EventInfo>();



        /// <summary>
        /// 存储所有的Report
        /// </summary>
        public static List<ReportInfo> EAPReports { get; set; } = new List<ReportInfo>();


        /// <summary>
        /// 存储所有的EventReport映射
        /// </summary>
        public static List<EventReportInfo> EAPEventReport { get; set; } = new List<EventReportInfo>();

        /// <summary>
        /// EAP待运行料盒序号
        /// </summary>
        public static int EAPLoadPortNum = 1;


        /// <summary>
        /// EAP待运行料盒序号
        /// </summary>
        public static string EAPRecipe = "";


        /// <summary>
        /// EAP待运行批号
        /// </summary>
        public static string EAPLot = "";

        /// <summary>
        /// 存储第二次S3F17传过来的SlotMap
        /// </summary>
        public static List<SlotMap> EAPSlotMaps { get; set; }= new List<SlotMap>();

        /// <summary>
        /// HIGH LOW HOME速度信息
        /// </summary>
        public static List<MotionParam> MotionParams { get; set; }=new List<MotionParam>();

        /// <summary>
        /// 轴信息
        /// </summary>
        public static List<AxisInfo> AxisInfos { get; set; }=new List<AxisInfo>();

        /// <summary>
        /// 塔灯蜂鸣器配置信息
        /// </summary>
        public static List<TowerConfigInfo> TowerConfigs { get; set; } = new List<TowerConfigInfo>();


        /// <summary>
        /// 塔灯和蜂鸣器状态
        /// </summary>
        public static TowerState TowerState { get; set; } = new TowerState();




        /// <summary>
        /// 旋转中心标定结果
        /// </summary>
        public static RotationCenterCaliResult RotationCenterCaliResult = new();

        /// <summary>
        /// 相机相对间距坐标数据
        /// </summary>
        public static SystemCaliData SystemCaliData = new();

        public static BaseMapFileHelper? MapFileHelper { get; set; }
    }
}
