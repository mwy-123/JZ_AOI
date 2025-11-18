using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Logging
{
    public class LogInfo
    {
        public DateTime DateTime { get; set; }

        public eLogType LogType { get; set; }
        public string Message { get; set; } = "";
    }


    public enum eLogType
    {
        Info,
        Warn,
        Error,
        Debug,
        All
    }

}
