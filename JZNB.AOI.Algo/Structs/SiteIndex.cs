using System;
using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{
    [StructLayout(LayoutKind.Sequential), Serializable]
    public struct SiteIndex
    {
        public int DieIdxX;
        public int DieIdxY;
        public int SiteIdx;

        public SiteIndex(int _x = 0, int _y = 0, int _s = 0)
        {
            DieIdxX = _x;
            DieIdxY = _y;
            SiteIdx = _s;
        }

        public SiteIndex ShiftX(int v)
        {
            return new SiteIndex(DieIdxX + v, DieIdxY, SiteIdx);
        }
        public SiteIndex ShiftY(int v)
        {
            return new SiteIndex(DieIdxX, DieIdxY + v, SiteIdx);
        }
        public SiteIndex ShiftS(int v)
        {
            return new SiteIndex(DieIdxX, DieIdxY, SiteIdx + v);
        }

    }
}
