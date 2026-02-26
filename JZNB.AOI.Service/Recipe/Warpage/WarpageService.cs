using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Algo;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Service.Measure;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using MaterialDesignColors;
using SqlSugar;
using SqlSugar.SplitTableExtensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static JZNB.AOI.Algo.WarpageCal;

namespace JZNB.AOI.Service.Recipe.Warpage
{
    public class WarpageService : IRecipeService
    {
        public string ModuleName { get; set; } = "WarpageService";
        public MeasureRecipe? Recipe { get; set; }
        WarpageMeasure? warpage;
        IMotionService? motionService;
        IHeightMeasureSensorService? heightMeasure;

        WarpageMeasureEvent? warpageModel;

        private double initAngle = 0;

        private List<Point3D> measurePoints = new();

        public WarpageService(IMotionService motion, IHeightMeasureSensorService heightMeasure, WarpageMeasureEvent warpageModel)
        {
            this.motionService = motion;
            this.heightMeasure = heightMeasure;
            this.warpageModel = warpageModel;
        }
        public WarpageService() { }
        public bool Run(MeasureRecipe recipe, CancellationTokenSource cts)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            //脱机时候调试用
            //if (GlobalData.Simulation)
            //{
            //    return true;
            //}
            Recipe = recipe;

            warpage = Recipe.WarpageMeasure;

            //流程

            //先移动到chuck中心点
            motionService!.AxesAbsMove2D(new Position2D(189.415, 254.2591));
            motionService!.AxisR!.MoveAbsolute(-90);
            initAngle = motionService.AxisR!.GetPosition();


            if (warpage.IsLoopMeasure)
            {
                CreateLoopMeasure();
            }
            else
            {
                CreateRandomMeasure();
            }

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }
        /// <summary>
        /// 圆环测量
        /// </summary>
        /// <returns></returns>
        private bool CreateLoopMeasure()
        {
            try
            {
                warpageModel!.ClearAllCanvas();
                warpageModel!.UpdateLoopMap();
                measurePoints.Clear();
                int pointIndex = 0;
                for (int i = 0; i < warpage!.MeasureLoop.Count; i++)
                {
                    WarpageLoopParam curLoopParam = warpage!.MeasureLoop[i];
                    double innerRadius = i == warpage!.MeasureLoop.Count - 1 ? 0 : warpage!.MeasureLoop[i + 1].X;
                    int count = curLoopParam.Count;

                    int startPointIndex = pointIndex;// 计算当前圈的起始索引
                    bool isClockwise = i % 2 == 0; // 偶数圈顺时针

                    double firstAngle = 0;

                    // 遍历当前圈的所有点
                    for (int j = 0; j < count; j++)
                    {

                        int actualIndex;  // 根据方向计算实际点索引

                        if (isClockwise)
                        {
                            // 顺时针：从起始点开始正向遍历
                            actualIndex = startPointIndex + j;
                        }
                        else
                        {
                            // 逆时针：从起始点开始反向遍历
                            actualIndex = startPointIndex + count - j - 1;
                        }

                        WarpageMeasurePosition point = warpage.MeasurePoint[actualIndex];

                        // 计算目标角度
                        double targetAngle = point.R;

                        // 执行移动
                        motionService!.AxisX!.MoveAbsolute(curLoopParam.X);
                        motionService!.AxisR!.MoveAbsolute(targetAngle);

                        //point.WarpageValue = heightMeasure!.StartOneAcquisition().measureValue;

                        //point.WarpageValue = 1220 - ((i + 1) * 2)+ new Random().NextDouble();

                        point.WarpageValue = new Random().Next(1000, 1500) + new Random().NextDouble();
                        
                        Position2D position = CalculateRotateCoordinate(targetAngle, new Position2D(curLoopParam.X, 254.2591));
                        Point3D point3D = new Point3D(position.X, position.Y, point.WarpageValue);
                        measurePoints.Add(point3D);

                        // 记录第一个点的角度
                        if (j == 0)
                            firstAngle = targetAngle;

                        // 计算下一个角度
                        double startAngle = 0;
                        double endAngle = 0;

                        // 计算下一个点的索引
                        int nextIndex;
                        if (isClockwise)
                        {
                            startAngle = point.R;
                            nextIndex = startPointIndex + j + 1;
                            endAngle = j == count - 1 ? firstAngle : warpage.MeasurePoint[nextIndex].R;
                        }
                        else
                        {
                            endAngle = point.R;
                            nextIndex = startPointIndex + count - j - 1 - 1;
                            startAngle = j == count - 1 ? firstAngle : warpage.MeasurePoint[nextIndex].R;
                        }

                        // 通知更新
                        warpageModel!.NoticeUpdateMap(point, startAngle, endAngle, curLoopParam.X, innerRadius);

                        //Thread.Sleep(10);
                    }

                    // 更新 pointIndex，为下一圈做准备
                    pointIndex += count;
                }
                WarpageResult result = WarpageCal.CalWarpageOneSide(measurePoints);

                warpageModel.UpdateHeatMap();

                return true;

            }
            catch (OperationCanceledException ex)
            {
                return false;
            }
        }
        /// <summary>
        /// 随机点测量
        /// </summary>
        /// <returns></returns>
        private bool CreateRandomMeasure()
        {
            try
            {
                //warpageModel!.ClearAllCanvas();
                warpageModel!.UpdateDotMap();
                foreach (var point in warpage!.MeasurePoint)
                {
                    Position2D position = new Position2D(point.X, point.Y);

                    //轴移动
                    motionService!.AxesAbsMove2D(position);

                    //获取测量值
                    //point.WarpageValue = heightMeasure!.StartOneAcquisition().measureValue;
                    point.WarpageValue = new Random().Next(1000, 1500) + new Random().NextDouble();
                    //更新检测的点
                    warpageModel!.NoticeUpdateMap(point, 0, 0, 0, 0);

                    Thread.Sleep(500);
                }

                return true;
            }
            catch (Exception)
            {
                return false;
            }

        }

        /// <summary>
        /// 计算旋转坐标
        /// </summary>
        private Position2D CalculateRotateCoordinate(double angle, Position2D position)
        {
            //x1:旋转中心x，y1:旋转中心y, r1:初始机台r读数(需转弧度)，r2:机台旋转后r读数(为弧度)
            HTuple x1, y1, r1, r2, mat, invertmat, xnew, ynew;
            x1 = 189.415;
            y1 = 254.2591;
            r1 = initAngle * Math.PI / 180.0;
            r2 = angle * Math.PI / 180.0;
            xnew = position.X;
            ynew = position.Y;

            HOperatorSet.VectorAngleToRigid(x1, y1, r1, x1, y1, r2, out mat);
            //矩阵取逆
            HOperatorSet.HomMat2dInvert(mat, out invertmat);
            //将旋转后的xy点，传入
            HOperatorSet.AffineTransPoint2d(invertmat, xnew, ynew, out xnew, out ynew);
            return new Position2D(xnew, ynew);
        }
    }
}
