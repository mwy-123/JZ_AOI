using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class Commons
    {
        public static string? BaseDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("BaseDBConnStr");
        public static string? JobDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("JobDBConnStr");
        public static string? LogDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("LogDBConnStr");


    }
}
