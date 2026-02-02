using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Recipe
{
    public class DieShiftArgs
    {
        public string FuncName { get; set;}
        public MarkPosition UnitReferenceMark1 { get; set; }
        public MarkPosition UnitReferenceMark2 { get; set; }
        public MarkPosition DieMark1 { get; set; }
        public MarkPosition DieMark2 { get; set; }
        public double XBase { get; set;}
        public double YBase { get; set; }
        public double RBase { get; set; }
        public double DistanceBase { get; set; }
    }
}
