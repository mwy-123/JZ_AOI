using log4net;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Logging
{
    /// <summary>
    /// 供前端显示用委托
    /// </summary>
    /// <param name="logInfo"></param>
    public delegate void DelegateGetLog(LogInfo logInfo);


    /// <summary>
    /// Log服务类
    /// </summary>
    public class LogService
    {
        /// <summary>
        /// Log4net Log实例
        /// </summary>
        static ILog log = LogManager.GetLogger("DefaultLog");

        static ILog SECSLog = LogManager.GetLogger("SECS");
        static ILog EAPLog = LogManager.GetLogger("EAP");

        private static LogService? instance = null;

        private static object obj = new object();

       
        public event DelegateGetLog? LogEvent;

        public static LogService Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (obj)
                    {
                        if (instance == null)
                        {
                            instance = new LogService();
                        }
                    }
                }
                return instance;
            }
        }
        /// <summary>
        /// Log4net初始化
        /// </summary>
        public void Init()
        {
            log4net.Config.XmlConfigurator.ConfigureAndWatch(new FileInfo("log4net.config"));
        }

        /// <summary>
        /// 添加Log时候，调用委托方法，将log显示到UI
        /// </summary>
        /// <param name="log"></param>
        private void AddLog(LogInfo log)
        {
            LogEvent?.Invoke(log);
        }

        private LogService() { }

        /// <summary>
        /// 显示普通Log信息
        /// </summary>
        /// <param name="message">信息</param>
        /// <param name="module">模块</param>
        public void Info(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Info(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.Info, Message = tmp});
        }

        /// <summary>
        /// 错误信息
        /// </summary>
        /// <param name="message">信息</param>
        /// <param name="module">模块</param>
        public void Error(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Error(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.Error, Message = tmp });
        }

        /// <summary>
        /// 警告信息
        /// </summary>
        /// <param name="message">信息</param>
        /// <param name="module">模块</param>
        public void Warn(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Warn(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.Warn, Message = tmp });
        }

        /// <summary>
        /// 调试信息
        /// </summary>
        /// <param name="message">信息</param>
        /// <param name="module">模块</param>
        public void Debug(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Debug(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.Debug, Message = tmp });
        }

        /// <summary>
        /// 模拟器Errorlog
        /// </summary>
        /// <param name="message">信息</param>
        /// <param name="module">模块</param>
        public void SimuError(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Debug(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.SimuError, Message = tmp });
        }

        /// <summary>
        /// 模拟器Info log
        /// </summary>
        /// <param name="message">信息</param>
        /// <param name="module">模块</param>
        public void SimuInfo(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Debug(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.SimuInfo, Message = tmp });
        }

        /// <summary>
        /// 显示EAP info信息
        /// </summary>
        /// <param name="message">信息</param>
        public void EAPInfo(string message)
        {
            EAPLog.Info(message);
        }

        /// <summary>
        /// 显示EAP debug信息
        /// </summary>
        /// <param name="message">信息</param>
        public void EAPDebug(string message)
        {
            EAPLog.Debug(message);
        }

        /// <summary>
        /// 显示EAP info信息
        /// </summary>
        /// <param name="message">信息</param>
        public void EAPWarn(string message)
        {
            EAPLog.Warn(message);
        }
        /// <summary>
        /// 显示EAP error信息
        /// </summary>
        /// <param name="message">信息</param>
        public void EAPError(string message)
        {
            EAPLog.Error(message);
        }

        /// <summary>
        /// 显示SECS info信息
        /// </summary>
        /// <param name="message">信息</param>
        public void SECSInfo(string message)
        {
            SECSLog.Info(message);
        }

        /// <summary>
        /// 显示SECS error信息
        /// </summary>
        /// <param name="message">信息</param>
        public void SECSError(string message)
        {
            SECSLog.Error(message);
        }

    }
}
