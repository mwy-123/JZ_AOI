using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{

    [StructLayout(LayoutKind.Sequential), Serializable]
    public struct EveryDieNoMat
    {
       public int print_flag;                 //是否打印参数
       public int index;
       public int IndexRow;
       public int IndexCol;
       public int IndexSiteRow;
       public int IndexSiteCol;
       public double IndexStageX;
       public double IndexStageY;
    }
}
