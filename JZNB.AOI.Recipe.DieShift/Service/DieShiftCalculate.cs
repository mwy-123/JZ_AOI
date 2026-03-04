using JZNB.AOI.Common;
using JZNB.AOI.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static SkiaSharp.HarfBuzz.SKShaper;

namespace JZNB.AOI.Recipe.DieShiftModule.Service
{

    public class DieShiftCalculate
    {

        public static double CalculateLinesAngle(List<Position2D> referenceLine, List<Position2D> markLine, bool isOutAngle = false)
        {
            if (referenceLine == null || markLine == null)
            {
                return 0;
            }
            if (referenceLine.Count != 2 || markLine.Count != 2)
            {
                return 0;
            }
            Position2D v1 = new Position2D(markLine[1].X - markLine[0].X, markLine[1].Y - markLine[0].Y);
            Position2D v2 = new Position2D(referenceLine[1].X - referenceLine[0].X, referenceLine[1].Y - referenceLine[0].Y);

            // 计算点积
            double dotProduct = v1.X * v2.X + v1.Y * v2.Y;

            // 计算模长
            double magnitude1 = Math.Sqrt(v1.X * v1.X + v1.Y * v1.Y);
            double magnitude2 = Math.Sqrt(v2.X * v2.X + v2.Y * v2.Y);

            // 防止除以零
            if (magnitude1 == 0 || magnitude2 == 0)
                return 0;

            // 计算夹角的余弦值（并确保在[-1, 1]范围内）
            double cosAngle = dotProduct / (magnitude1 * magnitude2);
            cosAngle = Math.Max(-1, Math.Min(1, cosAngle));

            // 返回夹角（弧度）
            if (isOutAngle)
            {
                return Math.Acos(cosAngle);
            }
            else
            {
                return Math.Acos(cosAngle) * (180.0 / Math.PI);
            }

        }

        public static Position2D CalculateLinesMidpointOffset(List<Position2D> referenceLine, List<Position2D> markLine)
        {
            var result = new Position2D();
            if (referenceLine == null || markLine == null)
            {
                return result;
            }
            if (referenceLine.Count != 2 || markLine.Count != 2)
            {
                return result;
            }

            var referenceLineMid = new Position2D((referenceLine[0].X + referenceLine[1].X) / 2, (referenceLine[0].Y + referenceLine[1].Y) / 2);
            var markLineMid = new Position2D((markLine[0].X + markLine[1].X) / 2, (markLine[0].Y + markLine[1].Y) / 2);
            result.X = markLineMid.X - referenceLineMid.X;
            result.Y = markLineMid.Y - referenceLineMid.Y;

            return result;
        }



        /// <summary>
        /// 计算两个位置之间的X、Y距离
        /// </summary>
        /// <param name="referencePoint">基准点</param>
        /// <param name="markPoint">Die上的Mark点</param>
        /// <param name="result"></param>
        /// <returns></returns>
        public static bool CalculateDistance(Position2D referencePoint, Position2D markPoint,out TransformResult result)
        {
            result = new TransformResult();
            if (referencePoint == null || markPoint == null)
            {
                return false;
            }
            result.X = markPoint.X - referencePoint.X;
            result.Y = markPoint.Y - referencePoint.Y;
            return true;
        }

        /// <summary>
        /// 计算基准点连线和mark点连线的角度差
        /// </summary>
        /// <param name="referenceLine">基准点，2个</param>
        /// <param name="markLine">mark点，2个</param>
        /// <param name="result"></param>
        /// <param name="isOutAngle">是否输出角度（默认弧度）</param>
        /// <returns></returns>
        public static bool CalculateAngle(List<Position2D> referenceLine, List<Position2D> markLine,out TransformResult result, bool isOutAngle = false)
        {
            result = new TransformResult();
            if (referenceLine == null || markLine == null)
            {
                return false;
            }
            if (referenceLine.Count != 2 || markLine.Count != 2)
            {
                return false;
            }
            result.Angle = CalculateLinesAngle(referenceLine, markLine,isOutAngle);
            return true;
        }

