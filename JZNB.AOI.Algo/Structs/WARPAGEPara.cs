
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{

    [StructLayout(LayoutKind.Sequential), Serializable]
    public struct WARPAGEPara
    {
        int print_flag ;                 //是否打印参数                
        int side_num ;                //单边为1，双边为2
    }
}