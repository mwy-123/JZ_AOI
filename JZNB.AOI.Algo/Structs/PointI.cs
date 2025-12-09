using System.Runtime.InteropServices;

namespace JZNB.AOI.Algo.Structs
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Point2I
    {
        public int X;

        public int Y;

        public Point2I(int _x = 0, int _y = 0)
        {
            X = _x;
            Y = _y;
        }

        public Point2I(Point2I point)
        {
            X = point.X;
            Y = point.Y;
        }

        public static Point2I operator -(Point2I a, Point2I b)
        {
            return new Point2I(a.X - b.X, a.Y - b.Y);
        }

        public static Point2I operator +(Point2I a, Point2I b)
        {
            return new Point2I(a.X + b.X, a.Y + b.Y);
        }

        public static Point2I operator *(Point2I a, int factor)
        {
            return new Point2I(a.X * factor, a.Y * factor);
        }
        public static Point2I operator /(Point2I p1, int factor)
        {
            if (factor > 0)
                return new Point2I(p1.X / factor, p1.Y / factor);
            return p1;
        }
    }
}