        /// <summary>
        /// 计算基准点连线和mark点连线的中点偏移量
        /// </summary>
        /// <param name="referenceLine">基准点，2个</param>
        /// <param name="markLine">mark点，2个</param>
        /// <param name="result"></param>
        /// <param name="isOutAngle">是否输出角度（默认弧度）</param>
        /// <returns></returns>
        public static bool CalculateOffset(List<Position2D> referenceLine, List<Position2D> markLine, out TransformResult result)
        {
            result = new TransformResult();
            if (referenceLine == null || markLine == null)
            {
                return false;
            }
            if (referenceLine.Count != 2 || markLine.Count != 2)
            {
                return false;
            }
            var offset = CalculateLinesMidpointOffset(referenceLine, markLine);
            result.X = offset.X;
            result.Y = offset.Y;

            return true;
        }

        /// <summary>
        /// 计算基准点连线和mark点连线的中点偏移量和角度差
        /// </summary>
        /// <param name="referenceLine">基准点，2个</param>
        /// <param name="markLine">mark点，2个</param>
        /// <param name="result"></param>
        /// <param name="isOutAngle">是否输出角度（默认弧度）</param>
        /// <returns></returns>
        public static bool CalculateOffsetAngle(List<Position2D> referenceLine, List<Position2D> markLine,out TransformResult result, bool isOutAngle = false)
        {
            result = new TransformResult();
            if (referenceLine == null || markLine == null)
            {
                return false;
            }
            if (referenceLine.Count != 2 || markLine.Count != 2)
            {
                return false;
            }
            result.Angle = CalculateLinesAngle(referenceLine, markLine, isOutAngle);
            var offset = CalculateLinesMidpointOffset(referenceLine, markLine);
            result.X = offset.X;
            result.Y = offset.Y;

            return true;
        }
        
        
        // 坐标变换计算类
        /// <summary>
        /// 建立坐标系并计算目标线段的角度和中点
        /// </summary>
        /// <param name="basePoints">基准点集合（必须包含恰好2个点）</param>
        /// <param name="targetPoints">目标点集合（必须包含恰好2个点）</param>
        /// <param name="IsYAxisReflection">当前计算是否绕Y镜像，默认不镜像</param>
        /// <returns>变换结果，包含角度和中点坐标</returns>
        /// <exception cref="ArgumentException">当点集合不包含恰好2个点时抛出</exception>
        public static TransformResult CalculateLineInNewCoordinate(List<Model.Point> basePoints, List<Model.Point> targetPoints, bool IsYAxisReflection = false, bool isAngle = false)
        {
            // 检查输入参数
            if (basePoints.Count != 2 || targetPoints.Count != 2)
            {
                throw new ArgumentException("每个集合必须包含恰好2个点");
            }

            Model.Point base1 = basePoints[0];
            Model.Point base2 = basePoints[1];
            Model.Point target1 = targetPoints[0];
            Model.Point target2 = targetPoints[1];

            // 建立新坐标系
            // 1. 计算原点（基准线段中点）
            Model.Point origin = new Model.Point((base1.X + base2.X) / 2.0, (base1.Y + base2.Y) / 2.0);

            // 2. 计算X轴方向（基准线段方向：从点0到点1）
            Model.Point xAxis = (base2 - base1).Normalize();
            Model.Point yAxis = new Model.Point();

            if (!IsYAxisReflection)
            {
                // 3. 计算Y轴方向（垂直于X轴，正方向为下到上）
                yAxis = new Model.Point(xAxis.Y, -xAxis.X);  // 顺时针旋转90度，使Y正方向为下到上

            }
            else
            {
                // 3. 计算Y轴方向（垂直于X轴，正方向为下到上）
                yAxis = new Model.Point(-xAxis.Y, xAxis.X);  // 逆时针旋转90度，使Y正方向为下到上
            }
            // 将目标点转换到新坐标系的内部函数
            Model.Point TransformPoint(Model.Point p)
            {
                Model.Point relative = p - origin;
                double newX = relative.X * xAxis.X + relative.Y * xAxis.Y;  // 点积计算新X坐标
                double newY = relative.X * yAxis.X + relative.Y * yAxis.Y;  // 点积计算新Y坐标
                return new Model.Point(newX, newY);
            }

            Model.Point newTarget1 = TransformPoint(target1);
            Model.Point newTarget2 = TransformPoint(target2);

            // 计算目标线段在新坐标系下的中点
            Model.Point midpoint = new Model.Point((newTarget1.X + newTarget2.X) / 2.0,
                                      (newTarget1.Y + newTarget2.Y) / 2.0);

            // 计算目标线段在新坐标系下的角度
            Model.Point direction = newTarget2 - newTarget1;
            double angle = Math.Atan2(direction.Y, direction.X);
            //角度
            double angleDegree = angle * (180 / Math.PI);
            if (isAngle)
            {
                return new TransformResult(angleDegree, midpoint.X,midpoint.Y);
            }
            else
            {
                return new TransformResult(angle, midpoint.X, midpoint.Y);
            }
        }

