using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.EFEMSimulator.Model
{
    public class CommandInfo
    {
        public DateTime DateTime { get; set; } 
        public eDirection Direction { get; set; }
        public string? Command { get; set; }

    }

    public enum eDirection
    {
        SEND,
        RECV
    }
}
