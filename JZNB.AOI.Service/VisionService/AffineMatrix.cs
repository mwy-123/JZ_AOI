using System;
using System.Collections.Generic;
using System.Linq;

namespace JZNB.AOI.Service.VisionService
{
    /// <summary>
    /// 4x4仿射变换矩阵（支持平移和均匀缩放）
    /// </summary>
    public class ScaleTranslationAffineMatrix
    {
        /// <summary>
        /// 4x4矩阵（行优先）
        /// </summary>
        public double[,] Matrix { get; private set; }

        /// <summary>
        /// 缩放因子
        /// </summary>
        public double Scale { get; private set; }

        /// <summary>
        /// 平移向量
        /// </summary>
        public Point3D Translation { get; private set; }

        /// <summary>
        /// 从两组点计算缩放和平移仿射矩阵
        /// </summary>
        public ScaleTranslationAffineMatrix(List<Point3D> sourcePoints, List<Point3D> targetPoints)
        {
            if (sourcePoints == null || targetPoints == null)
                throw new ArgumentNullException("点集不能为null");

            if (sourcePoints.Count != targetPoints.Count)
                throw new ArgumentException("源点和目标点数量必须相同");

            if (sourcePoints.Count < 3)
                throw new ArgumentException("至少需要3个点以准确计算缩放因子");

            // 1. 计算缩放因子（均匀缩放）
            Scale = CalculateScaleFactor(sourcePoints, targetPoints);

            // 2. 计算平移向量
            Translation = CalculateTranslation(sourcePoints, targetPoints, Scale);

            // 3. 创建4x4仿射矩阵
            Matrix = CreateMatrix(Scale, Translation);
        }

        /// <summary>
        /// 计算均匀缩放因子
        /// </summary>
        private double CalculateScaleFactor(List<Point3D> sourcePoints, List<Point3D> targetPoints)
        {
            int n = sourcePoints.Count;

            // 方法1：使用质心距离比（更稳定）
            Point3D sourceCentroid = CalculateCentroid(sourcePoints);
            Point3D targetCentroid = CalculateCentroid(targetPoints);

            double sumSourceDist = 0;
            double sumTargetDist = 0;

            for (int i = 0; i < n; i++)
            {
                sumSourceDist += sourcePoints[i].DistanceTo(sourceCentroid);
                sumTargetDist += targetPoints[i].DistanceTo(targetCentroid);
            }

            // 避免除以零
            if (Math.Abs(sumSourceDist) < 1e-10)
                return 1.0;

            return sumTargetDist / sumSourceDist;
        }

        /// <summary>
        /// 计算平移向量（考虑缩放后的偏移）
        /// </summary>
        private Point3D CalculateTranslation(List<Point3D> sourcePoints, List<Point3D> targetPoints, double scale)
        {
            // 缩放源点
            var scaledSource = sourcePoints.Select(p => p * scale).ToList();

            // 计算质心
            Point3D scaledCentroid = CalculateCentroid(scaledSource);
            Point3D targetCentroid = CalculateCentroid(targetPoints);

            // 平移向量 = 目标质心 - 缩放后的源质心
            return targetCentroid - scaledCentroid;
        }

        /// <summary>
        /// 计算点集质心
        /// </summary>
        private Point3D CalculateCentroid(List<Point3D> points)
        {
            double sumX = 0, sumY = 0, sumZ = 0;

            foreach (var point in points)
            {
                sumX += point.X;
                sumY += point.Y;
                sumZ += point.Z;
            }

            int count = points.Count;
            return new Point3D(sumX / count, sumY / count, sumZ / count);
        }

        /// <summary>
        /// 创建4x4仿射矩阵
        /// </summary>
        private double[,] CreateMatrix(double scale, Point3D translation)
        {
            double[,] matrix = new double[4, 4];

            // 缩放部分
            matrix[0, 0] = scale;
            matrix[1, 1] = scale;
            matrix[2, 2] = scale;
            matrix[3, 3] = 1.0;

            // 平移部分
            matrix[0, 3] = translation.X;
            matrix[1, 3] = translation.Y;
            matrix[2, 3] = translation.Z;

            return matrix;
        }

