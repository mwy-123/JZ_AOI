using JZNB.AOI.Model.DbModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Globals
{
    public static class GlobalData
    {
        public static bool StopTimer { get; set; } = false;
        public static bool StopJob { get; set; } = false;

        public static UserInfo? CurrentUser { get; set; }

        /// <summary>
        /// 日志文件的根目录路径
        /// <para>默认值："D:\\Logs"</para>
        /// </summary>
        public static string RootPath { get; set; } = "D:\\Logs";
    }
}
