using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class WaferOccupyMessage
    {
        public eDevice OccupyDevice { get; set; }
        public eDevice UnoccupyDevice { get; set; }
        public string SlotNum { get; set; } = "";

        public override string ToString()
        {
            return $"Occupy:{OccupyDevice} Unoccupy:{UnoccupyDevice} Slot:{SlotNum}"; 
        }
    }
}
