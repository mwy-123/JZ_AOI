using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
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

        /// <summary>
        /// MVVM框架的消息器（依赖注入）
        /// </summary>
        private readonly IMessenger? _messenger;

        private double initAngle = 0;

        private List<Point3D> measurePoints = new();
        List<HeatPoint> heatPoint = new List<HeatPoint>();
        public WarpageService(IMotionService motion, IHeightMeasureSensorService heightMeasure, IMessenger messenger)
        {
            this.motionService = motion;
            this.heightMeasure = heightMeasure;
            this._messenger = messenger;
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
            motionService!.AxisZ!.MoveAbsolute(warpage.MeasureHeight);
            initAngle = motionService.AxisR!.GetPosition();

            if (warpage.IsLoopMeasure)
            {
                CreateLoopMeasure();
            }
            else if (warpage.IsLineMeasure)
            {
                //CreateRowMeasure();
            }
            else if (warpage.IsRandomMeasure)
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
                _messenger!.Send(new UpdateWaferMapMessage(Recipe!));
                measurePoints.Clear();
                heatPoint.Clear();
                int pointIndex = 0;
                for (int i = 0; i < warpage!.MeasureLoop.Count; i++)
                {
                    WarpageLoopParam curLoopParam = warpage!.MeasureLoop[i];
                    double innerRadius = i == warpage!.MeasureLoop.Count - 1 ? 0 : warpage!.MeasureLoop[i + 1].X;
                    int count = curLoopParam.Count;

                    int startPointIndex = pointIndex;// 计算当前圈的起始索引
                    bool isClockwise = i % 2 == 0; // 偶数圈顺时针

                    double firstAngle = 0;

                    //计算热力图半径
                    double heatRadius = Math.Abs(curLoopParam.X - 189.415);

                    motionService!.AxisX!.MoveAbsolute(curLoopParam.X);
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

                        double x = heatRadius * Math.Cos(targetAngle);
                        double y = heatRadius * Math.Sin(targetAngle);

                        heatPoint.Add(new HeatPoint { X = x, Y = y });
                        // 执行移动
                        motionService!.AxisR!.MoveAbsolute(targetAngle);

                        //point.WarpageValue = heightMeasure!.StartOneAcquisition().measureValue;
                        point.WarpageValue = 1000 + (i + 1) + new Random().NextDouble();

                        
                        _messenger!.Send(new UpdateDotMapMessage(point));
                        // 计算旋转后的坐标测量值
                        Position2D position = CalculateRotateCoordinate(targetAngle, new Position2D(curLoopParam.X, 254.2591));
                        Point3D point3D = new Point3D(position.X, position.Y, point.WarpageValue);
                        measurePoints.Add(point3D);
                        Thread.Sleep(100);
                    }

                    // 更新 pointIndex，为下一圈做准备
                    pointIndex += count;
                }

                //将原始测量点传入算法，计算翘曲值
                WarpageResult result = WarpageCal.CalWarpageOneSide(measurePoints);
                NormalizedValue(result.PlanesDist);

                _messenger!.Send(new UpdateHeatMapMessage(heatPoint));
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
                heatPoint.Clear();
                measurePoints.Clear();
                _messenger!.Send(new UpdateWaferMapMessage(Recipe!));
                foreach (var point in warpage!.MeasurePoint)
                {
                    Position2D position = new Position2D(point.X, point.Y);

                    //轴移动
                    motionService!.AxesAbsMove2D(position);

                    //获取测量值
                    //point.WarpageValue = heightMeasure!.StartOneAcquisition().measureValue;
                    point.WarpageValue = new Random().Next(1000, 1020) + new Random().NextDouble();

                    Point3D point3D = new Point3D(position.X, position.Y, point.WarpageValue);
                    measurePoints.Add(point3D);


                    double x = point3D.X - 189.415;
                    double y = point3D.Y - 254.2591;
                    heatPoint.Add(new HeatPoint { X = x, Y = y });


                    //更新检测的点
                    _messenger!.Send(new UpdateDotMapMessage(point));
                    Thread.Sleep(500);
                }
                //将原始测量点传入算法，计算翘曲值
                WarpageResult result = WarpageCal.CalWarpageOneSide(measurePoints);
                NormalizedValue(result.PlanesDist);
                _messenger!.Send(new UpdateHeatMapMessage(heatPoint));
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

        /// <summary>
        /// 基于容差区间表的离散归一化
        /// </summary>
        /// <param name="values">待归一化数值列表</param>
        /// <returns>归一化后的值列表（0~1）</returns>
        /// <exception cref="ArgumentNullException">入参为空</exception>
        /// <exception cref="InvalidOperationException">区间表无效</exception>
        private void NormalizedValue(List<double> values)
        {

            // 入参校验
            if (values == null)
            {
                LogService.Instance.Warn("数值列表不能为空", ModuleName);
                return;
            }
            if (warpage?.AllowanceTables == null || warpage.AllowanceTables.Count == 0)
            {
                LogService.Instance.Warn("容差区间表未初始化或为空", ModuleName);
                return;
            }
            if (values.Count != heatPoint.Count)
            {
                LogService.Instance.Warn("归一化值和热力点不一致", ModuleName);
                return;
            }

            var tables = warpage.AllowanceTables;
            int tableCount = tables.Count;
            double firstLower = tables[0].LowerLimit;
            double lastUpper = tables[tableCount - 1].UpperLimit;
            double step = 1.0 / tableCount;


            foreach (var (value, originalIndex) in values.Select((v, i) => (v, i)))
            {
                heatPoint[originalIndex].AlgValue = value;
                if (value < firstLower)
                {
                    heatPoint[originalIndex].Value = 0.0;
                }
                else if (value >= lastUpper)
                {
                    heatPoint[originalIndex].Value = 1.0;
                }
                else
                {
                    // 查找第一个满足条件的区间索引（原逻辑不变）
                    int index = tables.TakeWhile(t => value >= t.UpperLimit).Count();
                    double res = Math.Round((index + 1) * step, 2);
                    heatPoint[originalIndex].Value = res;
                }
            }
        }
    }
}
