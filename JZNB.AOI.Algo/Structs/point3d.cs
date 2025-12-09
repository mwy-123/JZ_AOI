using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{

    [StructLayout(LayoutKind.Sequential), Serializable]
    public struct point3d
    {
        public double x;
        public double y;
        public double z;
    }
}