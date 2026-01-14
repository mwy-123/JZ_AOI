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
        public void MessageIn(SecsMessage msg, int id)
        {
            LogService.Instance.EAPInfo($"RECV:{msg.ToSml()}\n");
            LogService.Instance.SECSInfo($"RECV:{msg.ToSml()}\n");

        }

        public void MessageOut(SecsMessage msg, int id)
        {
            LogService.Instance.EAPInfo($"SEND:{msg.ToSml()}\n");
            LogService.Instance.SECSInfo($"SEND:{msg.ToSml()}\n");

        }

        public void Debug(string msg)
        {
            LogService.Instance.EAPDebug($"{msg}");
        }

        public void Info(string msg)
        {
            LogService.Instance.EAPInfo($"{msg}");
        }

        public void Warning(string msg)
        {
            LogService.Instance.EAPWarn($"{msg}");
            LogService.Instance.Warn($"{msg}","EAP");
        }


        public void Error(string msg, SecsMessage? message, Exception? ex)
        {
            LogService.Instance.EAPError($"{msg}");
            if (message != null)
            {
                LogService.Instance.SECSError($"{message.ToSml()}");
            }
            if (ex != null)
            {
                LogService.Instance.Error($"{ex}", "EAP");
            }

        }
    }
}
