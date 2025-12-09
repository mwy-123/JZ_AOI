using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{
    [StructLayout(LayoutKind.Sequential)]
    [ComVisible(true)]
    public struct MeasureValue
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string MeasureType;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string MeasureName;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
        public Point2I[] Pos;

        public double Val;
    }
}
