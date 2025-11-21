using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.DbModel.Job;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals
{
    public static class GlobalData
    {
        /// <summary>
        /// 停止Sequence标志
        /// </summary>
        public static bool StopSequence { get; set; }

        /// <summary>
        /// 停止当前Sequence
        /// </summary>
        public static bool AbortCurrentSequence = false;

        /// <summary>
        /// 控制Job运行
        /// </summary>
        public static ManualResetEvent JobEvent = new ManualResetEvent(false);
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
        public static EFEMConfig EFEM { get; set; } = new EFEMConfig();
    }
}
