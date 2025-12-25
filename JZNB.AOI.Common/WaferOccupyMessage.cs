using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Common
{
    public class WaferOccupyMessage
    {
        public eEFEMDevice OccupyDevice { get; set; }
        public eEFEMDevice UnoccupyDevice { get; set; }
        public string SlotNum { get; set; } = "";

        public override string ToString()
        {
            return $"Occupy:{OccupyDevice} Unoccupy:{UnoccupyDevice} Slot:{SlotNum}"; 
        }
    }
}