        /// <summary>
        /// 应用变换到点
        /// </summary>
        public Point3D Transform(Point3D point)
        {
            // 齐次坐标 [x, y, z, 1]
            double[] homogeneousPoint = { point.X, point.Y, point.Z, 1.0 };
            double[] result = new double[4];

            // 矩阵乘法
            for (int i = 0; i < 4; i++)
            {
                result[i] = 0;
                for (int j = 0; j < 4; j++)
                {
                    result[i] += Matrix[i, j] * homogeneousPoint[j];
                }
            }

            return new Point3D(result[0], result[1], result[2]);
        }

        /// <summary>
        /// 批量变换点
        /// </summary>
        public List<Point3D> Transform(List<Point3D> points)
        {
            return points.Select(Transform).ToList();
        }

        /// <summary>
        /// 获取逆矩阵
        /// </summary>
        public ScaleTranslationAffineMatrix GetInverse()
        {
            double inverseScale = 1.0 / Scale;
            Point3D inverseTranslation = Translation * (-inverseScale);

            return new ScaleTranslationAffineMatrix(
                inverseScale,
                inverseTranslation
            );
        }

        /// <summary>
        /// 构造函数（从缩放和平移创建）
        /// </summary>
        private ScaleTranslationAffineMatrix(double scale, Point3D translation)
        {
            Scale = scale;
            Translation = translation;
            Matrix = CreateMatrix(scale, translation);
        }

        public override string ToString()
        {
            return string.Format(
                "缩放平移仿射矩阵:\n" +
                "缩放因子: {0:F6}\n" +
                "平移向量: {1}\n" +
                "矩阵:\n" +
                "[{2:F6}, {3:F6}, {4:F6}, {5:F6}]\n" +
                "[{6:F6}, {7:F6}, {8:F6}, {9:F6}]\n" +
                "[{10:F6}, {11:F6}, {12:F6}, {13:F6}]\n" +
                "[{14:F6}, {15:F6}, {16:F6}, {17:F6}]",
                Scale, Translation,
                Matrix[0, 0], Matrix[0, 1], Matrix[0, 2], Matrix[0, 3],
                Matrix[1, 0], Matrix[1, 1], Matrix[1, 2], Matrix[1, 3],
                Matrix[2, 0], Matrix[2, 1], Matrix[2, 2], Matrix[2, 3],
                Matrix[3, 0], Matrix[3, 1], Matrix[3, 2], Matrix[3, 3]
            );
        }
    }

    /// <summary>
    /// 支持非均匀缩放的仿射矩阵
    /// </summary>
    public class UniformScaleAffineMatrix
    {
        /// <summary>
        /// X轴缩放因子
        /// </summary>
        public double ScaleX { get; private set; }

        /// <summary>
        /// Y轴缩放因子
        /// </summary>
        public double ScaleY { get; private set; }

        /// <summary>
        /// Z轴缩放因子
        /// </summary>
        public double ScaleZ { get; private set; }

        /// <summary>
        /// 平移向量
        /// </summary>
        public Point3D Translation { get; private set; }

        /// <summary>
        /// 4x4矩阵
        /// </summary>
        public double[,] Matrix { get; private set; }

        /// <summary>
        /// 从两组点计算非均匀缩放和平移
        /// </summary>
        public UniformScaleAffineMatrix(List<Point3D> sourcePoints, List<Point3D> targetPoints)
        {
            if (sourcePoints.Count < 3)
                throw new ArgumentException("至少需要3个点");

            // 计算质心
            Point3D sourceCentroid = CalculateCentroid(sourcePoints);
            Point3D targetCentroid = CalculateCentroid(targetPoints);

            // 去中心化
            var centeredSource = sourcePoints.Select(p => p - sourceCentroid).ToList();
            var centeredTarget = targetPoints.Select(p => p - targetCentroid).ToList();

            // 计算缩放因子（使用主成分分析简化方法）
            CalculateNonUniformScale(centeredSource, centeredTarget, out double sx, out double sy, out double sz);

            ScaleX = sx;
            ScaleY = sy;
            ScaleZ = sz;

            // 计算平移向量
            Translation = CalculateNonUniformTranslation(
                sourcePoints, targetPoints,
                ScaleX, ScaleY, ScaleZ
            );

            // 创建矩阵
            Matrix = CreateNonUniformMatrix(ScaleX, ScaleY, ScaleZ, Translation);
        }

