using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model
{
    // 结果类，包含角度和中点坐标
    public class TransformResult
    {
        public double Angle { get; set; }        // 角度（弧度）
        public double X { get; set; }
        public double Y { get; set; } 
        public double Distance { get; set; }
        public TransformResult()
        {
            Angle = 0;
            X = 0;
            Y = 0;
        }

        public TransformResult(double angle, double x, double y)
        {
            Angle = angle;
            X = x;
            Y = y;

        }

        public override string ToString()
        {
            return $"Angle: {Angle} radians ({Angle * 180.0 / Math.PI} degrees), Stage_X: {X},Stage_Y:{Y}";
        }
    }

    // 定义点类
    public class Point
    {
        public double X { get; set; }
        public double Y { get; set; }

        public Point() : this(0, 0) { }

        public Point(double x, double y)
        {
            X = x;
            Y = y;
        }

        // 重载运算符便于计算
        public static Point operator +(Point a, Point b)
        {
            return new Point(a.X + b.X, a.Y + b.Y);
        }

        public static Point operator -(Point a, Point b)
        {
            return new Point(a.X - b.X, a.Y - b.Y);
        }

        public static Point operator *(Point point, double scale)
        {
            return new Point(point.X * scale, point.Y * scale);
        }

        // 计算两点间距离
        public double Distance(Point other)
        {
            double dx = X - other.X;
            double dy = Y - other.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // 计算向量长度
        public double Length()
        {
            return Math.Sqrt(X * X + Y * Y);
        }

        // 归一化向量
        public Point Normalize()
        {
            double length = Length();
            if (length == 0) return new Point(0, 0);
            return new Point(X / length, Y / length);
        }

        public override string ToString()
        {
            return $"({X}, {Y})";
        }
    }
}
