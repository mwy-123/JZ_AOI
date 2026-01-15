using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    /// <summary>
    /// App.config帮助类
    /// </summary>
    public class AppSettingHelper
    {
        /// <summary>
        /// 取App.config内的配置
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        public static string? GetAppSettingByKey(string key)
        {
            if (ConfigurationManager.AppSettings.AllKeys.Contains(key))
                return ConfigurationManager.AppSettings[key];
            return null;
        }

    }
}
