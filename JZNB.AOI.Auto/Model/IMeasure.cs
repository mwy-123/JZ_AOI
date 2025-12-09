using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Auto.Model
{
    public interface IMeasure
    {
        bool GetPattern();


        bool RunMeasure();
    }
}
