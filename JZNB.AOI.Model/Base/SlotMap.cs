using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Base
{
    public class SlotMap
    {
        public int SlotNumber { get; set; }
        public bool Presence { get; set; }

        public string Lot { get; set; } = "";

        public string WaferID { get; set; } = "";
    }
}
