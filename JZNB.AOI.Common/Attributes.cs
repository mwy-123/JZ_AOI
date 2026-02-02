using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class MarkAttribute : Attribute
    { 
        public bool IsMark = true;
        public MarkAttribute(bool isMark = true)
        {
            IsMark = isMark;
        }
    }

    public class ParseAttribute : Attribute
    {
        public bool IsParse = true;
        public ParseAttribute(bool isParse = true)
        {
            IsParse = isParse;
        }
    }
}
