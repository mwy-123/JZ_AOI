using JZNB.AOI.Logging;
using Secs4Net;
using Secs4Net.Sml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.EAP
{
    public class SecsLogger : ISecsGemLogger
    {
        public string ModuleName { get; set; } = "EAP";
        public void MessageIn(SecsMessage msg, int id)
        {
            LogService.Instance.Debug($"RECV: {msg.ToSml()}\n",ModuleName);
        }

        public void MessageOut(SecsMessage msg, int id)
        {
            LogService.Instance.Debug($"SEND: [0x{id:X8}] {msg.ToSml()}\n", ModuleName);
        }

        public void Debug(string msg)
        {
            LogService.Instance.Debug($"{msg}", ModuleName);
        }

        public void Info(string msg)
        {
            LogService.Instance.Debug($"{msg}", ModuleName);
        }

        public void Warning(string msg)
        {
            LogService.Instance.Warn($"{msg}", ModuleName);
        }


        public void Error(string msg, SecsMessage? message, Exception? ex)
        {
            LogService.Instance.Error($"{msg}",ModuleName);
            if (message != null)
            {
                LogService.Instance.Error($"{message.ToSml()}",ModuleName);
            }
            if (ex != null)
            {
                LogService.Instance.Error($"{ex}",ModuleName);
            }

        }
    }
}
