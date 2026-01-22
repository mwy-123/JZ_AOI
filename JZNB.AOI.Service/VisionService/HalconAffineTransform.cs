using HalconDotNet;
using MathNet.Numerics.LinearAlgebra;
using MathNet.Numerics.LinearAlgebra.Double;
using System;
using System;
using System.Collections.Generic;
using System.Linq;

namespace JZNB.AOI.Service.VisionService
{

    public class AffineTransformer
    {
        /// <summary>
        /// 创建3轴平移仿射矩阵（4x4齐次坐标矩阵）
        /// </summary>
        /// <param name="sourcePoints">源点集合</param>
        /// <param name="targetPoints">目标点集合</param>
        /// <returns>4x4仿射变换矩阵</returns>
        public static Matrix<double> CreateTranslationMatrix( List<Vector3> sourcePoints, List<Vector3> targetPoints)
        {
            if (sourcePoints.Count != targetPoints.Count)
                throw new ArgumentException("点集数量必须相同");

            if (sourcePoints.Count < 1)
                throw new ArgumentException("至少需要一个点");

            // 计算质心
            Vector3 sourceCentroid = CalculateCentroid(sourcePoints);
            Vector3 targetCentroid = CalculateCentroid(targetPoints);

            // 计算平移向量
            Vector3 translation = targetCentroid - sourceCentroid;

            // 创建4x4仿射矩阵
            // | 1 0 0 tx |
            // | 0 1 0 ty |
            // | 0 0 1 tz |
            // | 0 0 0 1  |
            var matrix = Matrix<double>.Build.DenseIdentity(4, 4);
            matrix[0, 3] = translation.X;
            matrix[1, 3] = translation.Y;
            matrix[2, 3] = translation.Z;

            return matrix;
        }

        /// <summary>
        /// 计算点集的质心
        /// </summary>
        private static Vector3 CalculateCentroid(List<Vector3> points)
        {
            double sumX = 0, sumY = 0, sumZ = 0;

            foreach (var point in points)
            {
                sumX += point.X;
                sumY += point.Y;
                sumZ += point.Z;
            }

            int count = points.Count;
            return new Vector3(sumX / count, sumY / count, sumZ / count);
        }

        /// <summary>
        /// 应用变换矩阵到点
        /// </summary>
        public static Vector3 TransformPoint(Matrix<double> transformMatrix, Vector3 point)
        {
            // 将3D点转换为齐次坐标 [x, y, z, 1]
            var homogeneousPoint = Vector<double>.Build.Dense(new double[]
            {
            point.X, point.Y, point.Z, 1.0
            });

            // 应用变换
            var transformed = transformMatrix * homogeneousPoint;

            // 返回3D坐标（齐次坐标的w分量应该为1）
            return new Vector3(
                transformed[0] / transformed[3],
                transformed[1] / transformed[3],
                transformed[2] / transformed[3]
            );
        }
    }
    // 3D向量结构
    public struct Vector3
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        public Vector3(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static Vector3 operator -(Vector3 a, Vector3 b)
        {
            return new Vector3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        }

        public static Vector3 operator +(Vector3 a, Vector3 b)
        {
            return new Vector3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        }

        public override string ToString()
        {
            return $"({X:F3}, {Y:F3}, {Z:F3})";
        }
    }

    public class HalconAffineTransform2D
    {
        private HTuple _homMat2D;

        public HalconAffineTransform2D()
        {
            HOperatorSet.HomMat2dIdentity(out _homMat2D);
        }

        // 平移
        public void Translate(double tx, double ty)
        {
            HOperatorSet.HomMat2dTranslate(_homMat2D, tx, ty, out _homMat2D);
        }

        // 旋转（输入为角度）
        public void Rotate(double angleDegrees, double pivotX, double pivotY)
        {
            double angleRad = angleDegrees * Math.PI / 180.0;
            HOperatorSet.HomMat2dRotate(_homMat2D, angleRad, pivotX, pivotY, out _homMat2D);
        }

        // 缩放
        public void Scale(double sx, double sy, double pivotX, double pivotY)
        {
            HOperatorSet.HomMat2dScale(_homMat2D, sx, sy, pivotX, pivotY, out _homMat2D);
        }

        // 获取变换矩阵
        public HTuple GetHomMat2D()
        {
            return _homMat2D;
        }


        // 通过矩阵点位创建变换矩阵
        public void CreateHomMat2dByMatrix(double[] originalX, double[] originalY, double[] targetX, double[] targetY)
        {
            HOperatorSet.VectorToHomMat2d(
                new HTuple(originalX),
                new HTuple(originalY),
                new HTuple(targetX),
                new HTuple(targetY),
                out _homMat2D
                );
        }

        // 重置为单位矩阵
        public void Reset()
        {
            HOperatorSet.HomMat2dIdentity(out _homMat2D);
        }

        // 应用变换到点
        public void TransformPoint(double x, double y, out double qx, out double qy)
        {
            HTuple qxTuple, qyTuple;
            HOperatorSet.AffineTransPoint2d(_homMat2D, x, y, out qxTuple, out qyTuple);
            qx = qxTuple.D;
            qy = qyTuple.D;
        }

        public void TransformPoints(double[] x, double[] y, out double[] qx, out double[] qy)
        {
            HTuple qxTuple, qyTuple;
            HOperatorSet.AffineTransPoint2d(_homMat2D, new HTuple(x), new HTuple(y), out qxTuple, out qyTuple);
            qx = qxTuple.ToDArr();
            qy = qyTuple.ToDArr();
        }
    }

    public class Halcon3DTransform
    {
        // 创建单位矩阵
        public static HTuple CreateIdentity3D()
        {
            HTuple homMat3D;
            HOperatorSet.HomMat3dIdentity(out homMat3D);
            return homMat3D;
        }

