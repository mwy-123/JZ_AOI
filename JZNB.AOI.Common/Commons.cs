using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class Commons
    {


        public static string ResultPath = Directory.GetCurrentDirectory() + @"\Result";

        public static string RecipeDir = Directory.GetCurrentDirectory() + @"\Recipes";

        public static string AcquireImages = Directory.GetCurrentDirectory() + @"\AcquireImages";
        public static string? BaseDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("BaseDBConnStr");
        public static string? JobDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("JobDBConnStr");
        public static string? LogDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("LogDBConnStr");


    }
}
