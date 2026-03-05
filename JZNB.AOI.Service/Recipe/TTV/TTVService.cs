using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZNB.AOI.Algo;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.WarpageAndTTV;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using LiveCharts.Defaults;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static JZNB.AOI.Algo.WarpageCal;

namespace JZNB.AOI.Service.Recipe.TTV
{
    public class TTVService : IRecipeService
    {
        public string ModuleName { get; set; } = "WarpageService";
        public MeasureRecipe? Recipe { get; set; }
        TTVMeasure? ttvMeasure;
        IMotionService? motionService;
        IHeightMeasureSensorService? heightMeasure;

        private List<Point3D> measurePoints = new();
        List<HeatPointInfo> heatPoint = new List<HeatPointInfo>();

        /// <summary>
        /// MVVM框架的消息器（依赖注入）
        /// </summary>
        private readonly IMessenger? _messenger;

        public TTVService(IMotionService motion, IHeightMeasureSensorService heightMeasure, IMessenger messenger)
        {
            this.motionService = motion;
            this.heightMeasure = heightMeasure;
            this._messenger = messenger;
        }

        public bool Run(MeasureRecipe recipe, CancellationTokenSource cts)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            //脱机时候调试用
            //if (GlobalData.Simulation) return true;

            Recipe = recipe;
            ttvMeasure = Recipe.TTVMeasure;

            bool res = StartCircleMeasure();

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return res;
        }

        /// <summary>
        /// 开始圆形测量
        /// </summary>
        /// <returns></returns>
        public bool StartCircleMeasure()
        {
            var str = Utils.TryFindResource("StartStr", "Cancel");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);

            _messenger!.Send(new UpdateTTVWaferMapMessage(Recipe!));
            measurePoints.Clear();
            heatPoint.Clear();
            int pointIndex = 0;
            for (int i = 0; i < ttvMeasure!.MeasureLoop.Count; i++)
            {
                CircleInfo curLoopParam = ttvMeasure!.MeasureLoop[i];
                double innerRadius = i == ttvMeasure!.MeasureLoop.Count - 1 ? 0 : ttvMeasure!.MeasureLoop[i + 1].X;
                int count = curLoopParam.Count;

                int startPointIndex = pointIndex;// 计算当前圈的起始索引
                bool isClockwise = i % 2 == 0; // 偶数圈顺时针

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

                    MeasureDotInfo point = ttvMeasure.MeasurePoint[actualIndex];

                    // 计算目标角度
                    double targetAngle = point.R;

                    double x = heatRadius * Math.Cos(targetAngle);
                    double y = heatRadius * Math.Sin(targetAngle);

                    heatPoint.Add(new HeatPointInfo { X = x, Y = y });
                    // 执行移动
                    motionService!.AxisR!.MoveAbsolute(targetAngle);

                    //point.WarpageValue = heightMeasure!.StartOneAcquisition().measureValue;
                    point.WarpageValue = 1000 + (i + 1) + new Random().NextDouble();


                    _messenger!.Send(new UpdateTTVDotMapMessage(point));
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

            _messenger!.Send(new UpdateTTVHeatMapMessage(heatPoint));


            return true;
        }


        public bool Cancel()
        {
            var str = Utils.TryFindResource("StartStr", "Cancel");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            return true;
        }
        /// <summary>
        /// 计算旋转坐标
        /// </summary>
        private Position2D CalculateRotateCoordinate(double angle, Position2D position)
        {
            //x1:旋转中心x，y1:旋转中心y, r1:初始机台r读数(需转弧度)，r2:机台旋转后r读数(为弧度)
            int initAngle = 0;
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
        private void NormalizedValue(List<double> values)
        {

            // 入参校验
            if (values == null)
            {
                LogService.Instance.Warn("数值列表不能为空", ModuleName);
                return;
            }
            if (ttvMeasure?.AllowanceTables == null || ttvMeasure.AllowanceTables.Count == 0)
            {
                LogService.Instance.Warn("容差区间表未初始化或为空", ModuleName);
                return;
            }
            if (values.Count != heatPoint.Count)
            {
                LogService.Instance.Warn("归一化值和热力点不一致", ModuleName);
                return;
            }

            var tables = ttvMeasure.AllowanceTables;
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
