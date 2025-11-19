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

        //结果文件目录
        public static string ResultPath = Directory.GetCurrentDirectory() + @"\Result";

        //结果文件目录


        //配方目录
        //配方目录
        public static string RecipeDir = Directory.GetCurrentDirectory() + @"\Recipes";


        //获取图像目录
        public static string AcquireImages = Directory.GetCurrentDirectory() + @"\AcquireImages";

        //BASE数据库链接字符串
        public static string? BaseDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("BaseDBConnStr");

        //JOB数据库链接字符串
        public static string? JobDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("JobDBConnStr");

        //LOG数据库链接字符串
        public static string? LogDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("LogDBConnStr");
        public static string? AlarmDBConnStr { get; set; } = AppSettingHelper.GetAppSettingByKey("AlarmDBConnStr");

    }
}
