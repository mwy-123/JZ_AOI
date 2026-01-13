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
            EAPEntry.Instance.SECSLog.Debug($"RECV:{msg.ToSml()}\n");
            EAPEntry.Instance.EAPLog.Debug($"RECV:{msg.ToSml()}\n");

        }

        public void MessageOut(SecsMessage msg, int id)
        {
            EAPEntry.Instance.SECSLog.Debug($"SEND:{msg.ToSml()}\n");
            //LogService.Instance.Debug($"SEND: [0x{id:X8}] {msg.ToSml()}\n", ModuleName);
            EAPEntry.Instance.EAPLog.Debug($"SEND:{msg.ToSml()}\n");

        }

        public void Debug(string msg)
        {
            EAPEntry.Instance.EAPLog.Debug($"{msg}");
        }

        public void Info(string msg)
        {
            EAPEntry.Instance.EAPLog.Info($"{msg}");
        }

        public void Warning(string msg)
        {
            EAPEntry.Instance.EAPLog.Warn($"{msg}");
            LogService.Instance.Warn($"{msg}","EAP");
        }


        public void Error(string msg, SecsMessage? message, Exception? ex)
        {
            EAPEntry.Instance.EAPLog.Error($"{msg}");
            if (message != null)
            {
                EAPEntry.Instance.SECSLog.Error($"{message.ToSml()}");
            }
            if (ex != null)
            {
                LogService.Instance.Error($"{ex}", "EAP");
            }

        }
    }
}