        /// <summary>
        /// 计算非均匀缩放因子
        /// </summary>
        private void CalculateNonUniformScale(
            List<Point3D> centeredSource,
            List<Point3D> centeredTarget,
            out double scaleX, out double scaleY, out double scaleZ)
        {
            // 简单方法：计算各轴方向的缩放比
            // 更精确的方法可以使用奇异值分解(SVD)

            double sumSx = 0, sumSy = 0, sumSz = 0;
            double sumTx = 0, sumTy = 0, sumTz = 0;

            int n = centeredSource.Count;

            for (int i = 0; i < n; i++)
            {
                var s = centeredSource[i];
                var t = centeredTarget[i];

                // 使用绝对值避免符号问题
                sumSx += Math.Abs(s.X);
                sumSy += Math.Abs(s.Y);
                sumSz += Math.Abs(s.Z);

                sumTx += Math.Abs(t.X);
                sumTy += Math.Abs(t.Y);
                sumTz += Math.Abs(t.Z);
            }

            scaleX = (Math.Abs(sumSx) > 1e-10) ? sumTx / sumSx : 1.0;
            scaleY = (Math.Abs(sumSy) > 1e-10) ? sumTy / sumSy : 1.0;
            scaleZ = (Math.Abs(sumSz) > 1e-10) ? sumTz / sumSz : 1.0;
        }

        /// <summary>
        /// 计算非均匀缩放下的平移
        /// </summary>
        private Point3D CalculateNonUniformTranslation(
            List<Point3D> sourcePoints,
            List<Point3D> targetPoints,
            double scaleX, double scaleY, double scaleZ)
        {
            // 应用缩放
            var scaledSource = sourcePoints.Select(p =>
                new Point3D(p.X * scaleX, p.Y * scaleY, p.Z * scaleZ)
            ).ToList();

            // 计算质心差
            Point3D scaledCentroid = CalculateCentroid(scaledSource);
            Point3D targetCentroid = CalculateCentroid(targetPoints);

            return targetCentroid - scaledCentroid;
        }

        /// <summary>
        /// 创建非均匀缩放矩阵
        /// </summary>
        private double[,] CreateNonUniformMatrix(double sx, double sy, double sz, Point3D translation)
        {
            double[,] matrix = new double[4, 4];

            // 缩放部分
            matrix[0, 0] = sx;
            matrix[1, 1] = sy;
            matrix[2, 2] = sz;
            matrix[3, 3] = 1.0;

            // 平移部分
            matrix[0, 3] = translation.X;
            matrix[1, 3] = translation.Y;
            matrix[2, 3] = translation.Z;

            return matrix;
        }

        /// <summary>
        /// 应用变换
        /// </summary>
        public Point3D Transform(Point3D point)
        {
            double x = point.X * ScaleX + Translation.X;
            double y = point.Y * ScaleY + Translation.Y;
            double z = point.Z * ScaleZ + Translation.Z;

            return new Point3D(x, y, z);
        }

        private Point3D CalculateCentroid(List<Point3D> points)
        {
            double sumX = 0, sumY = 0, sumZ = 0;

            foreach (var point in points)
            {
                sumX += point.X;
                sumY += point.Y;
                sumZ += point.Z;
            }

            int count = points.Count;
            return new Point3D(sumX / count, sumY / count, sumZ / count);
        }
    }
    /// <summary>
    /// 3D点结构
    /// </summary>
    public struct Point3D
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        public Point3D(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Point3D operator -(Point3D a, Point3D b)
            => new Point3D(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        public static Point3D operator +(Point3D a, Point3D b)
            => new Point3D(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        public static Point3D operator *(Point3D p, double scale)
            => new Point3D(p.X * scale, p.Y * scale, p.Z * scale);

        public static Point3D operator /(Point3D p, double scale)
            => new Point3D(p.X / scale, p.Y / scale, p.Z / scale);

        public double DistanceTo(Point3D other)
        {
            double dx = X - other.X;
            double dy = Y - other.Y;
            double dz = Z - other.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public override string ToString() => $"({X:F6}, {Y:F6}, {Z:F6})";
    }
}
