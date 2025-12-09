
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{

    [StructLayout(LayoutKind.Sequential), Serializable]
    public struct globlePara
    {
        public int switch_method ;
        public int print_flag ;					//是否打印参数
    }
}