using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{
    [StructLayout(LayoutKind.Sequential)]
    [ComVisible(true)]
    public struct MeasureParam
    {
        public int MinDist;// = 10;					//球之间最小距离
        public int HigherThresh;// = 100;
        public int LowerThresh;// = 20;
        public int MinRadius;// = 10;					//球最小半径
        public int MaxRadius;// = 20;					//球最大半径
        public double GapProp;// = 0.1;				//容差比例
    }
}
