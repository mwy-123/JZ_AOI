using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows;

namespace JZNB.AOI.Algo.Structs
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct JZRect
    {
        public int x { get; set; }
        public int y { get; set; }

        public int width { get; set; }

        public int height { get; set; }

        public Rect ToRect()
        {
            return new Rect(x, y, width, height);
        }

    }
}