        // 平移变换
        public static HTuple CreateTranslation3D(double tx, double ty, double tz)
        {
            HTuple homMat3D;
            HOperatorSet.HomMat3dIdentity(out homMat3D);
            HOperatorSet.HomMat3dTranslate(homMat3D, tx, ty, tz, out homMat3D);
            return homMat3D;
        }

        // 旋转变换（绕X轴）
        public static HTuple CreateRotationX3D(double angleDeg, double px, double py, double pz)
        {
            double angleRad = angleDeg * Math.PI / 180.0;
            HTuple homMat3D;
            HOperatorSet.HomMat3dIdentity(out homMat3D);
            HOperatorSet.HomMat3dRotate(homMat3D, angleRad, "x", px, py, pz, out homMat3D);
            return homMat3D;
        }

        // 旋转变换（绕Y轴）
        public static HTuple CreateRotationY3D(double angleDeg, double px, double py, double pz)
        {
            double angleRad = angleDeg * Math.PI / 180.0;
            HTuple homMat3D;
            HOperatorSet.HomMat3dIdentity(out homMat3D);
            HOperatorSet.HomMat3dRotate(homMat3D, angleRad, "y", px, py, pz, out homMat3D);
            return homMat3D;
        }

        // 旋转变换（绕Z轴）
        public static HTuple CreateRotationZ3D(double angleDeg, double px, double py, double pz)
        {
            double angleRad = angleDeg * Math.PI / 180.0;
            HTuple homMat3D;
            HOperatorSet.HomMat3dIdentity(out homMat3D);
            HOperatorSet.HomMat3dRotate(homMat3D, angleRad, "z", px, py, pz, out homMat3D);
            return homMat3D;
        }

        // 缩放变换
        public static HTuple CreateScaling3D(double sx, double sy, double sz, double px, double py, double pz)
        {
            HTuple homMat3D;
            HOperatorSet.HomMat3dIdentity(out homMat3D);
            HOperatorSet.HomMat3dScale(homMat3D, sx, sy, sz, px, py, pz, out homMat3D);
            return homMat3D;
        }
    }

    public class PointBased3DTransform
    {
        // 根据对应点创建3D变换矩阵（至少4对点）
        public static HTuple CreateFromCorrespondingPoints( double[] sourceX, double[] sourceY, double[] sourceZ,
            double[] targetX, double[] targetY, double[] targetZ, string transformationType = "rigid")
        {
            if (sourceX.Length < 4 || sourceX.Length != targetX.Length)
                throw new ArgumentException("至少需要4对对应点");

            HTuple homMat3D;

            // 转换为HTuple
            HTuple tupleSourceX = new HTuple(sourceX);
            HTuple tupleSourceY = new HTuple(sourceY);
            HTuple tupleSourceZ = new HTuple(sourceZ);
            HTuple tupleTargetX = new HTuple(targetX);
            HTuple tupleTargetY = new HTuple(targetY);
            HTuple tupleTargetZ = new HTuple(targetZ);

            // 正确的VectorToHomMat3d调用
            HOperatorSet.VectorToHomMat3d(
                transformationType, // 变换类型参数
                tupleSourceX, tupleSourceY, tupleSourceZ,
                tupleTargetX, tupleTargetY, tupleTargetZ,
                out homMat3D);

            return homMat3D;
        }

        // 应用3D变换到点
        public static void TransformPoints(
            HTuple homMat3D,
            double[] pointsX, double[] pointsY, double[] pointsZ,
            out double[] resultX, out double[] resultY, out double[] resultZ)
        {
            int count = pointsX.Length;
            resultX = new double[count];
            resultY = new double[count];
            resultZ = new double[count];

            for (int i = 0; i < count; i++)
            {
                HTuple qx, qy, qz;
                HOperatorSet.AffineTransPoint3d(
                    homMat3D,
                    pointsX[i], pointsY[i], pointsZ[i],
                    out qx, out qy, out qz);

                resultX[i] = qx.D;
                resultY[i] = qy.D;
                resultZ[i] = qz.D;
            }
        }
    }
    //使用示例
    public class ImageTransformer
    {
        public void ApplyAffineTransform(HObject imageIn, out HObject imageOut)
        {
            // 创建变换矩阵
            HTuple homMat2D;
            HOperatorSet.HomMat2dIdentity(out homMat2D);

            // 应用变换
            HOperatorSet.HomMat2dTranslate(homMat2D, 50, 30, out homMat2D);
            HOperatorSet.HomMat2dRotate(homMat2D, 15 * Math.PI / 180, 0, 0, out homMat2D);

            // 对图像应用仿射变换
            HOperatorSet.AffineTransImage(imageIn, out imageOut, homMat2D,
                                          "constant", "false");
        }

        // 变换区域
        public void TransformRegion(HObject regionIn, out HObject regionOut)
        {
            HTuple homMat2D;
            HOperatorSet.HomMat2dIdentity(out homMat2D);
            HOperatorSet.HomMat2dRotate(homMat2D, 45 * Math.PI / 180, 100, 100, out homMat2D);

            HOperatorSet.AffineTransRegion(regionIn, out regionOut, homMat2D, "nearest_neighbor");
        }

        // 变换轮廓
        public void TransformContour(HObject contourIn, out HObject contourOut)
        {
            HTuple homMat2D;
            HOperatorSet.HomMat2dIdentity(out homMat2D);
            HOperatorSet.HomMat2dScale(homMat2D, 1.5, 1.5, 0, 0, out homMat2D);

            HOperatorSet.AffineTransContourXld(contourIn, out contourOut, homMat2D);
        }

    }
}