        /// <summary>
        /// 计算待测点中点在以Base1-Base2中点为原点、Y轴向上的新坐标系下的值
        /// </summary>
        /// <param name="base1">基准点1</param>
        /// <param name="base2">基准点2</param>
        /// <param name="target1">Die mark1</param>
        /// <param name="target2">Die mark2</param>
        /// <param name="rotationAngleDegree">坐标系旋转的角度</param>
        /// <returns></returns>
        public static TransformResult CalculateStandardLCS(Position2D base1, Position2D base2, Position2D target1, Position2D target2, double rotationAngleDegree = 40.57)
        {
            // --- 1. 确定原点 (基础点连线中点) ---
            double ox = (base1.X + base2.X) / 2.0;
            double oy = (base1.Y + base2.Y) / 2.0;

            // --- 2. 确定待测中点 (在全局坐标系下) ---
            double mx = (target1.X + target2.X) / 2.0;
            double my = (target1.Y + target2.Y) / 2.0;

            // --- 3. 确定新坐标系 Stage_X 轴的角度 ---
            // 基础方向角度 (弧度)
            double theta = Math.Atan2(base2.Y - base1.Y, base2.X - base1.X);
            // 叠加旋转参数后的 Stage_X 轴全局角度
            double alpha = theta + (rotationAngleDegree * Math.PI / 180.0);

            // --- 4. 坐标平移 ---
            // 待测中点相对于新原点的偏移
            double dx = mx - ox;
            double dy = my - oy;

            // --- 5. 旋转投影 (修改为X轴顺时针90度作为Y轴) ---
            // 新 Stage_X 坐标公式不变
            double lcsX = dx * Math.Cos(alpha) + dy * Math.Sin(alpha);

            // 核心修改：Y轴改为X轴顺时针90度的方向
            // 原公式 (逆时针90度)：-dx * sin(alpha) + dy * cos(alpha)
            // 新公式 (顺时针90度)：dx * sin(alpha) - dy * cos(alpha)
            double lcsY = dx * Math.Sin(alpha) - dy * Math.Cos(alpha);

            // --- 6. 计算待测线角度 ---
            // 待测线全局角度
            double targetGlobalAngle = Math.Atan2(target2.Y - target1.Y, target2.X - target1.X);

            // 在新坐标系下的角度 = 全局角度 - 坐标系旋转角
            double relativeRad = targetGlobalAngle - alpha;
            double finalAngle = relativeRad * (180.0 / Math.PI);

            // 规范化角度到 [-180, 180]
            finalAngle = (finalAngle + 180) % 360;
            if (finalAngle < 0) finalAngle += 360;
            finalAngle -= 180;
            var res = new TransformResult();
            res.X = lcsX;
            res.Y = lcsY;
            res.Angle = finalAngle;

            return res;
        }


    }
}
