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
    public delegate void DelegateGetLog(LogInfo logInfo);
    public class LogService
    {
        static ILog log = LogManager.GetLogger("DefaultLog");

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

        public void Init()
        {
            log4net.Config.XmlConfigurator.ConfigureAndWatch(new FileInfo("log4net.config"));
        }

        private void AddLog(LogInfo log)
        {
            LogEvent?.Invoke(log);
        }

        private LogService() { }

        public void Info(string message, string module="")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Info(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.Info, Message = tmp});
        }

        public void Error(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Error(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.Error, Message = tmp });
        }

        public void Warn(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Warn(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.Warn, Message = tmp });
        }

        public void Debug(string message, string module = "")
        {
            var tmp = string.IsNullOrEmpty(module) ? message : $"[{module}]:{message}";
            log.Debug(tmp);
            AddLog(new LogInfo() { DateTime = DateTime.Now, LogType = eLogType.Debug, Message = tmp });
        }
    }
}
