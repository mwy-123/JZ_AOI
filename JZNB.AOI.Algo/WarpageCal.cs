using HalconDotNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Algo
{
    public class WarpageCal
    {
        public class WarpageResult
        {
            // 以拟合平面为参考计算的翘曲度（点到平面的距离范围-适用于双边）
            public double PlaneWarpage { get; set; }

            // 以原始 Z 值最大最小差计算的翘曲度(适用于单边)
            public double ZRangeWarpage { get; set; }

            // 拟合平面系数 a,b,c（z = a*x + b*y + c）
            public double[] PlaneCoefficients { get; set; }

            // 最小距离（相对于拟合平面）
            public double MinDistance { get; set; }
            //最大距离（相对于拟合平面）
            public double MaxDistance { get; set; }

            //所有点位相对平面距离
            public List<double> PlanesDist { get; set; }
        }

        public class Point3D
        {
            public double X { get; set; }
            public double Y { get; set; }
            public double Z { get; set; }
            public Point3D() { }
            public Point3D(double x, double y, double z)
            {
                X = x;
                Y = y;
                Z = z;
            }
        }

        // 拟合平面，返回 z = ax + by + c 的系数 [a, b, c]
        public static double[] FitPlane(List<Point3D> pts)
        {
            int n = pts.Count;
            double[,] A = new double[3, 3];
            double[] B = new double[3];
            for (int i = 0; i < n; i++)
            {
                double x = pts[i].X;
                double y = pts[i].Y;
                double z = pts[i].Z;
                A[0, 0] += x * x;
                A[0, 1] += x * y;
                A[0, 2] += x;
                A[1, 0] += x * y;
                A[1, 1] += y * y;
                A[1, 2] += y;
                A[2, 0] += x;
                A[2, 1] += y;
                B[0] += x * z;
                B[1] += y * z;
                B[2] += z;
            }
            A[2, 2] = n;
            // 求解线性方程组 A * X = B
            double[] X = Solve3x3GS(A, B);
            return X;
        }

        // 求解3x3线性方程组
        private static double[] Solve3x3(double[,] A, double[] B)
        {
            // 用克拉默法则
            double detA = Determinant3x3(A);
            if (Math.Abs(detA) < 1e-12) return new double[3];
            double[,] A1 = (double[,])A.Clone();
            double[,] A2 = (double[,])A.Clone();
            double[,] A3 = (double[,])A.Clone();
            for (int i = 0; i < 3; i++) { A1[i, 0] = B[i]; }
            for (int i = 0; i < 3; i++) { A2[i, 1] = B[i]; }
            for (int i = 0; i < 3; i++) { A3[i, 2] = B[i]; }
            double x = Determinant3x3(A1) / detA;
            double y = Determinant3x3(A2) / detA;
            double z = Determinant3x3(A3) / detA;
            return new double[] { x, y, z };
        }

        // 求解3x3线性方程组（使用高斯消去法，带列主元）
        private static double[] Solve3x3GS(double[,] A, double[] B)
        {
            // 构造增强矩阵 3x4
            double[,] M = new double[3, 4];
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++) M[i, j] = A[i, j];
                M[i, 3] = B[i];
            }

            const double EPS = 1e-15;

            // 高斯消元（列主元）
            for (int col = 0; col < 3; col++)
            {
                // 找到绝对值最大的主元行
                int pivot = col;
                double maxAbs = Math.Abs(M[col, col]);
                for (int row = col + 1; row < 3; row++)
                {
                    double val = Math.Abs(M[row, col]);
                    if (val > maxAbs)
                    {
                        maxAbs = val;
                        pivot = row;
                    }
                }

                if (maxAbs < EPS)
                {
                    // 矩阵奇异或接近奇异，返回零解
                    return new double[3];
                }

                // 交换行
                if (pivot != col)
                {
                    for (int k = col; k < 4; k++)
                    {
                        double tmp = M[col, k];
                        M[col, k] = M[pivot, k];
                        M[pivot, k] = tmp;
                    }
                }

                // 归一化当前行并消去下面的行
                double diag = M[col, col];
                for (int k = col; k < 4; k++) M[col, k] /= diag;

                for (int row = 0; row < 3; row++)
                {
                    if (row == col) continue;
                    double factor = M[row, col];
                    if (Math.Abs(factor) < EPS) continue;
                    for (int k = col; k < 4; k++)
                    {
                        M[row, k] -= factor * M[col, k];
                    }
                }
            }

            // 现在增强矩阵应该为 [I | X]
            double[] Xres = new double[3];
            for (int i = 0; i < 3; i++) Xres[i] = M[i, 3];
            return Xres;
        }

        private static double Determinant3x3(double[,] m)
        {
            return m[0, 0] * m[1, 1] * m[2, 2] + m[0, 1] * m[1, 2] * m[2, 0] + m[0, 2] * m[1, 0] * m[2, 1]
                 - m[0, 2] * m[1, 1] * m[2, 0] - m[0, 1] * m[1, 0] * m[2, 2] - m[0, 0] * m[1, 2] * m[2, 1];

            HTuple x1, y1, r1, r2, mat, invertmat, xnew, ynew;
            //x1:旋转中心x，y1:旋转中心y, r1:初始机台r读数(需转弧度)，r2:机台旋转后r读数(为弧度)
            HOperatorSet.VectorAngleToRigid(x1, y1, r1, x1, y1, r2, out mat);
            //矩阵取逆
            HOperatorSet.HomMat2dInvert(mat, out invertmat);
            //将旋转后的xy点，传入
            HOperatorSet.AffineTransPoint2d(invertmat, xnew, ynew, out xnew, out ynew);
        }

        

        // 单边翘曲度，返回 WarpageResult（包含以拟合平面为参考的翘曲度和 Z 范围翘曲度）
        public static WarpageResult CalWarpageOneSide(List<Point3D> pts)
        {
            var result = new WarpageResult();
            result.PlanesDist = new List<double>();
            if (pts == null || pts.Count == 0)
                return result;

            var coeffs = FitPlane(pts); // z = ax + by + c
            result.PlaneCoefficients = coeffs;

            double a = coeffs[0];
            double b = coeffs[1];
            double c = coeffs[2];
            double denom = Math.Sqrt(a * a + b * b + 1.0);

            double minz = pts.Min(p => p.Z);
            double maxz = pts.Max(p => p.Z);
            result.ZRangeWarpage = maxz - minz;

            double disMin = double.PositiveInfinity;
            double disMax = double.NegativeInfinity;
            for (int i = 0; i < pts.Count; i++)
            {
                double dis = (a * pts[i].X + b * pts[i].Y + c - pts[i].Z) / denom;
                result.PlanesDist.Add(dis);
                if (dis < disMin) disMin = dis;
                if (dis > disMax) disMax = dis;
            }
            result.MinDistance = disMin;
            result.MaxDistance = disMax;
            result.PlaneWarpage = disMax - disMin;
            return result;
        }

        // 双边翘曲度，先对上下点取平均再计算
        public static WarpageResult CalWarpageTwoSides(List<Point3D> ptsUp, List<Point3D> ptsDown)
        {
            var result = new WarpageResult();
            if (ptsUp == null || ptsDown == null || ptsUp.Count != ptsDown.Count || ptsUp.Count == 0)
                return result;

            var pts = new List<Point3D>();
            for (int i = 0; i < ptsUp.Count; i++)
            {
                pts.Add(new Point3D(
                    (ptsUp[i].X + ptsDown[i].X) / 2.0,
                    (ptsUp[i].Y + ptsDown[i].Y) / 2.0,
                    (ptsUp[i].Z + ptsDown[i].Z) / 2.0));
            }

            var coeffs = FitPlane(pts); // z = ax + by + c
            result.PlaneCoefficients = coeffs;

            double a = coeffs[0];
            double b = coeffs[1];
            double c = coeffs[2];
            double denom = Math.Sqrt(a * a + b * b + 1.0);

            double minz = pts.Min(p => p.Z);
            double maxz = pts.Max(p => p.Z);
            result.ZRangeWarpage = maxz - minz;

            double disMin = double.PositiveInfinity;
            double disMax = double.NegativeInfinity;
            for (int i = 0; i < pts.Count; i++)
            {
                double dis = (a * pts[i].X + b * pts[i].Y + c - pts[i].Z) / denom;
                if (dis < disMin) disMin = dis;
                if (dis > disMax) disMax = dis;
            }
            result.MinDistance = disMin;
            result.MaxDistance = disMax;
            result.PlaneWarpage = disMax - disMin;
            return result;
        }
    }
}
