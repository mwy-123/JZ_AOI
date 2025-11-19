using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace JZNB.AOI.Common
{
    public class Utils
    {
        /// <summary>
        /// UI线程执行委托
        /// </summary>
        /// <param name="action"></param>
        public static void InvokeOnUIThread(Action action)
        {
            Dispatcher dispatcher = (Application.Current != null && Application.Current.Dispatcher != null) ? Application.Current.Dispatcher : Dispatcher.CurrentDispatcher;
            if (dispatcher.CheckAccess())
            {
                action();
                return;
            }
            dispatcher.BeginInvoke(action, new object[0]);
        }

        /// <summary>
        /// 获取资源
        /// </summary>
        /// <typeparam name="T">泛型</typeparam>
        /// <param name="key">资源Key</param>
        /// <param name="defaultValue">找不到资源后返回的默认值</param>
        /// <returns></returns>
        public static T TryFindResource<T>(string key, T defaultValue)
        {
            var result = Application.Current?.TryFindResource(key);
            if (result is T)
                return (T)result;

            LogService.Instance.Error($"Failed to find a resource named '{key}' of type {typeof(T)}. Using default value '{defaultValue}'");

            return defaultValue;
        }
    }
}
