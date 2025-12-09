using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{
    [StructLayout(LayoutKind.Sequential)]
    public struct SizeI
    {
        public int Width;

        public int Height;

        public SizeI(int width = 0, int height = 0)
        {
            Width = width;
            Height = height;
        }

        public SizeI(SizeI sz)
        {
            Width = sz.Width;
            Height = sz.Height;
        }

    }
}
