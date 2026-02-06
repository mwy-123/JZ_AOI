using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace JZNB.AOI.Common
{
    public static class Utils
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

        public static T DeepCopy<T>(T obj)
        {
            var jsonString = JsonSerializer.Serialize(obj);
            return JsonSerializer.Deserialize<T>(jsonString);
        }



        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetSystemTime(ref SYSTEMTIME st);

        [StructLayout(LayoutKind.Sequential)]
        public struct SYSTEMTIME
        {
            public short wYear;
            public short wMonth;
            public short wDayOfWeek;
            public short wDay;
            public short wHour;
            public short wMinute;
            public short wSecond;
            public short wMilliseconds;
        }
        /// <summary>
        /// 设置本机时间
        /// </summary>
        /// <param name="timestr"></param>
        /// <returns></returns>
        public static bool SetLocalTimeByStr(string timestr)
        {
            bool flag = false;
            try
            {
                SYSTEMTIME sysTime = new SYSTEMTIME();
                sysTime.wYear = short.Parse(timestr.Substring(0, 4));       
                sysTime.wMonth = short.Parse(timestr.Substring(4, 2));
                sysTime.wDay = short.Parse(timestr.Substring(6, 2));
                sysTime.wHour = short.Parse(timestr.Substring(8, 2));
                sysTime.wMinute = short.Parse(timestr.Substring(10, 2));
                sysTime.wSecond = short.Parse(timestr.Substring(12, 2));

                flag = SetSystemTime(ref sysTime);
            }
            catch (Exception)
            {
                return false;
            }
            return flag;
        }

        public static bool ChangeLanguage(bool English)
        {
            try
            {
                var resources = Application.Current.Resources.MergedDictionaries;
                if (English)
                {
                    var resource = resources.FirstOrDefault(m => m.Source.ToString().Contains("Chinese"));
                    if (resource == null)
                    {
                        var str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
                        LogService.Instance.Error($"{str} Chinese");
                        return false;
                    }
                    resource!.Source = new Uri(resource.Source.ToString().Replace("Chinese", "English"));
                }
                else
                {
                    var resource = resources.FirstOrDefault(m => m.Source.ToString().Contains("English"));
                    if (resource == null)
                    {
                        var str = Utils.TryFindResource("CannotFindStr", "Cannot Find");
                        LogService.Instance.Error($"{str} English");
                        return false;
                    }
                    resource!.Source = new Uri(resource.Source.ToString().Replace("English", "Chinese"));

                }
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}");
                return false;
            }
           
        }

        public static Window FindParentWindow(this DependencyObject child)
        {
            DependencyObject parent = VisualTreeHelper.GetParent(child);

            while (parent != null && !(parent is Window))
            {
                parent = VisualTreeHelper.GetParent(parent);
            }

            return parent as Window;
        }
    }
}
